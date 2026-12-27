namespace AdminHelper
{
    internal static class AlertSymbols
    {
        public const string RamboIcon = "hui-trait-rank-dicipline";

        public static string For(AlertKind kind)
        {
            return RyLib.TextIcons.Tag(IconOf(kind)) ?? string.Empty;
        }

        private static string IconOf(AlertKind kind)
        {
            switch (kind)
            {
                case AlertKind.Teamkill: return RyLib.StockIcon.Skull;
                case AlertKind.Fic: return KillSymbol.FicIcon;
                case AlertKind.OutOfSpacing: return KillSymbol.SpacingIcon;
                default: return RamboIcon;
            }
        }
    }
}
