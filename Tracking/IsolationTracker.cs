using System.Collections.Generic;
using HoldfastGame;
using UnityEngine;

namespace AdminHelper
{
    internal sealed class IsolationTracker
    {
        private const float SoloEnemyFloor = 0.5f;

        private const int MaxWatched = 32;

        private const int SmallestTeam = 3;

        private sealed class State
        {
            public float Isolation;
            public float Dwell;
            public int LastSeenTick;
            public float GraceUntil;
            public bool WasInMelee;
            public bool WasFlagged;
            public bool EpisodeHonest;
        }

        private readonly Dictionary<int, State> _states = new Dictionary<int, State>();
        private readonly List<PlayerSnapshot> _players = new List<PlayerSnapshot>();
        private readonly Dictionary<FactionCountry, List<PlayerSnapshot>> _byFaction =
            new Dictionary<FactionCountry, List<PlayerSnapshot>>();
        private readonly List<int> _stale = new List<int>();
        private readonly AfkTracker _afk = new AfkTracker();

        private int _tick;

        public readonly List<ScoredPlayer> Watched = new List<ScoredPlayer>();

        public void Reset()
        {
            _afk.Reset();
            _states.Clear();
            _byFaction.Clear();
            Watched.Clear();
        }

        public void Tick(float dt)
        {
            _tick++;
            Watched.Clear();

            GameAccess.CollectPlayers(_players);
            if (_players.Count == 0)
            {
                DropStaleStates();
                return;
            }

            BucketByFaction();

            bool cavalryRules = Settings.CavalryRules.Value;
            float compass = cavalryRules ? GameAccess.CompassRange() : 0f;

            for (int i = 0; i < _players.Count; i++)
            {
                PlayerSnapshot self = _players[i];

                List<PlayerSnapshot> friendlies = _byFaction[self.Faction];
                bool isFic = FicTracker.IsTagged(self.PlayerId);
                bool cavCharge = cavalryRules && self.Mounted && MeleeTracker.CavCharge(self.PlayerId);

                float mateDistance;
                bool inFormation;
                float rawIsolation;
                bool canScore = true;

                if (self.Mounted)
                {
                    mateDistance = RiderDistance(self, friendlies);
                    inFormation = false;
                    canScore = cavalryRules && mateDistance < float.MaxValue;
                    rawIsolation = canScore ? RiderCurve(mateDistance, compass) : 0f;
                }
                else if (friendlies.Count < SmallestTeam)
                {
                    if (!isFic) continue;

                    mateDistance = float.MaxValue;
                    inFormation = false;
                    canScore = false;
                    rawIsolation = 0f;
                }
                else
                {
                    mateDistance = MateDistance(self, friendlies);
                    inFormation = FormationDetector.IsInFormation(self, friendlies);
                    rawIsolation = Curve(mateDistance);
                    if (inFormation) rawIsolation *= 1f - Mathf.Clamp01(Settings.FormationSuppression.Value);
                }

                State state = ResolveState(self.PlayerId);
                Integrate(state, rawIsolation, dt);

                float enemyDistance;
                int enemyCount;
                MeasureEnemies(self, out enemyDistance, out enemyCount);

                int isolation = Mathf.RoundToInt(state.Isolation * 100f);
                int danger = Mathf.RoundToInt(isolation * EnemyThreat(enemyDistance, enemyCount));

                bool scorable = canScore && IsScorable(self);

                if (scorable && isolation >= Settings.RamboThreshold.Value) state.Dwell += dt;
                else state.Dwell = Mathf.Max(0f, state.Dwell - dt * Mathf.Max(1f, Settings.RecoverMultiplier.Value));

                ScoredPlayer scored;
                scored.PlayerId = self.PlayerId;
                scored.Body = (self.Player == null) ? null : self.Player.PlayerObject;
                scored.Name = self.Name;
                scored.Position = self.Position;
                scored.Isolation = isolation;
                scored.Danger = danger;
                scored.DwellSeconds = state.Dwell;
                bool rawFlag = scorable && state.Dwell >= Settings.RamboHoldSeconds.Value;
                bool graced = UpdateGrace(state, self.PlayerId, rawFlag);
                float still = (Settings.AfkMarkEnabled.Value && !self.IsBot) ? _afk.Observe(self) : 0f;

                scored.Flagged = rawFlag && !graced;
                scored.InHonestMelee = graced;
                scored.Afk = Settings.AfkMarkEnabled.Value && still >= Mathf.Max(5f, Settings.AfkSeconds.Value);
                scored.AfkSeconds = still;
                scored.MateDistance = mateDistance;
                scored.EnemyDistance = enemyDistance;
                scored.EnemyCount = enemyCount;
                scored.InFormation = inFormation;
                scored.Mounted = self.Mounted;
                scored.CavCharge = cavCharge;
                scored.Fic = isFic;

                scored.IsRated = cavCharge || (scorable && isolation >= Settings.RingThreshold.Value);

                if (isFic || scored.IsRated) Watched.Add(scored);
            }

            SortAndCapWatched();
            DropStaleStates();
            _afk.Prune();
        }

        private static bool UpdateGrace(State state, int playerId, bool rawFlag)
        {
            bool enabled = Settings.MeleeGraceEnabled != null && Settings.MeleeGraceEnabled.Value;
            bool inMelee = enabled && MeleeTracker.Query(playerId) == MeleeTracker.State.InMelee;

            if (inMelee && !state.WasInMelee) state.EpisodeHonest = !state.WasFlagged;
            if (!inMelee) state.EpisodeHonest = false;

            if (inMelee && state.EpisodeHonest) state.GraceUntil = Time.time + GraceSeconds();

            bool graced = enabled && Time.time < state.GraceUntil;

            state.WasInMelee = inMelee;
            state.WasFlagged = rawFlag && !graced;

            return graced;
        }

        private static float GraceSeconds()
        {
            float window = (Settings.MeleeWindowSeconds == null) ? 10f : Settings.MeleeWindowSeconds.Value;
            return Mathf.Max(1f, window) + Mathf.Max(0f, Settings.RamboHoldSeconds.Value);
        }

        private void SortAndCapWatched()
        {
            Watched.Sort(delegate(ScoredPlayer a, ScoredPlayer b)
            {
                return (a.Fic == b.Fic) ? b.Isolation.CompareTo(a.Isolation) : b.Fic.CompareTo(a.Fic);
            });
            if (Watched.Count > MaxWatched) Watched.RemoveRange(MaxWatched, Watched.Count - MaxWatched);
        }

        private bool IsScorable(PlayerSnapshot self)
        {
            if (self.IsArtillery) return false;
            return !Settings.IsExempt(self.Class);
        }

        private static float Curve(float distance)
        {
            float near = Settings.ClusterNearMeters.Value;
            float far = Mathf.Max(near + 1f, Settings.ClusterFarMeters.Value);
            return Mathf.Clamp01((distance - near) / (far - near));
        }

        private static float RiderCurve(float distance, float compass)
        {
            float near = Mathf.Max(1f, compass);
            float far = Mathf.Max(near + 1f, near * Mathf.Max(1f, Settings.CavalryFarMultiplier.Value));
            return Mathf.Clamp01((distance - near) / (far - near));
        }

        private static float RiderDistance(PlayerSnapshot self, List<PlayerSnapshot> friendlies)
        {
            float nearestSquared = float.MaxValue;

            for (int i = 0; i < friendlies.Count; i++)
            {
                PlayerSnapshot other = friendlies[i];
                if (other.PlayerId == self.PlayerId || !other.Mounted) continue;

                float dx = other.Position.x - self.Position.x;
                float dz = other.Position.z - self.Position.z;
                float distanceSquared = dx * dx + dz * dz;
                if (distanceSquared < nearestSquared) nearestSquared = distanceSquared;
            }

            return (nearestSquared == float.MaxValue) ? float.MaxValue : Mathf.Sqrt(nearestSquared);
        }

        private float MateDistance(PlayerSnapshot self, List<PlayerSnapshot> friendlies)
        {
            float nearestSquared = float.MaxValue;
            float secondSquared = float.MaxValue;
            Vector3 nearest = Vector3.zero;
            Vector3 second = Vector3.zero;

            for (int i = 0; i < friendlies.Count; i++)
            {
                PlayerSnapshot other = friendlies[i];
                if (other.PlayerId == self.PlayerId) continue;

                float dx = other.Position.x - self.Position.x;
                float dz = other.Position.z - self.Position.z;
                float distanceSquared = dx * dx + dz * dz;

                if (distanceSquared < nearestSquared)
                {
                    secondSquared = nearestSquared;
                    second = nearest;
                    nearestSquared = distanceSquared;
                    nearest = other.Position;
                }
                else if (distanceSquared < secondSquared)
                {
                    secondSquared = distanceSquared;
                    second = other.Position;
                }
            }

            if (secondSquared == float.MaxValue) return float.MaxValue;

            float centerX = (nearest.x + second.x) * 0.5f;
            float centerZ = (nearest.z + second.z) * 0.5f;
            return Horizontal(self.Position.x - centerX, self.Position.z - centerZ);
        }

        private void MeasureEnemies(PlayerSnapshot self, out float nearestDistance, out int countInRadius)
        {
            float radius = Settings.EnemyRadius.Value;
            float radiusSquared = radius * radius;
            float nearestSquared = float.MaxValue;

            countInRadius = 0;

            for (int i = 0; i < _players.Count; i++)
            {
                PlayerSnapshot other = _players[i];
                if (other.Faction == self.Faction) continue;

                float dx = other.Position.x - self.Position.x;
                float dz = other.Position.z - self.Position.z;
                float distanceSquared = dx * dx + dz * dz;

                if (distanceSquared < nearestSquared) nearestSquared = distanceSquared;
                if (distanceSquared <= radiusSquared) countInRadius++;
            }

            nearestDistance = (nearestSquared == float.MaxValue) ? float.MaxValue : Mathf.Sqrt(nearestSquared);
        }

        private static float EnemyThreat(float nearestDistance, int countInRadius)
        {
            float radius = Settings.EnemyRadius.Value;
            if (radius <= 0f || nearestDistance > radius) return 0f;

            float proximity = Mathf.Clamp01((radius - nearestDistance) / radius);
            float crowd = Mathf.Clamp01(countInRadius / Mathf.Max(1f, Settings.EnemyCrowd.Value));
            return proximity * (SoloEnemyFloor + (1f - SoloEnemyFloor) * crowd);
        }

        private static void Integrate(State state, float target, float dt)
        {
            float rise = Mathf.Max(0.05f, Settings.RiseSeconds.Value);
            float k = 1f / rise;
            if (target < state.Isolation) k *= Mathf.Max(1f, Settings.RecoverMultiplier.Value);

            state.Isolation += (target - state.Isolation) * (1f - Mathf.Exp(-k * dt));
        }

        private void BucketByFaction()
        {
            foreach (KeyValuePair<FactionCountry, List<PlayerSnapshot>> bucket in _byFaction) bucket.Value.Clear();

            for (int i = 0; i < _players.Count; i++)
            {
                FactionCountry faction = _players[i].Faction;

                List<PlayerSnapshot> bucket;
                if (!_byFaction.TryGetValue(faction, out bucket))
                {
                    bucket = new List<PlayerSnapshot>(150);
                    _byFaction[faction] = bucket;
                }

                bucket.Add(_players[i]);
            }
        }

        private State ResolveState(int playerId)
        {
            State state;
            if (!_states.TryGetValue(playerId, out state))
            {
                state = new State();
                _states[playerId] = state;
            }

            state.LastSeenTick = _tick;
            return state;
        }

        private void DropStaleStates()
        {
            _stale.Clear();
            foreach (KeyValuePair<int, State> entry in _states)
            {
                if (_tick - entry.Value.LastSeenTick > 60) _stale.Add(entry.Key);
            }

            for (int i = 0; i < _stale.Count; i++) _states.Remove(_stale[i]);
        }

        private static float Horizontal(float dx, float dz)
        {
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
