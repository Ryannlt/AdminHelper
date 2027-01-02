using System.Collections.Generic;
using HoldfastGame;
using UnityEngine;

namespace AdminHelper
{
    internal static class MeleeTracker
    {
        private const float TickSeconds = 0.2f;

        public enum State
        {
            Unknown,
            NotInMelee,
            InMelee
        }

        private static readonly MeleeGroups Groups = new MeleeGroups();
        private static readonly List<PlayerSnapshot> Players = new List<PlayerSnapshot>();

        private static float _trackingSince = -1f;
        private static float _nextTick;

        public static void Touch(int playerId)
        {
            RoundPlayer player = (playerId < 0) ? null : GameAccess.ResolvePlayer(playerId);
            if (player == null || player.PlayerStartData == null) return;

            Groups.Fight(playerId, player.PlayerStartData.Faction, Time.time);
            if (!Groups.IsContested(playerId, Time.time)) _nextTick = 0f;
        }

        public static void Reset()
        {
            Groups.Reset();
            Players.Clear();
            _trackingSince = -1f;
            _nextTick = 0f;
        }

        public static void Tick()
        {
            if (_trackingSince < 0f) _trackingSince = Time.time;
            if (Time.time < _nextTick) return;

            _nextTick = Time.time + TickSeconds;
            GameAccess.CollectPlayers(Players);
            Groups.Refresh(Players, Limits(), Time.time);
        }

        public static State Query(int playerId)
        {
            if (playerId < 0) return State.Unknown;
            if (Settings.Enabled == null || !Settings.Enabled.Value || _trackingSince < 0f) return State.Unknown;
            if (Time.time - _trackingSince < Window() || HasChangedFaction(playerId)) return State.Unknown;

            return Groups.IsInMelee(playerId, Window(), Time.time) ? State.InMelee : State.NotInMelee;
        }

        public static bool HasFought(int playerId)
        {
            return Groups.HasFought(playerId, Window(), Time.time);
        }

        public static bool IsAgainstEnemy(int playerId)
        {
            Tick();
            return Query(playerId) == State.InMelee && Groups.IsContested(playerId, Time.time);
        }

        public static bool CavCharge(int playerId)
        {
            return Groups.IsMounted(playerId) && Query(playerId) == State.InMelee;
        }

        private static bool HasChangedFaction(int playerId)
        {
            FactionCountry faction;
            if (!Groups.TryGetFaction(playerId, out faction)) return false;

            RoundPlayer player = GameAccess.ResolvePlayer(playerId);
            return player != null && player.PlayerStartData != null && player.PlayerStartData.Faction != faction;
        }

        private static MeleeLimits Limits()
        {
            bool isCavalryOn = Settings.CavalryRules.Value;
            float chain = Mathf.Max(0f, Settings.MeleeChainMeters.Value);

            MeleeLimits limits = new MeleeLimits();
            limits.WindowSeconds = Window();
            limits.ChainMeters = chain;
            limits.RiderChainMeters = isCavalryOn ? Mathf.Max(chain, Settings.CavalryChainMeters.Value) : chain;
            limits.EngageMeters = isCavalryOn ? Settings.CavalryEngageMeters.Value : 0f;
            return limits;
        }

        private static float Window()
        {
            return Mathf.Max(1f, Settings.MeleeWindowSeconds.Value);
        }
    }
}
