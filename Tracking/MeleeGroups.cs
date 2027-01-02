using System.Collections.Generic;
using HoldfastGame;
using UnityEngine;

namespace AdminHelper
{
    internal struct MeleeLimits
    {
        public float WindowSeconds;
        public float ChainMeters;
        public float RiderChainMeters;
        public float EngageMeters;
    }

    internal sealed class MeleeGroups
    {
        private const float CarrySeconds = 1f;
        private const float ForgetWindows = 3f;
        private const int ForgetAbove = 64;

        private sealed class Trace
        {
            public float FoughtAt = float.NegativeInfinity;
            public float InMeleeAt = float.NegativeInfinity;
            public float EngagedAt = float.NegativeInfinity;
            public float ContestedAt = float.NegativeInfinity;
            public FactionCountry Faction;
        }

        private readonly Dictionary<int, Trace> _traces = new Dictionary<int, Trace>();
        private readonly HashSet<int> _grouped = new HashSet<int>();
        private readonly HashSet<int> _mounted = new HashSet<int>();
        private readonly List<PlayerSnapshot> _group = new List<PlayerSnapshot>();
        private readonly List<int> _old = new List<int>();

        private List<PlayerSnapshot> _players;
        private MeleeLimits _limits;
        private float _now;

        public void Reset()
        {
            _traces.Clear();
            _grouped.Clear();
            _mounted.Clear();
        }

        public void Fight(int playerId, FactionCountry faction, float now)
        {
            Trace trace = Resolve(playerId);
            trace.FoughtAt = now;
            trace.Faction = faction;
        }

        public void Refresh(List<PlayerSnapshot> players, MeleeLimits limits, float now)
        {
            _players = players;
            _limits = limits;
            _now = now;
            _grouped.Clear();
            CollectMounted();

            for (int i = 0; i < players.Count; i++)
            {
                if (_grouped.Contains(players[i].PlayerId) || !IsFighting(players[i])) continue;

                TakeGroup(players[i]);
                RecordGroup();
            }

            ForgetOld();
        }

        public bool IsMounted(int playerId)
        {
            return _mounted.Contains(playerId);
        }

        public bool HasFought(int playerId, float windowSeconds, float now)
        {
            Trace trace;
            return _traces.TryGetValue(playerId, out trace) && now - trace.FoughtAt <= windowSeconds;
        }

        public bool IsInMelee(int playerId, float windowSeconds, float now)
        {
            Trace trace;
            if (!_traces.TryGetValue(playerId, out trace)) return false;
            if (now - trace.InMeleeAt <= CarrySeconds) return true;
            return now - Mathf.Max(trace.FoughtAt, trace.EngagedAt) <= windowSeconds;
        }

        public bool IsContested(int playerId, float now)
        {
            Trace trace;
            return _traces.TryGetValue(playerId, out trace) && now - trace.ContestedAt <= CarrySeconds;
        }

        public bool TryGetFaction(int playerId, out FactionCountry faction)
        {
            Trace trace;
            bool isKnown = _traces.TryGetValue(playerId, out trace);
            faction = isKnown ? trace.Faction : default(FactionCountry);
            return isKnown;
        }

        private void CollectMounted()
        {
            _mounted.Clear();
            for (int i = 0; i < _players.Count; i++)
            {
                if (_players[i].Mounted) _mounted.Add(_players[i].PlayerId);
            }
        }

        private bool IsFighting(PlayerSnapshot player)
        {
            Trace trace;
            if (!_traces.TryGetValue(player.PlayerId, out trace)) return false;
            if (_now - trace.FoughtAt <= _limits.WindowSeconds) return true;

            return _now - trace.InMeleeAt <= _limits.WindowSeconds && IsEngagedRider(player);
        }

        private bool IsEngagedRider(PlayerSnapshot rider)
        {
            if (!rider.Mounted || _limits.EngageMeters <= 0f) return false;

            for (int i = 0; i < _players.Count; i++)
            {
                if (_players[i].Faction != rider.Faction && IsWithin(rider, _players[i], _limits.EngageMeters)) return true;
            }

            return false;
        }

        private void TakeGroup(PlayerSnapshot fighter)
        {
            _group.Clear();
            Join(fighter);

            for (int next = 0; next < _group.Count; next++)
            {
                PlayerSnapshot from = _group[next];
                for (int i = 0; i < _players.Count; i++)
                {
                    if (!_grouped.Contains(_players[i].PlayerId) && IsLinked(from, _players[i])) Join(_players[i]);
                }
            }
        }

        private void Join(PlayerSnapshot player)
        {
            _grouped.Add(player.PlayerId);
            _group.Add(player);
        }

        private bool IsLinked(PlayerSnapshot from, PlayerSnapshot to)
        {
            return IsWithin(from, to, from.Mounted && to.Mounted ? _limits.RiderChainMeters : _limits.ChainMeters);
        }

        private void RecordGroup()
        {
            bool isContested = HasBothSides();
            for (int i = 0; i < _group.Count; i++)
            {
                Trace trace = Resolve(_group[i].PlayerId);
                trace.InMeleeAt = _now;
                trace.Faction = _group[i].Faction;
                if (isContested) trace.ContestedAt = _now;
                if (IsEngagedRider(_group[i])) trace.EngagedAt = _now;
            }
        }

        private bool HasBothSides()
        {
            for (int i = 1; i < _group.Count; i++)
            {
                if (_group[i].Faction != _group[0].Faction) return true;
            }

            return false;
        }

        private void ForgetOld()
        {
            if (_traces.Count < ForgetAbove) return;

            _old.Clear();
            foreach (KeyValuePair<int, Trace> pair in _traces)
            {
                float newest = Mathf.Max(pair.Value.FoughtAt, pair.Value.InMeleeAt);
                if (_now - newest > _limits.WindowSeconds * ForgetWindows) _old.Add(pair.Key);
            }

            for (int i = 0; i < _old.Count; i++) _traces.Remove(_old[i]);
        }

        private Trace Resolve(int playerId)
        {
            Trace trace;
            if (_traces.TryGetValue(playerId, out trace)) return trace;

            trace = new Trace();
            _traces[playerId] = trace;
            return trace;
        }

        private static bool IsWithin(PlayerSnapshot from, PlayerSnapshot to, float meters)
        {
            float dx = to.Position.x - from.Position.x;
            float dz = to.Position.z - from.Position.z;
            return dx * dx + dz * dz <= meters * meters;
        }
    }
}
