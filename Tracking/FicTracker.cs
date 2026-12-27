using HarmonyLib;
using HoldfastGame;
using UnityEngine;

namespace AdminHelper
{
    internal static class FicTracker
    {
        private static readonly FicLog Shots = new FicLog();

        private static bool IsOn
        {
            get { return Settings.Enabled != null && Settings.Enabled.Value && Settings.FicEnabled.Value; }
        }

        public static void Reset()
        {
            Shots.Reset();
        }

        public static void Fire(int shooterId, WeaponClass weapon)
        {
            if (!IsOn || !FicLog.IsHandFirearm(weapon) || !IsInMelee(shooterId)) return;

            RoundPlayer player = GameAccess.ResolvePlayer(shooterId);
            if (player == null || player.PlayerBase == null || player.PlayerStartData == null) return;

            FicShooter shooter = new FicShooter();
            shooter.Class = player.PlayerStartData.ClassType;
            shooter.Weapon = weapon;
            shooter.IsMounted = GameAccess.IsMounted(player);
            shooter.IsOfficer = player.PlayerBase.IsOfficer;
            if (FicLog.IsExempt(shooter, Exemptions())) return;

            if (Shots.Fire(shooterId, Settings.FicShots.Value, Time.time)) AlertDesk.Fic(shooterId);
        }

        public static void Hit(int shooterId, bool isKill)
        {
            if (!IsOn || !FicLog.CountsHit(Settings.FicShots.Value, isKill)) return;
            if (Shots.Hit(shooterId, Time.time)) AlertDesk.Fic(shooterId);
        }

        public static bool IsTagged(int playerId)
        {
            return IsOn && Settings.ShowFicTag.Value && GameAccess.IsLoggedInAdmin &&
                   Shots.IsTagged(playerId, Settings.FicTagSeconds.Value, Time.time);
        }

        public static bool IsFicKill(int killerId)
        {
            return IsOn && Settings.FicKillLogMark.Value && Shots.IsRecentShot(killerId, Time.time);
        }

        private static bool IsInMelee(int playerId)
        {
            if (MeleeTracker.Query(playerId) != MeleeTracker.State.InMelee) return false;
            return Settings.FicChainedMelee.Value || MeleeTracker.HasFought(playerId);
        }

        private static FicExemptions Exemptions()
        {
            FicExemptions exemptions = new FicExemptions();
            exemptions.Artillery = Settings.FicExemptArtillery.Value;
            exemptions.OfficerPistols = Settings.FicExemptOfficerPistols.Value;
            exemptions.Cavalry = Settings.FicExemptCavalry.Value;
            exemptions.Skirmishers = Settings.FicExemptSkirmishers.Value;
            return exemptions;
        }
    }

    [HarmonyPatch(typeof(ClientPlayerDamageManager), nameof(ClientPlayerDamageManager.SendFirearmShotTrailDataRPC))]
    internal static class FicShotPatch
    {
        private static void Postfix(FirearmShotTrailData data)
        {
            FicTracker.Fire(data.PlayerID, data.WeaponClass);
        }
    }

    [HarmonyPatch(typeof(PlayerDamageManager), "ProcessPlayerHealthChanged")]
    internal static class FicHitPatch
    {
        private static void Postfix(PlayerHealthChangedEventArgs args)
        {
            ShotByFirearmPlayerHealthChangedData shot = (args == null) ? null : args.ChangedData as ShotByFirearmPlayerHealthChangedData;
            if (shot != null) FicTracker.Hit(shot.FiringPlayerID, args.WasPlayerKilled);
        }
    }
}
