using System.Collections.Generic;

namespace AdminHelper
{
    internal struct AlertLimits
    {
        public float Seconds;
        public float GroupMeters;
    }

    internal sealed class AlertFeed
    {
        public const int MaxShown = 3;

        private const float MaxWaitSeconds = 60f;

        public readonly List<Alert> Cards = new List<Alert>();

        public Alert Top
        {
            get { return (Cards.Count == 0) ? null : Cards[0]; }
        }

        public int Waiting
        {
            get { return (Cards.Count > MaxShown) ? Cards.Count - MaxShown : 0; }
        }

        public void Raise(AlertEvent raised, AlertLimits limits, float now)
        {
            if (raised.Kind == AlertKind.RamboDanger && HasKillBy(raised.Player.Id)) return;
            if (raised.Kind == AlertKind.Rambo) DropDanger(raised.Player.Id);

            Alert card = Find(raised, limits.GroupMeters);
            if (card == null)
            {
                card = new Alert(raised.Kind, raised.Faction);
                Cards.Add(card);
            }

            card.Add(raised, now);
            card.SecondsLeft = limits.Seconds;
        }

        public void Tick(float seconds)
        {
            for (int i = 0; i < Cards.Count; i++)
            {
                if (i < MaxShown) Cards[i].SecondsLeft -= seconds;
                else Cards[i].WaitedSeconds += seconds;
            }

            Cards.RemoveAll(IsOver);
        }

        public void Dismiss()
        {
            if (Cards.Count > 0) Cards.RemoveAt(0);
        }

        public List<Alert> OthersAbout(Alert card)
        {
            return Cards.FindAll(other => other != card && !other.IsDone && other.InvolvesAnyOf(card));
        }

        private bool HasKillBy(int playerId)
        {
            return Cards.Exists(card => card.Kind == AlertKind.Rambo && card.Involves(playerId));
        }

        private void DropDanger(int playerId)
        {
            for (int i = Cards.Count - 1; i >= 0; i--)
            {
                Alert card = Cards[i];
                if (card.Kind != AlertKind.RamboDanger || card.IsDone) continue;

                card.Players.RemoveAll(player => player.Id == playerId);
                if (card.Players.Count == 0) Cards.RemoveAt(i);
            }
        }

        private Alert Find(AlertEvent raised, float groupMeters)
        {
            Alert near = null;
            for (int i = 0; i < Cards.Count; i++)
            {
                Alert card = Cards[i];
                if (card.IsDone || card.Kind != raised.Kind || card.Faction != raised.Faction) continue;
                if (card.Involves(raised.Player.Id)) return card;
                if (near == null && (card.Position - raised.Position).magnitude <= groupMeters) near = card;
            }

            return near;
        }

        private static bool IsOver(Alert card)
        {
            return card.SecondsLeft <= 0f || card.WaitedSeconds > MaxWaitSeconds;
        }
    }
}
