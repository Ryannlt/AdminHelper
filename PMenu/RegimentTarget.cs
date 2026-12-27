using System;
using System.Collections.Generic;
using HoldfastGame;
using UnityEngine;

namespace AdminHelper
{
    internal struct TeleportCandidate
    {
        public int PlayerId;
        public Vector3 Position;
        public PlayerClass Class;
        public string Tag;
        public float AliveSeconds;
    }

    internal sealed class RegimentTarget
    {
        public const int Nobody = -1;

        private const float FreshSeconds = 15f;
        private const float GroupMeters = 10f;

        private enum UnitType
        {
            Line,
            Skirmisher,
            Cavalry,
            Artillery
        }

        private readonly List<TeleportCandidate> _pool = new List<TeleportCandidate>();
        private readonly List<TeleportCandidate> _group = new List<TeleportCandidate>();
        private readonly List<TeleportCandidate> _mainGroup = new List<TeleportCandidate>();

        public int Pick(TeleportCandidate player, List<TeleportCandidate> friends, out bool isRegiment)
        {
            UnitType type = TypeOf(player.Class);
            Predicate<TeleportCandidate> isMate = friend => player.Tag.Length > 0 && string.Equals(friend.Tag, player.Tag, StringComparison.Ordinal);
            Predicate<TeleportCandidate> isSameType = friend => isMate(friend) && TypeOf(friend.Class) == type;

            isRegiment = Collect(friends, friend => isSameType(friend) && !IsFresh(friend)) ||
                         Collect(friends, friend => isMate(friend) && !IsFresh(friend)) ||
                         Collect(friends, isSameType) ||
                         Collect(friends, isMate);
            if (isRegiment) return MiddleOfMainGroup(player.Position);

            bool hasFriend = Collect(friends, friend => !IsFresh(friend)) || Collect(friends, friend => true);
            return hasFriend ? Closest(_pool, player.Position).PlayerId : Nobody;
        }

        private bool Collect(List<TeleportCandidate> friends, Predicate<TeleportCandidate> isWanted)
        {
            _pool.Clear();
            for (int i = 0; i < friends.Count; i++)
            {
                if (isWanted(friends[i])) _pool.Add(friends[i]);
            }

            return _pool.Count > 0;
        }

        private int MiddleOfMainGroup(Vector3 from)
        {
            _mainGroup.Clear();
            while (_pool.Count > 0)
            {
                TakeGroup();
                if (!IsBetterGroup(from)) continue;

                _mainGroup.Clear();
                _mainGroup.AddRange(_group);
            }

            return Closest(_mainGroup, Center(_mainGroup)).PlayerId;
        }

        private void TakeGroup()
        {
            _group.Clear();
            _group.Add(_pool[0]);
            _pool.RemoveAt(0);

            for (int next = 0; next < _group.Count; next++)
            {
                for (int i = _pool.Count - 1; i >= 0; i--)
                {
                    if (SquaredDistance(_group[next].Position, _pool[i].Position) > GroupMeters * GroupMeters) continue;

                    _group.Add(_pool[i]);
                    _pool.RemoveAt(i);
                }
            }
        }

        private bool IsBetterGroup(Vector3 from)
        {
            if (_group.Count != _mainGroup.Count) return _group.Count > _mainGroup.Count;
            return SquaredDistance(Center(_group), from) < SquaredDistance(Center(_mainGroup), from);
        }

        private static Vector3 Center(List<TeleportCandidate> group)
        {
            Vector3 center = Vector3.zero;
            for (int i = 0; i < group.Count; i++) center += group[i].Position;
            return center / group.Count;
        }

        private static TeleportCandidate Closest(List<TeleportCandidate> candidates, Vector3 to)
        {
            TeleportCandidate best = candidates[0];
            for (int i = 1; i < candidates.Count; i++)
            {
                if (SquaredDistance(candidates[i].Position, to) < SquaredDistance(best.Position, to)) best = candidates[i];
            }

            return best;
        }

        private static float SquaredDistance(Vector3 from, Vector3 to)
        {
            float dx = to.x - from.x;
            float dz = to.z - from.z;
            return dx * dx + dz * dz;
        }

        private static bool IsFresh(TeleportCandidate candidate)
        {
            return candidate.AliveSeconds < FreshSeconds;
        }

        private static UnitType TypeOf(PlayerClass playerClass)
        {
            switch (playerClass)
            {
                case PlayerClass.Rifleman:
                case PlayerClass.LightInfantry: return UnitType.Skirmisher;
                case PlayerClass.Hussar:
                case PlayerClass.Dragoon: return UnitType.Cavalry;
                case PlayerClass.Cannoneer:
                case PlayerClass.Deprecated_Rocketeer: return UnitType.Artillery;
                default: return UnitType.Line;
            }
        }
    }
}
