using System.Collections.Generic;
using UnityEngine;

namespace AdminHelper
{
    internal static class AlertText
    {
        private const float FarthestMeters = 500f;

        public static string Title(Alert card)
        {
            string name = NameOf(card.Kind);
            return (card.Count > 1) ? name + " x" + card.Count : name;
        }

        public static string NameOf(AlertKind kind)
        {
            switch (kind)
            {
                case AlertKind.Teamkill: return "TEAMKILL";
                case AlertKind.Fic: return "FIC";
                case AlertKind.OutOfSpacing: return "OUT OF SPACING";
                default: return "RAMBO";
            }
        }

        public static string Who(Alert card)
        {
            string first = card.Players[0].Name;
            int others = card.Players.Count - 1;
            if (others == 0) return first;
            return first + " and " + others + (others == 1 ? " other" : " others");
        }

        public static string What(Alert card)
        {
            switch (card.Kind)
            {
                case AlertKind.Teamkill:
                    return "Killed " + VictimsOf(card) + (card.VictimInMelee && card.Victims.Count == 1 ? ", who was in melee" : string.Empty);
                case AlertKind.Fic:
                    return (card.Victims.Count == 0) ? "Shot while in melee" : "Killed " + VictimsOf(card) + " while in melee";
                case AlertKind.OutOfSpacing:
                    return "Killed " + VictimsOf(card) + " away from their unit";
                case AlertKind.RamboDanger:
                    return "Danger " + card.Danger + ", " + Alone(card.MateDistance);
                default:
                    return "Killed " + VictimsOf(card) + ", " + Alone(card.MateDistance);
            }
        }

        private static string VictimsOf(Alert card)
        {
            List<AlertPlayer> victims = card.Victims;
            return (victims.Count == 1) ? victims[0].Name : victims.Count + " players";
        }

        private static string Alone(float mateDistance)
        {
            if (mateDistance <= 0f || mateDistance > FarthestMeters) return "far from teammates";
            return Mathf.RoundToInt(mateDistance) + " m from the nearest teammate";
        }
    }
}
