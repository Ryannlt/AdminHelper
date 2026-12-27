using System.Collections.Generic;
using HoldfastGame;
using UnityEngine;

namespace AdminHelper
{
    internal static class AlertDesk
    {
        private static readonly AlertFeed Feed = new AlertFeed();
        private static readonly RamboWatch Rambos = new RamboWatch();
        private static readonly AlertView View = new AlertView();
        private static readonly AlertOrder Order = new AlertOrder();
        private static readonly AlertWarmup Warmup = new AlertWarmup();

        private static bool IsOn
        {
            get
            {
                return Settings.Enabled.Value && Settings.AlertsEnabled.Value && GameAccess.IsLoggedInAdmin && GameAccess.InRound;
            }
        }

        private static bool IsShowing
        {
            get { return Settings.AlertsWithoutUi.Value || AdminHelperMod.OverlayVisible || IsSpectatingFromFreeflight; }
        }

        private static bool IsSpectatingFromFreeflight
        {
            get { return Settings.RamboUi.Value == RamboUiMode.FreeflightOnly && GameAccess.SpectatedPlayerId >= 0; }
        }

        public static void Reset()
        {
            Feed.Cards.Clear();
            Rambos.Reset();
            View.Hide();
        }

        public static void Prepare()
        {
            if (Settings.AlertsEnabled.Value) Warmup.Step(View);
        }

        public static void Tick()
        {
            if (!IsOn)
            {
                Reset();
                return;
            }

            Feed.Tick(Time.deltaTime);
            if (!IsShowing)
            {
                View.Hide();
                return;
            }

            HoldWhileWatching();
            if (View.IsVisible && !GameAccess.IsTyping) PollKeys();
            View.Show(Feed);
        }

        public static void Kill(ClientRoundPlayer killer, ClientRoundPlayer victim, KillMark mark)
        {
            if (killer == null || victim == null || killer == victim) return;

            if (mark.Teamkill) RaiseKill(AlertKind.Teamkill, killer, victim);
            if (mark.Multicharge) RaiseKill(AlertKind.OutOfSpacing, killer, victim);
            if (mark.Fic) RaiseKill(AlertKind.Fic, killer, victim);
            if (!mark.Teamkill && !IsCovered(mark)) RaiseRamboKill(killer, victim);
        }

        public static void Fic(int shooterId)
        {
            Raise(About(AlertKind.Fic, GameAccess.ResolvePlayer(shooterId)));
        }

        public static void Watch(List<ScoredPlayer> watched)
        {
            if (!IsOn || !IsShowing || !Settings.AlertRamboDanger.Value) return;

            for (int i = 0; i < watched.Count; i++)
            {
                if (!IsRambo(watched[i]) || watched[i].Danger < Settings.AlertDangerIndex.Value) continue;
                if (Rambos.IsNew(watched[i].PlayerId, Settings.AlertDangerAgainSeconds.Value, Time.time)) Raise(AboutRambo(AlertKind.RamboDanger, watched[i]));
            }
        }

        public static bool CanSpectate(Alert card)
        {
            return (GameAccess.InFreeflight || GameAccess.SpectatedPlayerId >= 0) && HasLivingPlayer(card);
        }

        public static bool HasLivingPlayer(Alert card)
        {
            return NextToWatch(card) >= 0;
        }

        public static string ActionText(Alert card)
        {
            ReadyOrder(card);
            return Order.IsEmpty ? null : Order.Label;
        }

        private static void RaiseKill(AlertKind kind, ClientRoundPlayer killer, ClientRoundPlayer victim)
        {
            bool isInMelee = MeleeTracker.Query(victim.NetworkPlayerID) == MeleeTracker.State.InMelee;
            if (kind == AlertKind.Teamkill && isInMelee && !Settings.AlertTeamkillInMelee.Value) return;

            AlertEvent raised = About(kind, killer);
            raised.Victim = Describe(victim);
            raised.VictimInMelee = isInMelee;
            Raise(raised);
        }

        private static void RaiseRamboKill(ClientRoundPlayer killer, ClientRoundPlayer victim)
        {
            ScoredPlayer scored;
            if (!AdminHelperMod.TryScored(killer.NetworkPlayerID, out scored) || !IsRambo(scored)) return;

            AlertEvent raised = AboutRambo(AlertKind.Rambo, scored);
            raised.Victim = Describe(victim);
            Raise(raised);
        }

        private static bool IsCovered(KillMark mark)
        {
            return (mark.Fic && Settings.AlertsFor(AlertKind.Fic)) || (mark.Multicharge && Settings.AlertsFor(AlertKind.OutOfSpacing));
        }

        private static bool IsRambo(ScoredPlayer scored)
        {
            scored.Fic = false;
            return WorldLayer.Tag(scored) == RamboTag.Rambo;
        }

        private static AlertEvent AboutRambo(AlertKind kind, ScoredPlayer scored)
        {
            AlertEvent raised = About(kind, GameAccess.ResolvePlayer(scored.PlayerId));
            raised.MateDistance = scored.MateDistance;
            raised.Danger = scored.Danger;
            return raised;
        }

        private static void Raise(AlertEvent raised)
        {
            if (raised.Player.Name == null || !IsOn || !Settings.AlertsFor(raised.Kind)) return;

            AlertLimits limits = new AlertLimits();
            limits.Seconds = Settings.AlertSeconds.Value;
            limits.GroupMeters = Settings.AlertGroupMeters.Value;
            Feed.Raise(raised, limits, Time.time);
            Log.Info("alert raised: " + AlertText.NameOf(raised.Kind) + (raised.Victim.HasValue ? " with a victim" : string.Empty));
        }

        private static AlertEvent About(AlertKind kind, RoundPlayer player)
        {
            AlertEvent raised = new AlertEvent();
            raised.Kind = kind;
            if (player == null || player.PlayerStartData == null) return raised;

            raised.Player = Describe(player);
            raised.Faction = player.PlayerStartData.Faction;
            if (player.PlayerTransformData != null) raised.Position = player.PlayerTransformData.position;
            return raised;
        }

        private static AlertPlayer Describe(RoundPlayer player)
        {
            AlertPlayer described = new AlertPlayer();
            described.Id = player.NetworkPlayerID;
            described.Name = GameAccess.ResolveName(player);
            described.ClassIcon = GameAccess.ClassIcon(player);
            return described;
        }

        private static void HoldWhileWatching()
        {
            Alert card = Feed.Top;
            if (card == null || card.IsDone || !card.Involves(GameAccess.SpectatedPlayerId)) return;
            card.SecondsLeft = Settings.AlertSeconds.Value;
        }

        private static void PollKeys()
        {
            Alert card = Feed.Top;
            if (card == null || card.IsDone) return;

            if (Input.GetKeyDown(Settings.AlertDismissKeyCode)) Feed.Dismiss();
            else if (Input.GetKeyDown(Settings.AlertSpectateKeyCode)) Spectate(card);
            else if (Input.GetKeyDown(Settings.AlertActionKeyCode)) Act(card);
        }

        private static void Spectate(Alert card)
        {
            if (CanSpectate(card)) GameAccess.Spectate(NextToWatch(card));
        }

        private static int NextToWatch(Alert card)
        {
            int count = card.Players.Count;
            int current = card.Players.FindIndex(player => player.Id == GameAccess.SpectatedPlayerId);
            for (int step = 1; step <= count; step++)
            {
                int playerId = card.Players[(current + step) % count].Id;
                if (GameAccess.IsAlive(playerId)) return playerId;
            }

            return -1;
        }

        private static void Act(Alert card)
        {
            ReadyOrder(card);
            if (Order.IsEmpty || GameAccess.Client.clientBannedPlayersManager == null) return;

            if (Order.NeedsConfirm && !card.IsArmed(Time.time))
            {
                card.Arm(Time.time);
                return;
            }

            AlertActions.Run(Order, card.Kind);
            DropSettled(card);
            card.Finish(Order.Label + " sent");
        }

        private static void ReadyOrder(Alert card)
        {
            Order.Prepare(card, Settings.AlertActionFor(card.Kind), GameAccess.LifeOf);
            foreach (Alert other in Feed.OthersAbout(card))
            {
                if (AlertOrder.Revives(Settings.AlertActionFor(other.Kind))) Order.AddVictims(other, GameAccess.LifeOf);
            }
        }

        private static void DropSettled(Alert card)
        {
            if (Settings.AlertActionFor(card.Kind) != AlertAction.SlayAndRevive) return;

            foreach (Alert other in Feed.OthersAbout(card))
            {
                if (AlertOrder.Revives(Settings.AlertActionFor(other.Kind)) && card.InvolvesAllOf(other)) Feed.Cards.Remove(other);
            }
        }
    }
}
