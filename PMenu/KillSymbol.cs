namespace AdminHelper
{
    internal sealed class KillSymbol
    {
        private const string RuleBreakHex = "E03C31";

        public static readonly KillSymbol Melee = new KillSymbol
        {
            _icon = "hui-trait-sword-specialisation", _fallback = "IN MELEE", HeightShare = 0.658f
        };

        public static readonly KillSymbol Spacing = new KillSymbol
        {
            _icon = "hui-trait-mounted-sword-specialist", _fallback = "OUT OF SPACING", HeightShare = 0.867f, _isRuleBreak = true
        };

        public static readonly KillSymbol Fic = new KillSymbol
        {
            _icon = "hui-trait-musket-specialisation", _fallback = "FIC", HeightShare = 0.8f, _isRuleBreak = true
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
