namespace AdminHelper
{
    internal sealed class KillSymbol
    {
        public const string MeleeIcon = "hui-trait-sword-specialisation";
        public const string SpacingIcon = "hui-trait-mounted-sword-specialist";
        public const string FicIcon = "hui-trait-musket-specialisation";

        private const string RuleBreakHex = "E03C31";

        public static readonly KillSymbol Melee = new KillSymbol
        {
            _icon = MeleeIcon, _fallback = "IN MELEE", HeightShare = 0.658f
        };

        public static readonly KillSymbol Spacing = new KillSymbol
        {
            _icon = SpacingIcon, _fallback = "OUT OF SPACING", HeightShare = 0.867f, _isRuleBreak = true
        };

        public static readonly KillSymbol Fic = new KillSymbol
        {
            _icon = FicIcon, _fallback = "FIC", HeightShare = 0.8f, _isRuleBreak = true
        };

        private string _icon;
        private string _fallback;
        private bool _isRuleBreak;

        private KillSymbol()
        {
        }

        public float HeightShare { get; private set; }

        public bool HasIcon
        {
            get { return RyLib.TextIcons.Tag(_icon) != null; }
        }

        public string Text
        {
            get
            {
                string text = RyLib.TextIcons.Tag(_icon) ?? _fallback;
                return _isRuleBreak ? "<color=#" + RuleBreakHex + ">" + text + "</color>" : text;
            }
        }
    }
}
