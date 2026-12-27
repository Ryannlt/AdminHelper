using HoldfastGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdminHelper
{
    internal static class AlertUi
    {
        public static readonly Color Window = new Color(0.11f, 0.09f, 0.106f, 0.97f);
        public static readonly Color Line = new Color(0.227f, 0.188f, 0.22f);
        public static readonly Color Ink = new Color(0.949f, 0.925f, 0.937f);
        public static readonly Color Dim = new Color(0.604f, 0.561f, 0.588f);
        public static readonly Color Refused = new Color(1f, 0.302f, 0.302f);
        public static readonly Color Ok = new Color(0.498f, 0.82f, 0.545f);
        public static readonly Color KeyCap = new Color(0.96f, 0.96f, 0.96f);
        public static readonly Color KeyText = new Color(0.09f, 0.07f, 0.1f);

        private static readonly Vector4 LineRoom = new Vector4(0f, -12f, 0f, -12f);

        private static TMP_Text _textStyle;
        private static Image _boxStyle;

        public static bool Borrow(ScoreLogUI feed)
        {
            ScoreLogUIEntry row = feed.logPrefab;
            if (row == null || row.scoreLogString == null) return false;

            _textStyle = row.scoreLogString;
            _boxStyle = row.backgroundImage;
            return true;
        }

        public static RectTransform Node(Transform parent, string name)
        {
            GameObject host = new GameObject(name, typeof(RectTransform));
            host.layer = parent.gameObject.layer;
            RectTransform rect = (RectTransform)host.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Place(RectTransform rect, Rect area)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(area.x, -area.y);
            rect.sizeDelta = area.size;
        }

        public static Image Box(Transform parent, string name, Color color)
        {
            Image box = Node(parent, name).gameObject.AddComponent<Image>();
            box.color = color;
            box.raycastTarget = false;
            return box;
        }

        public static Image RoundedBox(Transform parent, string name, Color color)
        {
            Image box = Box(parent, name, color);
            if (_boxStyle == null) return box;

            box.sprite = _boxStyle.sprite;
            box.type = _boxStyle.type;
            box.pixelsPerUnitMultiplier = _boxStyle.pixelsPerUnitMultiplier;
            return box;
        }

        public static TMP_Text Label(Transform parent, float size, Color color)
        {
            TMP_Text label = Node(parent, "Label").gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _textStyle.font;
            label.spriteAsset = _textStyle.spriteAsset;
            label.fontSize = size;
            label.color = color;
            label.margin = LineRoom;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.alignment = TextAlignmentOptions.Left;
            label.raycastTarget = false;
            return label;
        }

        public static string KeyName(KeyCode key)
        {
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return (key - KeyCode.Alpha0).ToString();

            switch (key)
            {
                case KeyCode.Semicolon: return ";";
                case KeyCode.Quote: return "'";
                case KeyCode.Slash: return "/";
                case KeyCode.Backslash: return "\\";
                case KeyCode.Comma: return ",";
                case KeyCode.Period: return ".";
                case KeyCode.LeftBracket: return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.Minus: return "-";
                case KeyCode.Equals: return "=";
                case KeyCode.BackQuote: return "`";
                default: return key.ToString();
            }
        }
    }
}
