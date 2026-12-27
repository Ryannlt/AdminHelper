using System;
using System.Globalization;
using TMPro;

namespace AdminHelper
{
    internal struct SymbolFit
    {
        private const float ClassIconShare = 0.87f;
        private const string OwnSheetPrefix = "RyLib_";

        private struct Box
        {
            public float Height;
            public float Middle;
            public float Baseline;
        }

        private Box _classIcon;
        private Box _symbol;

        public static SymbolFit Measure(TMP_Text row)
        {
            SymbolFit fit = new SymbolFit();
            row.ForceMeshUpdate(true);

            TMP_TextInfo info = row.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo character = info.characterInfo[i];
                if (character.elementType != TMP_TextElementType.Sprite || character.spriteAsset == null) continue;

                bool isOwn = character.spriteAsset.name.StartsWith(OwnSheetPrefix, StringComparison.Ordinal);
                if (isOwn) fit._symbol = BoxOf(character);
                else fit._classIcon = BoxOf(character);
            }

            return fit;
        }

        public string Apply(KillSymbol symbol)
        {
            if (!symbol.HasIcon || _symbol.Height <= 0f || _classIcon.Height <= 0f) return symbol.Text;

            float scale = _classIcon.Height * ClassIconShare / (_symbol.Height * symbol.HeightShare);
            float offset = _classIcon.Middle - _symbol.Baseline - (_symbol.Middle - _symbol.Baseline) * scale;
            return "<voffset=" + Number(offset) + "px><size=" + Number(scale * 100f) + "%>" + symbol.Text + "</size></voffset>";
        }

        private static Box BoxOf(TMP_CharacterInfo character)
        {
            Box box = new Box();
            box.Height = character.topLeft.y - character.bottomLeft.y;
            box.Middle = (character.topLeft.y + character.bottomLeft.y) * 0.5f;
            box.Baseline = character.baseLine;
            return box;
        }

        private static string Number(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
