using HoldfastGame;

namespace AdminHelper
{
    internal static class AlertActions
    {
        public static void Run(AlertOrder order, AlertKind kind)
        {
            for (int i = 0; i < order.Offenders.Count; i++) Punish(order.OffenderAction, order.Offenders[i], kind);

            for (int i = 0; i < order.Victims.Count; i++)
            {
                GameAccess.Client.clientBannedPlayersManager.RequestPlayerRevive(order.Victims[i], AlertMessages.Revived(order.CauseOf(order.Victims[i])));
            }
        }

        private static void Punish(AlertAction action, int playerId, AlertKind kind)
        {
            ClientBannedPlayersManager requests = GameAccess.Client.clientBannedPlayersManager;
            switch (action)
            {
                case AlertAction.SlayPlayer:
                    requests.RequestPlayerSlay(playerId, AlertMessages.Slain(kind));
                    break;
                case AlertAction.SlapPlayer:
                    requests.RequestPlayerSlap(playerId, AlertMessages.Slapped(kind), 0);
                    break;
                case AlertAction.RegimentTeleport:
                    RowActions.SendToRegiment(playerId, kind == AlertKind.RamboDanger || kind == AlertKind.Rambo ? AlertMessages.FarFromGroup : string.Empty);
                    break;
            }
        }
    }
}
