using System.Collections.Generic;
using HoldfastGame;

namespace AdminHelper
{
    internal struct FicShooter
    {
        public PlayerClass Class;
        public WeaponClass Weapon;
        public bool IsMounted;
        public bool IsOfficer;
    }

    internal struct FicExemptions
    {
        public bool Artillery;
        public bool OfficerPistols;
        public bool Cavalry;
        public bool Skirmishers;
    }

    internal sealed class FicLog
    {
        private const float ShotToHitSeconds = 3f;

        private readonly Dictionary<int, float> _shots = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _tags = new Dictionary<int, float>();

        public void Reset()
        {
            _shots.Clear();
            _tags.Clear();
        }

        public bool Fire(int shooterId, FicShots counted, float now)
        {
            _shots[shooterId] = now;
            if (counted != FicShots.AllShots) return false;

            _tags[shooterId] = now;
            return true;
        }

        public bool Hit(int shooterId, float now)
        {
            if (!IsRecentShot(shooterId, now)) return false;

            _tags[shooterId] = now;
            return true;
        }

        public static bool CountsHit(FicShots counted, bool isKill)
        {
            return counted == FicShots.HitsOnly || (counted == FicShots.KillsOnly && isKill);
        }

        public bool IsRecentShot(int shooterId, float now)
        {
            return IsWithin(_shots, shooterId, now - ShotToHitSeconds);
        }

        public bool IsTagged(int shooterId, float seconds, float now)
        {
            return IsWithin(_tags, shooterId, now - seconds);
        }

        public static bool IsHandFirearm(WeaponClass weapon)
        {
            switch (weapon)
            {
                case WeaponClass.Musket:
                case WeaponClass.Deprecated_MusketGuard:
                case WeaponClass.Deprecated_MusketUnbayonetted:
                case WeaponClass.Rifle:
                case WeaponClass.Carbine:
                case WeaponClass.Pistol:
                case WeaponClass.Blunderbuss:
                case WeaponClass.WW1_Rifle:
                case WeaponClass.Deprecated_WW1_RifleUnbayonetted:
                case WeaponClass.WW1_Revolver:
                case WeaponClass.WW1_TrenchGun:
                case WeaponClass.WW1_GreaseGun:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsExempt(FicShooter shooter, FicExemptions exemptions)
        {
            if (exemptions.Artillery && IsArtillery(shooter.Class)) return true;
            if (exemptions.Cavalry && (shooter.IsMounted || IsCavalry(shooter.Class))) return true;
            if (exemptions.Skirmishers && IsSkirmisher(shooter.Class)) return true;
            return exemptions.OfficerPistols && shooter.IsOfficer && IsPistol(shooter.Weapon);
        }

        private static bool IsArtillery(PlayerClass playerClass)
        {
            return playerClass == PlayerClass.Cannoneer || playerClass == PlayerClass.Deprecated_Rocketeer;
        }

        private static bool IsCavalry(PlayerClass playerClass)
        {
            return playerClass == PlayerClass.Hussar || playerClass == PlayerClass.Dragoon;
        }

        private static bool IsSkirmisher(PlayerClass playerClass)
        {
            return playerClass == PlayerClass.Rifleman || playerClass == PlayerClass.LightInfantry;
        }

        private static bool IsPistol(WeaponClass weapon)
        {
            return weapon == WeaponClass.Pistol || weapon == WeaponClass.WW1_Revolver;
        }

        private static bool IsWithin(Dictionary<int, float> times, int playerId, float earliest)
        {
            float time;
            return times.TryGetValue(playerId, out time) && time >= earliest;
        }
    }
}
