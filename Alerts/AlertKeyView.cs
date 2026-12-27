using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdminHelper
{
    internal sealed class AlertKeyView
    {
        private const float Height = 26f;
        private const float CapPad = 16f;
        private const float Gap = 8f;
        private const float After = 20f;
        private const float CapTextSize = 15f;
        private const float TextSize = 16f;

        private readonly Image _cap;
        private readonly TMP_Text _key;
        private readonly TMP_Text _label;

        public AlertKeyView(Transform parent)
        {
            _cap = AlertUi.RoundedBox(parent, "Key", AlertUi.KeyCap);
            _key = AlertUi.Label(_cap.transform, CapTextSize, AlertUi.KeyText);
            _key.alignment = TextAlignmentOptions.Center;
            _key.fontStyle = FontStyles.Bold;
            _label = AlertUi.Label(parent, TextSize, AlertUi.Ink);
        }

        public void Hide()
        {
            _cap.gameObject.SetActive(false);
            _label.gameObject.SetActive(false);
        }

        public Vector2 Show(Vector2 at, KeyCode key, string label)
        {
            _cap.gameObject.SetActive(true);
            _label.gameObject.SetActive(true);
            _key.text = AlertUi.KeyName(key);
            _label.text = label;

            float capWidth = Mathf.Max(Height, Mathf.Ceil(_key.preferredWidth) + CapPad);
            float labelWidth = Mathf.Ceil(_label.preferredWidth) + 1f;
            AlertUi.Place(_cap.rectTransform, new Rect(at.x, at.y, capWidth, Height));
            AlertUi.Place(_key.rectTransform, new Rect(0f, 0f, capWidth, Height));
            AlertUi.Place(_label.rectTransform, new Rect(at.x + capWidth + Gap, at.y, labelWidth, Height));
            return new Vector2(at.x + capWidth + Gap + labelWidth + After, at.y);
        }

        public void Tint(Color color)
        {
            _label.color = color;
        }
    }
}
