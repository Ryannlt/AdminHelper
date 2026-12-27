using System;
using System.Collections.Generic;

namespace AdminHelper
{
    internal enum PlayerLife
    {
        Gone,
        Dead,
        Alive
    }

    internal sealed class AlertOrder
    {
        public readonly List<int> Offenders = new List<int>();
        public readonly List<int> Victims = new List<int>();

        private AlertAction _action;

        public AlertAction OffenderAction
        {
            get { return (_action == AlertAction.SlayAndRevive) ? AlertAction.SlayPlayer : _action; }
        }

        public bool IsEmpty
        {
            get { return Offenders.Count == 0 && Victims.Count == 0; }
        }

        public bool NeedsConfirm
        {
            get { return Offenders.Count > 0 && OffenderAction != AlertAction.RegimentTeleport; }
        }

        public string Label
        {
            get
            {
                string revive = Part(AlertAction.ReviveVictim, Victims.Count);
                if (Offenders.Count == 0) return revive;

                string offender = Part(OffenderAction, Offenders.Count);
                return (Victims.Count == 0) ? offender : offender + " + " + revive;
            }
        }

        public void Prepare(Alert card, AlertAction action, Func<int, PlayerLife> lifeOf)
        {
            _action = action;
            Offenders.Clear();
            Victims.Clear();
            if (action == AlertAction.None) return;

            if (action != AlertAction.ReviveVictim) Collect(card.Players, PlayerLife.Alive, lifeOf, Offenders);
            if (action == AlertAction.ReviveVictim || action == AlertAction.SlayAndRevive) Collect(card.Victims, PlayerLife.Dead, lifeOf, Victims);
        }

        public static string NameOf(AlertAction action)
        {
            switch (action)
            {
                case AlertAction.ReviveVictim: return "Revive";
                case AlertAction.SlayPlayer: return "Slay";
                case AlertAction.SlayAndRevive: return "Slay + Revive";
                case AlertAction.SlapPlayer: return "Slap";
                case AlertAction.RegimentTeleport: return "Reg TP";
                default: return "None";
            }
        }

        private static string Part(AlertAction action, int count)
        {
            return (count > 1) ? NameOf(action) + " " + count : NameOf(action);
        }

        private static void Collect(List<AlertPlayer> players, PlayerLife wanted, Func<int, PlayerLife> lifeOf, List<int> into)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (lifeOf(players[i].Id) == wanted) into.Add(players[i].Id);
            }
        }
    }
}
