using System.Collections.Generic;
using HoldfastGame;
using UnityEngine;

namespace AdminHelper
{
    internal static class CavalryTracker
    {
        private const float TickSeconds = 0.2f;

        private static readonly CavalryUnits Units = new CavalryUnits(MeleeTracker.CavCharge);
        private static readonly List<PlayerSnapshot> Players = new List<PlayerSnapshot>();

        private static float _lastTick;

        private static bool IsOn
        {
            get
            {
                return Settings.Enabled != null && Settings.Enabled.Value && Settings.CavalryRules.Value &&
                       Settings.MultichargeCheck.Value;
            }
        }

        public static void Reset()
        {
            Units.Reset();
            Players.Clear();
            _lastTick = 0f;
        }

        public static void Tick()
        {
            if (!IsOn)
            {
                Units.Reset();
                return;
            }

            if (Time.time - _lastTick < TickSeconds) return;
            Refresh();
        }

        public static void Contact(int firstId, int secondId)
        {
            if (!IsOn) return;

            RoundPlayer first = GameAccess.ResolvePlayer(firstId);
            RoundPlayer second = GameAccess.ResolvePlayer(secondId);
            if (first == null || second == null || !GameAccess.AreEnemies(first, second)) return;
            if (first.PlayerTransformData == null || second.PlayerTransformData == null) return;

            Units.Contact(firstId, secondId, second.PlayerTransformData.position);
            Units.Contact(secondId, firstId, first.PlayerTransformData.position);
        }

        public static bool IsOutOfSpacing(ClientRoundPlayer killer, ClientRoundPlayer victim)
        {
            if (!IsOn || !GameAccess.IsMounted(killer) || victim.PlayerTransformData == null) return false;

            Refresh();
            return Units.IsOutOfSpacing(killer.NetworkPlayerID, victim.NetworkPlayerID, victim.PlayerTransformData.position);
        }

        private static void Refresh()
        {
            _lastTick = Time.time;
            GameAccess.CollectPlayers(Players);
            Units.Refresh(Players, Limits(), Time.time);
        }

        private static CavalryLimits Limits()
        {
            CavalryLimits limits = new CavalryLimits();
            limits.MinRiders = Mathf.Max(1, Settings.MultichargeMinRiders.Value);
            limits.ChainMeters = GameAccess.CompassRange();
            limits.ShareMeters = Settings.CavalryChainMeters.Value;
            limits.EngageMeters = Settings.CavalryEngageMeters.Value;
            limits.GroupMeters = Settings.MeleeChainMeters.Value;
            limits.ContactSeconds = Mathf.Max(1f, Settings.MeleeWindowSeconds.Value);
            limits.ChargeSeconds = Mathf.Max(0f, Settings.BrokenChargeSeconds.Value);
            return limits;
        }
    }
}
