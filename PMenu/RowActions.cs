using System.Collections.Generic;
using HoldfastGame;
using UnityEngine;

namespace AdminHelper
{
    internal static class RowActions
    {
        private const float ReviveWaitSeconds = 4f;

        private struct Pending
        {
            public int PlayerId;
            public float Deadline;
        }

        private static readonly List<Pending> Waiting = new List<Pending>();
        private static readonly List<PlayerSnapshot> Players = new List<PlayerSnapshot>();
        private static readonly List<TeleportCandidate> Friends = new List<TeleportCandidate>();
        private static readonly RegimentTarget Target = new RegimentTarget();

        public static void Register()
        {
            RyLib.PlayerRow.AddAction(AdminHelperMod.Guid, "Reg TP", RyLib.StockRowButton.Bring, SendToRegiment, Enabled);
            RyLib.PlayerRow.AddAction(AdminHelperMod.Guid, "Rez + Reg TP", RyLib.StockRowButton.Revive, ReviveThenSend, Enabled);
        }

        private static bool Enabled()
        {
            return Settings.RowActionsEnabled != null && Settings.RowActionsEnabled.Value;
        }

        public static void Reset()
        {
            Waiting.Clear();
            Players.Clear();
            Friends.Clear();
        }

        public static void Tick()
        {
            for (int i = Waiting.Count - 1; i >= 0; i--)
            {
                Pending pending = Waiting[i];

                if (GameAccess.IsAlive(pending.PlayerId))
                {
                    Waiting.RemoveAt(i);
                    SendToRegiment(pending.PlayerId);
                    continue;
                }

                if (Time.time < pending.Deadline) continue;

                Waiting.RemoveAt(i);
                Log.Warn("player " + pending.PlayerId + " never came back alive, so the teleport was dropped.");
            }
        }

        private static void ReviveThenSend(int playerId)
        {
            if (GameAccess.IsAlive(playerId))
            {
                SendToRegiment(playerId);
                return;
            }

            ClientComponentReferenceManager client = GameAccess.Client;
            if (client == null || client.clientBannedPlayersManager == null) return;

            client.clientBannedPlayersManager.RequestPlayerRevive(playerId, "Revived by admin.");

            for (int i = 0; i < Waiting.Count; i++)
            {
                if (Waiting[i].PlayerId == playerId) return;
            }

            Pending pending;
            pending.PlayerId = playerId;
            pending.Deadline = Time.time + ReviveWaitSeconds;
            Waiting.Add(pending);
        }

        private static void SendToRegiment(int playerId)
        {
            SendToRegiment(playerId, string.Empty);
        }

        internal static void SendToRegiment(int playerId, string note)
        {
            bool isRegiment;
            int destination = ResolveDestination(playerId, out isRegiment);
            if (destination == RegimentTarget.Nobody)
            {
                Log.Warn("no living regiment mate or teammate to send player " + playerId + " to.");
                return;
            }

            ClientComponentReferenceManager client = GameAccess.Client;
            if (client == null || client.pMenuPanel == null) return;

            client.pMenuPanel.ManualConsoleExecute("rc teleport " + playerId + " " + destination);
            if (Settings.TeleportMessage.Value && GameAccess.IsAlive(playerId) && client.clientAdminBroadcastMessageManager != null)
            {
                client.clientAdminBroadcastMessageManager.RequestPrivateMessage(playerId, AlertMessages.Teleported(isRegiment) + note);
            }
        }

        private static int ResolveDestination(int playerId, out bool isRegiment)
        {
            isRegiment = false;
            RoundPlayer target = GameAccess.ResolvePlayer(playerId);
            if (target == null || target.PlayerStartData == null) return RegimentTarget.Nobody;

            CollectFriends(target);

            TeleportCandidate player = new TeleportCandidate();
            player.PlayerId = playerId;
            player.Position = (target.PlayerTransformData == null) ? Vector3.zero : target.PlayerTransformData.position;
            player.Class = target.PlayerStartData.ClassType;
            player.Tag = Tag(target);
            return Target.Pick(player, Friends, out isRegiment);
        }

        private static void CollectFriends(RoundPlayer target)
        {
            Friends.Clear();
            GameAccess.CollectPlayers(Players);

            for (int i = 0; i < Players.Count; i++)
            {
                PlayerSnapshot player = Players[i];
                if (player.PlayerId == target.NetworkPlayerID || player.Faction != target.PlayerStartData.Faction) continue;

                TeleportCandidate friend = new TeleportCandidate();
                friend.PlayerId = player.PlayerId;
                friend.Position = player.Position;
                friend.Class = player.Class;
                friend.Tag = Tag(player.Player);
                friend.AliveSeconds = player.Player.PlayerBase.TimeSinceSpawned;
                Friends.Add(friend);
            }
        }

        private static string Tag(RoundPlayer player)
        {
            if (player == null) return string.Empty;

            RoundPlayerInformation info = player.PlayerRoundInformation;
            if (info == null || info.InitialDetails == null) return string.Empty;

            return TextSearch.Normalize(info.InitialDetails.RegimentTag);
        }
    }
}
