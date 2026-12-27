using System;
using System.Collections.Generic;
using HoldfastGame;
using UnityEngine;

namespace AdminHelper
{
    internal struct CavalryLimits
    {
        public int MinRiders;
        public float ChainMeters;
        public float ShareMeters;
        public float EngageMeters;
        public float GroupMeters;
        public float ContactSeconds;
        public float ChargeSeconds;
    }

    internal sealed class CavalryUnits
    {
        private const float ForgetSeconds = 3f;

        private sealed class Target
        {
            public Vector3 Position;
            public float ContactAt;
            public float SeenAt;
        }

        private sealed class Rider
        {
            public int Id;
            public FactionCountry Faction;
            public Vector3 Position;
            public bool IsMounted;
            public bool IsChained;
            public bool IsBroken;
            public bool HasCharged;
            public bool IsSpent;
            public float BrokenAt;
            public float LastContact;
            public readonly List<int> Unit = new List<int>();
            public readonly Dictionary<int, Target> Targets = new Dictionary<int, Target>();
        }

        private readonly Func<int, bool> _isCharging;
        private readonly Dictionary<int, Rider> _riders = new Dictionary<int, Rider>();
        private readonly List<Rider> _loose = new List<Rider>();
        private readonly List<Rider> _chain = new List<Rider>();
        private readonly List<PlayerSnapshot> _outside = new List<PlayerSnapshot>();
        private readonly List<Target> _spreading = new List<Target>();
        private readonly List<int> _gone = new List<int>();

        private CavalryLimits _limits;
        private float _now;

        public CavalryUnits(Func<int, bool> isCharging)
        {
            _isCharging = isCharging;
        }

        public void Reset()
        {
            _riders.Clear();
        }

        public void Refresh(List<PlayerSnapshot> players, CavalryLimits limits, float now)
        {
            _limits = limits;
            _now = now;

            CollectRiders(players);
            RegroupChains();

            foreach (KeyValuePair<int, Rider> pair in _riders)
            {
                Rider rider = pair.Value;
                if (!rider.IsChained) CheckBroken(rider);
                UpdateTargets(rider, players);
                if (rider.IsBroken && ChargeIsOver(rider)) Spend(rider);
            }
        }

        public void Contact(int riderId, int enemyId, Vector3 enemyPosition)
        {
            Rider rider;
            if (!_riders.TryGetValue(riderId, out rider)) return;

            Engage(rider, enemyId, enemyPosition);

            for (int i = 0; i < rider.Unit.Count; i++)
            {
                Rider mate;
                if (rider.Unit[i] == riderId || !_riders.TryGetValue(rider.Unit[i], out mate)) continue;
                if (Within(rider.Position, mate.Position, _limits.ShareMeters)) Engage(mate, enemyId, enemyPosition);
            }
        }

        public bool IsOutOfSpacing(int killerId, int victimId, Vector3 victimPosition)
        {
            Rider rider;
            if (!_riders.TryGetValue(killerId, out rider) || rider.IsChained) return false;
            if (!rider.IsBroken || rider.IsSpent) return true;
            if (rider.HasCharged) return !rider.Targets.ContainsKey(victimId);
            if (!Within(rider.Position, victimPosition, _limits.EngageMeters)) return true;

            Contact(killerId, victimId, victimPosition);
            return false;
        }

        private void CollectRiders(List<PlayerSnapshot> players)
        {
            foreach (KeyValuePair<int, Rider> pair in _riders) pair.Value.IsMounted = false;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerSnapshot player = players[i];
                if (!player.Mounted) continue;

                Rider rider = ResolveRider(player.PlayerId);
                rider.IsMounted = true;
                rider.Faction = player.Faction;
                rider.Position = player.Position;
            }

            RemoveUnmounted();
        }

        private Rider ResolveRider(int playerId)
        {
            Rider rider;
            if (_riders.TryGetValue(playerId, out rider)) return rider;

            rider = new Rider();
            rider.Id = playerId;
            _riders[playerId] = rider;
            return rider;
        }

        private void RemoveUnmounted()
        {
            _gone.Clear();
            foreach (KeyValuePair<int, Rider> pair in _riders)
            {
                if (!pair.Value.IsMounted) _gone.Add(pair.Key);
            }

            for (int i = 0; i < _gone.Count; i++) _riders.Remove(_gone[i]);
        }

        private void RegroupChains()
        {
            _loose.Clear();
            foreach (KeyValuePair<int, Rider> pair in _riders) _loose.Add(pair.Value);

            while (_loose.Count > 0)
            {
                TakeChain();

                bool isFull = _chain.Count >= _limits.MinRiders;
                for (int i = 0; i < _chain.Count; i++)
                {
                    _chain[i].IsChained = isFull;
                    if (isFull) JoinUnit(_chain[i]);
                }
            }
        }

        private void TakeChain()
        {
            _chain.Clear();
            _chain.Add(_loose[_loose.Count - 1]);
            _loose.RemoveAt(_loose.Count - 1);

            for (int next = 0; next < _chain.Count; next++)
            {
                Rider from = _chain[next];
                for (int i = _loose.Count - 1; i >= 0; i--)
                {
                    Rider other = _loose[i];
                    if (other.Faction != from.Faction || !Within(from.Position, other.Position, _limits.ChainMeters)) continue;

                    _chain.Add(other);
                    _loose.RemoveAt(i);
                }
            }
        }

        private void JoinUnit(Rider rider)
        {
            rider.Unit.Clear();
            for (int i = 0; i < _chain.Count; i++) rider.Unit.Add(_chain[i].Id);

            rider.IsBroken = false;
            rider.HasCharged = false;
            rider.IsSpent = false;
        }

        private void CheckBroken(Rider rider)
        {
            for (int i = rider.Unit.Count - 1; i >= 0; i--)
            {
                if (!_riders.ContainsKey(rider.Unit[i])) rider.Unit.RemoveAt(i);
            }

            if (rider.IsBroken || rider.Unit.Count == 0 || rider.Unit.Count >= _limits.MinRiders) return;

            DropTargets(rider);
            rider.IsBroken = true;
            rider.BrokenAt = _now;
            rider.HasCharged = rider.Targets.Count > 0;
        }

        private bool ChargeIsOver(Rider rider)
        {
            if (!rider.HasCharged) return _now - rider.BrokenAt > _limits.ChargeSeconds;
            return !_isCharging(rider.Id) && _now - rider.LastContact > _limits.ContactSeconds;
        }

        private static void Spend(Rider rider)
        {
            rider.IsSpent = true;
            rider.Targets.Clear();
        }

        private void Engage(Rider rider, int enemyId, Vector3 enemyPosition)
        {
            if (rider.IsSpent) return;

            Target target;
            bool isKnown = rider.Targets.TryGetValue(enemyId, out target);
            if (!isKnown && rider.HasCharged) return;

            if (!isKnown)
            {
                target = new Target();
                rider.Targets[enemyId] = target;
            }

            target.Position = enemyPosition;
            target.ContactAt = _now;
            target.SeenAt = _now;
            rider.LastContact = _now;
            rider.HasCharged = rider.IsBroken;
        }

        private void UpdateTargets(Rider rider, List<PlayerSnapshot> players)
        {
            if (rider.Targets.Count == 0) return;

            SeeTargets(rider, players);
            DropTargets(rider);
            SpreadTargets(rider);
        }

        private void SeeTargets(Rider rider, List<PlayerSnapshot> players)
        {
            _outside.Clear();
            for (int i = 0; i < players.Count; i++)
            {
                PlayerSnapshot player = players[i];
                if (player.Faction == rider.Faction) continue;

                Target target;
                if (!rider.Targets.TryGetValue(player.PlayerId, out target))
                {
                    _outside.Add(player);
                    continue;
                }

                target.Position = player.Position;
                target.SeenAt = _now;
            }
        }

        private void DropTargets(Rider rider)
        {
            _gone.Clear();
            foreach (KeyValuePair<int, Target> pair in rider.Targets)
            {
                bool isLost = _now - pair.Value.SeenAt > ForgetSeconds;
                bool isOld = !rider.HasCharged && _now - pair.Value.ContactAt > _limits.ContactSeconds;
                if (isLost || isOld) _gone.Add(pair.Key);
            }

            for (int i = 0; i < _gone.Count; i++) rider.Targets.Remove(_gone[i]);
        }

        private void SpreadTargets(Rider rider)
        {
            _spreading.Clear();
            foreach (KeyValuePair<int, Target> pair in rider.Targets) _spreading.Add(pair.Value);

            for (int next = 0; next < _spreading.Count; next++)
            {
                Target from = _spreading[next];
                for (int i = _outside.Count - 1; i >= 0; i--)
                {
                    if (!Within(from.Position, _outside[i].Position, _limits.GroupMeters)) continue;

                    _spreading.Add(JoinTargets(rider, _outside[i], from.ContactAt));
                    _outside.RemoveAt(i);
                }
            }
        }

        private Target JoinTargets(Rider rider, PlayerSnapshot enemy, float contactAt)
        {
            Target joined = new Target();
            joined.Position = enemy.Position;
            joined.ContactAt = contactAt;
            joined.SeenAt = _now;
            rider.Targets[enemy.PlayerId] = joined;
            return joined;
        }

        private static bool Within(Vector3 from, Vector3 to, float meters)
        {
            float dx = to.x - from.x;
            float dz = to.z - from.z;
            return dx * dx + dz * dz <= meters * meters;
        }
    }
}
