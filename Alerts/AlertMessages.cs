namespace AdminHelper
{
    internal static class AlertMessages
    {
        public const string FarFromGroup = " You were too far from your group.";

        public static string Slain(AlertKind kind)
        {
            return "Slain by admin for " + OffenseOf(kind) + ".";
        }

        public static string Slapped(AlertKind kind)
        {
            return "Slapped by admin for " + OffenseOf(kind) + ".";
        }

        public static string Revived(AlertKind kind)
        {
            return "Revived by admin because " + DeathOf(kind) + ".";
        }

        public static string Teleported(bool isRegiment)
        {
            return isRegiment ? "Admin teleported you to your regiment." : "Admin teleported you to your closest teammate.";
        }

        private static string OffenseOf(AlertKind kind)
        {
            switch (kind)
            {
                case AlertKind.Teamkill: return "teamkilling";
                case AlertKind.Fic: return "FIC (firing your gun while in melee)";
                case AlertKind.OutOfSpacing: return "attacking out of spacing, too far from your cavalry unit";
                default: return "RAMBO (fighting alone, too far from your group)";
            }
        }

        private static string DeathOf(AlertKind kind)
        {
            switch (kind)
            {
                case AlertKind.Teamkill: return "you were teamkilled";
                case AlertKind.Fic: return "you were killed by FIC (a player firing their gun while in melee)";
                case AlertKind.OutOfSpacing: return "you were killed by a rider who was out of spacing";
                default: return "you were killed by a RAMBO (a player fighting alone, too far from their group)";
            }
        }
    }
}
