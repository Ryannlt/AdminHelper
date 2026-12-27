using System.Collections.Generic;
using HoldfastGame;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AdminHelper
{
    internal static class GameAccess
    {
        private const float FallbackCompassRange = 50f;

        private static GameConsolePanel _consolePanel;
        private static float _nextConsoleLookup;
        private static float _gameCompassRange = -1f;
        private static string _compassReport;

        public static ClientComponentReferenceManager Client
        {
            get { return ClientComponentReferenceManager.ClientInstance; }
        }

        public static bool IsLoggedInAdmin
        {
            get { return ClientRemoteConsoleAccessManager.loggedOn; }
        }

        public static bool InRound
        {
            get
            {
                ClientComponentReferenceManager client = Client;
                return client != null && client.clientRoundPlayerManager != null;
            }
        }

        public static Camera ActiveCamera
        {
            get
            {
                ClientComponentReferenceManager client = Client;
                if (client == null || client.ownerCameraManager == null) return null;
                Camera camera = client.ownerCameraManager.ActiveCamera;
                if (camera == null) camera = client.ownerCameraManager.ownerCamera;
                return camera;
            }
        }

        public static bool InFreeflight
        {
            get
            {
                ClientComponentReferenceManager client = Client;
                return client != null && client.clientFreeflightCameraManager != null &&
                       client.clientFreeflightCameraManager.currentlyUsingFreeflightCamera;
            }
        }

        public static int SpectatedPlayerId
        {
            get
            {
                ClientComponentReferenceManager client = Client;
                if (client == null || client.clientSpectatorManager == null) return -1;

                ClientRoundPlayer player = client.clientSpectatorManager.currentlySpectatingPlayer;
                return (player == null) ? -1 : player.NetworkPlayerID;
            }
        }

        public static void Spectate(int playerId)
        {
            ClientComponentReferenceManager client = Client;
            if (client == null || client.clientSpectatorManager == null) return;

            client.clientSpectatorManager.SpectateStartRequest(playerId);
        }

        public static FactionCountry AttackingFaction
        {
            get { return RoundFaction(true); }
        }

        public static FactionCountry DefendingFaction
        {
            get { return RoundFaction(false); }
        }

        private static FactionCountry RoundFaction(bool attacking)
        {
            ClientComponentReferenceManager client = Client;
            if (client == null || client.clientGameModeManager == null) return FactionCountry.None;

            RoundGameDetails details = client.clientGameModeManager.CurrentRoundGameDetails;
            if (details == null) return FactionCountry.None;

            return attacking ? details.AttackingFaction : details.DefendingFaction;
        }

        public static int LocalPlayerId
        {
            get
            {
                ClientComponentReferenceManager client = Client;
                if (client == null || client.clientRoundPlayerManager == null) return -1;
                ClientRoundPlayerOwner local = client.clientRoundPlayerManager.LocalPlayer;
                if (local == null) return -1;
                return local.NetworkPlayerID;
            }
        }

        public static bool IsTyping
        {
            get
            {
                ClientComponentReferenceManager client = Client;
                if (client != null && client.clientChatHandler != null && client.clientChatHandler.isChatPaneOpened)
                    return true;

                if (FieldFocused()) return true;

                if (_consolePanel == null && Time.unscaledTime >= _nextConsoleLookup)
                {
                    _nextConsoleLookup = Time.unscaledTime + 2f;
                    _consolePanel = Object.FindObjectOfType<GameConsolePanel>();
                }

                return _consolePanel != null && _consolePanel.Showing;
            }
        }

        private static bool FieldFocused()
        {
            EventSystem system = EventSystem.current;
            if (system == null) return false;

            GameObject selected = system.currentSelectedGameObject;
            if (selected == null) return false;

            TMP_InputField field = selected.GetComponent<TMP_InputField>();
            if (field != null && field.isFocused) return true;

            InputField legacy = selected.GetComponent<InputField>();
            return legacy != null && legacy.isFocused;
        }

        public static void ClearSceneCache()
        {
            _consolePanel = null;
            _nextConsoleLookup = 0f;
            _gameCompassRange = -1f;
            _compassReport = null;
        }

        public static float CompassRange()
        {
            float configured = (Settings.CompassRangeMeters == null) ? 0f : Settings.CompassRangeMeters.Value;
            if (configured > 0f)
            {
                ReportCompass(configured, "from config");
                return configured;
            }

            float game = GameCompassRange();
            if (game > 0f)
            {
                ReportCompass(game, "from the game");
                return game;
            }

            ReportCompass(FallbackCompassRange, "fallback, the game's compass range could not be read");
            return FallbackCompassRange;
        }

        public static float GameCompassRange()
        {
            if (_gameCompassRange > 0f) return _gameCompassRange;

            ClientComponentReferenceManager client = Client;
            if (client == null || client.uiMinimapPanelTracking == null || client.clientGameManager == null) return -1f;

            RoundGameDetails details = client.clientGameManager.CurrentRoundGameDetails;
            if (details == null) return -1f;

            MiniMapPanelTrackingPointerProperties properties = client.uiMinimapPanelTracking.ResolveTrackingPointerProperties(details.GameType);
            if (properties == null || !properties.hideAllysOnDistance || properties.hideAllysDistance <= 0f) return -1f;

            _gameCompassRange = properties.hideAllysDistance;
            return _gameCompassRange;
        }

        private static void ReportCompass(float range, string source)
        {
            string report = range.ToString("0") + " m (" + source + ")";
            if (report == _compassReport) return;

            _compassReport = report;
            Log.Info("compass range " + report);
        }

        public static bool IsMounted(RoundPlayer player)
        {
            if (player == null || player.PlayerBase == null) return false;

            PlayerVehicleRider rider = player.PlayerBase.playerVehicleRider;
            return rider != null && rider.IsRidingOrAnimatingWithMountable;
        }

        public static void CollectPlayers(List<PlayerSnapshot> into)
        {
            into.Clear();

            ClientComponentReferenceManager client = Client;
            if (client == null) return;

            ClientRoundPlayerManager players = client.clientRoundPlayerManager;
            if (players == null) return;

            List<ClientRoundPlayerProxy> remotes = players.roundPlayersList;
            for (int i = 0; i < remotes.Count; i++)
            {
                PlayerSnapshot snapshot;
                if (TrySnapshot(remotes[i], out snapshot)) into.Add(snapshot);
            }

            PlayerSnapshot localSnapshot;
            if (TrySnapshot(players.LocalPlayer, out localSnapshot)) into.Add(localSnapshot);
        }

        private static bool TrySnapshot(RoundPlayer player, out PlayerSnapshot snapshot)
        {
            snapshot = default(PlayerSnapshot);

            if (player == null || player.PlayerBase == null || !player.PlayerBase.SpawnedAndAlive) return false;
            if (player.PlayerTransformData == null || player.PlayerStartData == null) return false;

            PlayerBase playerBase = player.PlayerBase;

            snapshot.Player = player;
            snapshot.PlayerId = player.NetworkPlayerID;
            snapshot.Name = ResolveName(player);
            snapshot.Position = player.PlayerTransformData.position;
            snapshot.Faction = player.PlayerStartData.Faction;
            snapshot.Class = player.PlayerStartData.ClassType;
            snapshot.IsCavalry = playerBase.IsCavalry;
            snapshot.Mounted = playerBase.playerVehicleRider != null && playerBase.playerVehicleRider.IsRidingOrAnimatingWithMountable;
            snapshot.IsArtillery = playerBase.IsArty;
            snapshot.IsBot = player.PlayerRoundInformation != null && player.PlayerRoundInformation.IsCarbonPlayer;
            return true;
        }

        public static string ClassIcon(RoundPlayer player)
        {
            ClientGameManager game = (Client == null) ? null : Client.clientGameManager;
            bool isFrontlines = game != null && game.CurrentRoundGameDetails != null && game.CurrentRoundGameDetails.FrontlinesMode;
            return (isFrontlines ? "WW1_" : string.Empty) + player.PlayerStartData.ClassType;
        }

        public static bool IsAlive(int playerId)
        {
            RoundPlayer player = ResolvePlayer(playerId);
            return player != null && player.PlayerBase != null && player.PlayerBase.SpawnedAndAlive;
        }

        public static PlayerLife LifeOf(int playerId)
        {
            if (ResolvePlayer(playerId) == null) return PlayerLife.Gone;
            return IsAlive(playerId) ? PlayerLife.Alive : PlayerLife.Dead;
        }

        public static string ResolveName(RoundPlayer player)
        {
            RoundPlayerInformation info = player.PlayerRoundInformation;
            if (info == null || info.InitialDetails == null) return "Player " + player.NetworkPlayerID;

            PlayerInitialDetails details = info.InitialDetails;
            string name = string.IsNullOrEmpty(details.DisplayName) ? details.Name : details.DisplayName;
            if (string.IsNullOrEmpty(name)) return "Player " + player.NetworkPlayerID;
            return name;
        }

        public static RoundPlayer ResolvePlayer(int playerId)
        {
            if (playerId < 0) return null;

            ClientComponentReferenceManager client = Client;
            if (client == null || client.clientRoundPlayerManager == null) return null;

            return client.clientRoundPlayerManager.ResolveRoundPlayer(playerId);
        }

        public static bool AreEnemies(int firstId, int secondId)
        {
            if (firstId == secondId) return false;

            RoundPlayer first = ResolvePlayer(firstId);
            RoundPlayer second = ResolvePlayer(secondId);
            if (first == null || second == null) return true;

            return AreEnemies(first, second);
        }

        public static bool AreEnemies(RoundPlayer first, RoundPlayer second)
        {
            if (first == null || second == null) return true;
            if (first.PlayerStartData == null || second.PlayerStartData == null) return true;

            return first.PlayerStartData.Faction != second.PlayerStartData.Faction;
        }

        public static bool IsCarryingFlag(int playerId, out CarryableObjectType flag)
        {
            flag = CarryableObjectType.None;
            if (playerId < 0) return false;

            ClientComponentReferenceManager client = Client;
            if (client == null || client.clientCarryableObjectManager == null) return false;

            CarryableObjectType left;
            CarryableObjectType right;
            if (!client.clientCarryableObjectManager.ResolvePlayerCarryableObjects(playerId, out left, out right))
                return false;

            if (FlagTypes.IsFlag(left))
            {
                flag = left;
                return true;
            }

            if (FlagTypes.IsFlag(right))
            {
                flag = right;
                return true;
            }

            return false;
        }

        public static InteractableObjectCollection Interactables
        {
            get
            {
                ClientComponentReferenceManager client = Client;
                if (client == null || client.clientEnvironmentInteractableObjectManager == null) return null;
                return client.clientEnvironmentInteractableObjectManager.AllObjects;
            }
        }

        public static bool IsInsideOfficerLine(RoundPlayer player)
        {
            ClientComponentReferenceManager client = Client;
            if (client == null || client.clientHighCommandOrderManager == null) return false;

            return client.clientHighCommandOrderManager.IsPlayerInsideAnyOfficerLine(player);
        }
    }
}
