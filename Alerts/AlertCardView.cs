using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdminHelper
{
    internal sealed class AlertCardView
    {
        public const float Width = 440f;

        private const float Height = 104f;
        private const float KeysHeight = 48f;
        private const float TextLeft = 73f;
        private const float KeysLeft = 17f;
        private const float TimeHeight = 3f;
        private const float NoteHeight = 26f;
        private const float SymbolSize = 40f;
        private const float HeadingSize = 22f;
        private const float BodySize = 18f;
        private const float SmallSize = 16f;

        private static readonly Rect StripeArea = new Rect(0f, 0f, 3f, Height);
        private static readonly Rect SymbolArea = new Rect(14f, 12f, 52f, 48f);
        private static readonly Rect TitleArea = new Rect(TextLeft, 10f, 230f, 30f);
        private static readonly Rect FactionArea = new Rect(306f, 12f, 120f, 26f);
        private static readonly Rect WhoArea = new Rect(TextLeft, 40f, 353f, 26f);
        private static readonly Rect WhatArea = new Rect(TextLeft, 67f, 353f, 24f);
        private static readonly Rect RuleArea = new Rect(KeysLeft, 100f, 409f, 1f);
        private static readonly Vector2 KeysStart = new Vector2(KeysLeft, 111f);

        private readonly Image _back;
        private readonly CanvasGroup _fade;
        private readonly Image _stripe;
        private readonly Image _rule;
        private readonly Image _time;
        private readonly TMP_Text _symbol;
        private readonly TMP_Text _title;
        private readonly TMP_Text _faction;
        private readonly TMP_Text _who;
        private readonly TMP_Text _what;
        private readonly TMP_Text _note;
        private readonly AlertKeyView _spectate;
        private readonly AlertKeyView _action;
        private readonly AlertKeyView _dismiss;

        public AlertCardView(Transform parent)
        {
            _back = AlertUi.RoundedBox(parent, "Alert", AlertUi.Window);
            _fade = _back.gameObject.AddComponent<CanvasGroup>();
            Transform root = _back.transform;
            _stripe = Strip(root, StripeArea);
            _rule = Strip(root, RuleArea);
            _rule.color = AlertUi.Line;
            _time = Strip(root, new Rect(0f, 0f, Width, TimeHeight));
            _time.color = AlertUi.Dim;
            _symbol = Text(SymbolArea, SymbolSize, AlertUi.Refused);
            _symbol.alignment = TextAlignmentOptions.Center;
            _title = Text(TitleArea, HeadingSize, AlertUi.Ink);
            _title.fontStyle = FontStyles.Bold;
            _faction = Text(FactionArea, SmallSize, AlertUi.Dim);
            _faction.alignment = TextAlignmentOptions.Right;
            _who = Text(WhoArea, BodySize, AlertUi.Ink);
            _what = Text(WhatArea, SmallSize, AlertUi.Dim);
            _note = Text(new Rect(KeysStart.x, KeysStart.y, Width - KeysLeft, NoteHeight), SmallSize, AlertUi.Ok);
            _spectate = new AlertKeyView(root);
            _action = new AlertKeyView(root);
            _dismiss = new AlertKeyView(root);
        }

        public void Hide()
        {
            _back.gameObject.SetActive(false);
        }

        public void Fill(Alert card, bool isTop)
        {
            _back.gameObject.SetActive(true);
            _stripe.color = RyLib.Factions.Color(card.Faction);
            _symbol.text = AlertSymbols.For(card.Kind);
            _title.text = AlertText.Title(card);
            _faction.text = RyLib.Factions.Name(card.Faction);
            _who.text = "<sprite name=" + card.Players[0].ClassIcon + ">  " + AlertText.Who(card) + (AlertDesk.HasLivingPlayer(card) ? string.Empty : " (dead)");
            _what.text = AlertText.What(card);
            _rule.gameObject.SetActive(isTop);
            FillKeys(card, isTop);
        }

        public float MoveTo(Vector2 corner, float timeShare, float entered)
        {
            float height = _rule.gameObject.activeSelf ? Height + KeysHeight : Height;
            _fade.alpha = entered;
            AlertUi.Place(_back.rectTransform, new Rect(corner.x, corner.y, Width, height));
            _stripe.rectTransform.sizeDelta = new Vector2(StripeArea.width, height);
            AlertUi.Place(_time.rectTransform, new Rect(0f, height - TimeHeight, Width * Mathf.Clamp01(timeShare), TimeHeight));
            return corner.y + height;
        }

        private void FillKeys(Alert card, bool isTop)
        {
            _spectate.Hide();
            _action.Hide();
            _dismiss.Hide();
            _note.text = (isTop && card.IsDone) ? card.Note : string.Empty;
            if (!isTop || card.IsDone) return;

            Vector2 at = KeysStart;
            if (AlertDesk.CanSpectate(card)) at = _spectate.Show(at, Settings.AlertSpectateKeyCode, "Spectate");
            at = FillAction(card, at);
            _dismiss.Show(at, Settings.AlertDismissKeyCode, "Dismiss");
        }

        private Vector2 FillAction(Alert card, Vector2 at)
        {
            string action = AlertDesk.ActionText(card);
            if (action == null) return at;

            bool isArmed = card.IsArmed(Time.time);
            _action.Tint(isArmed ? AlertUi.Refused : AlertUi.Ink);
            return _action.Show(at, Settings.AlertActionKeyCode, isArmed ? "Confirm" : action);
        }

        private TMP_Text Text(Rect area, float size, Color color)
        {
            TMP_Text text = AlertUi.Label(_back.transform, size, color);
            AlertUi.Place(text.rectTransform, area);
            return text;
        }

        private static Image Strip(Transform parent, Rect area)
        {
            Image strip = AlertUi.Box(parent, "Strip", Color.white);
            AlertUi.Place(strip.rectTransform, area);
            return strip;
        }
    }
}
