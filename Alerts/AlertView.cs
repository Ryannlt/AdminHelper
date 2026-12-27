using HoldfastGame;
using TMPro;
using UnityEngine;

namespace AdminHelper
{
    internal sealed class AlertView
    {
        private const float RefreshSeconds = 0.1f;
        private const float EdgeMargin = 26f;
        private const float TopMargin = 405f;
        private const float Gap = 8f;
        private const float EnterSeconds = 0.3f;
        private const float MoreHeight = 32f;
        private const float MoreTextSize = 16f;

        private readonly AlertCardView[] _cards = new AlertCardView[AlertFeed.MaxShown];

        private RectTransform _root;
        private TMP_Text _more;
        private RectTransform _moreBox;
        private float _nextRefresh;
        private bool _isMissingReported;

        public bool IsBuilt
        {
            get { return _root != null; }
        }

        public bool IsVisible
        {
            get { return _root != null && _root.gameObject.activeSelf; }
        }

        public void Hide()
        {
            if (IsVisible) _root.gameObject.SetActive(false);
        }

        public void Show(AlertFeed feed)
        {
            if (feed.Cards.Count == 0 || !IsHudShowing() || !Build())
            {
                Hide();
                return;
            }

            bool wasHidden = !_root.gameObject.activeSelf;
            if (wasHidden) _root.gameObject.SetActive(true);
            if (wasHidden || Input.anyKeyDown || Time.unscaledTime >= _nextRefresh) Fill(feed);
            Arrange(feed);
        }

        private static bool IsHudShowing()
        {
            ClientComponentReferenceManager client = GameAccess.Client;
            if (client == null || client.scoreLogUI == null) return false;
            if (client.clientSceneUserInterfaceManager != null && !client.clientSceneUserInterfaceManager.userInterfacePlayerToggle) return false;
            if (client.scoreboardManager != null && client.scoreboardManager.Showing) return false;
            if (client.uiRoundEndPanelManager != null && client.uiRoundEndPanelManager.currentlyShowing) return false;
            return client.mainScreenPanelManager == null || !client.mainScreenPanelManager.CurrentlyShowing;
        }

        private void Fill(AlertFeed feed)
        {
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            PlaceRoot();

            for (int i = 0; i < _cards.Length; i++)
            {
                if (i < feed.Cards.Count) Present(feed.Cards[i], i);
                else _cards[i].Hide();
            }

            _moreBox.gameObject.SetActive(feed.Waiting > 0);
            _more.text = feed.Waiting + " more waiting";
        }

        private void Present(Alert card, int slot)
        {
            _cards[slot].Fill(card, slot == 0);
            if (card.ShownAt.HasValue) return;

            card.ShownAt = Time.unscaledTime;
            AlertSounds.Play();
        }

        private void Arrange(AlertFeed feed)
        {
            float top = 0f;
            int shown = Mathf.Min(feed.Cards.Count, _cards.Length);
            for (int i = 0; i < shown; i++)
            {
                Alert card = feed.Cards[i];
                float entered = EnteredShare(card);
                float timeShare = card.SecondsLeft / Mathf.Max(1f, Settings.AlertSeconds.Value);
                top = _cards[i].MoveTo(new Vector2((1f - entered) * OffScreen(), top), timeShare, entered) + Gap;
            }

            AlertUi.Place(_moreBox, new Rect(0f, top, _more.preferredWidth + MoreHeight, MoreHeight));
        }

        private static float EnteredShare(Alert card)
        {
            if (!card.ShownAt.HasValue) return 0f;

            float left = 1f - Mathf.Clamp01((Time.unscaledTime - card.ShownAt.Value) / EnterSeconds);
            return 1f - left * left * left;
        }

        private static float OffScreen()
        {
            float distance = AlertCardView.Width + EdgeMargin;
            return (Settings.AlertPlace.Value == AlertPlace.Left) ? -distance : distance;
        }

        private void PlaceRoot()
        {
            bool isLeft = Settings.AlertPlace.Value == AlertPlace.Left;
            float side = isLeft ? 0f : 1f;
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(side, 1f);
            _root.anchoredPosition = new Vector2(isLeft ? EdgeMargin : -EdgeMargin, -TopMargin);
            _root.sizeDelta = new Vector2(AlertCardView.Width, 0f);
        }

        public bool Build()
        {
            if (IsBuilt) return true;

            ScoreLogUI feed = GameAccess.Client.scoreLogUI;
            Canvas canvas = (feed.scoreLogObject == null) ? null : feed.scoreLogObject.GetComponentInParent<Canvas>(true);
            if (canvas == null || !AlertUi.Borrow(feed))
            {
                ReportMissing(canvas);
                return false;
            }

            Transform hud = canvas.rootCanvas.transform;
            _root = AlertUi.Node(hud, "AdminHelper_Alerts");
            _root.SetSiblingIndex(BranchOf(feed.scoreLogObject.transform, hud).GetSiblingIndex() + 1);
            for (int i = 0; i < _cards.Length; i++) _cards[i] = new AlertCardView(_root);

            _moreBox = AlertUi.RoundedBox(_root, "More", AlertUi.Window).rectTransform;
            _more = AlertUi.Label(_moreBox, MoreTextSize, AlertUi.Ink);
            _more.alignment = TextAlignmentOptions.Center;
            Stretch(_more.rectTransform);
            _root.gameObject.SetActive(false);
            return true;
        }

        private void ReportMissing(Canvas canvas)
        {
            if (_isMissingReported) return;

            _isMissingReported = true;
            Log.Warn("alert cards cannot show: the kill scroll has no " + (canvas == null ? "canvas" : "row to copy"));
        }

        private static Transform BranchOf(Transform node, Transform root)
        {
            while (node.parent != null && node.parent != root) node = node.parent;
            return node;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
        }
    }
}
