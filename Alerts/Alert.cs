using System.Collections.Generic;
using HoldfastGame;
using UnityEngine;

namespace AdminHelper
{
    internal struct AlertPlayer
    {
        public int Id;
        public string Name;
        public string ClassIcon;
    }

    internal struct AlertEvent
    {
        public AlertKind Kind;
        public FactionCountry Faction;
        public Vector3 Position;
        public AlertPlayer Player;
        public AlertPlayer? Victim;
        public bool VictimInMelee;
        public float MateDistance;
        public int Danger;
    }

    internal sealed class Alert
    {
        private const float SameShotSeconds = 1f;
        private const float ConfirmSeconds = 3f;
        private const float NoteSeconds = 1.5f;

        public readonly AlertKind Kind;
        public readonly FactionCountry Faction;
        public readonly List<AlertPlayer> Players = new List<AlertPlayer>();
        public readonly List<AlertPlayer> Victims = new List<AlertPlayer>();

        public int Count;
        public Vector3 Position;
        public bool VictimInMelee;
        public float MateDistance;
        public int Danger;
        public float SecondsLeft;
        public float WaitedSeconds;
        public string Note;
        public float? ShownAt;

        private int _lastPlayerId = -1;
        private float _lastTime;
        private float _armedUntil;

        public Alert(AlertKind kind, FactionCountry faction)
        {
            Kind = kind;
            Faction = faction;
        }

        public bool IsDone
        {
            get { return Note != null; }
        }

        public bool Involves(int playerId)
        {
            return Holds(Players, playerId);
        }

        public bool InvolvesAnyOf(Alert other)
        {
            return Players.Exists(player => other.Involves(player.Id));
        }

        public bool InvolvesAllOf(Alert other)
        {
            return other.Players.TrueForAll(player => Involves(player.Id));
        }

        public void Add(AlertEvent raised, float now)
        {
            if (!IsSameShot(raised, now)) Count++;
            if (!Involves(raised.Player.Id)) Players.Add(raised.Player);
            if (raised.Victim.HasValue && !Holds(Victims, raised.Victim.Value.Id)) Victims.Add(raised.Victim.Value);

            Position = raised.Position;
            VictimInMelee = raised.VictimInMelee;
            MateDistance = raised.MateDistance;
            Danger = raised.Danger;
            _lastPlayerId = raised.Player.Id;
            _lastTime = now;
            _armedUntil = 0f;
        }

        public void Arm(float now)
        {
            _armedUntil = now + ConfirmSeconds;
        }

        public bool IsArmed(float now)
        {
            return now < _armedUntil;
        }

        public void Finish(string note)
        {
            Note = note;
            SecondsLeft = NoteSeconds;
        }

        private bool IsSameShot(AlertEvent raised, float now)
        {
            return Kind == AlertKind.Fic && raised.Player.Id == _lastPlayerId && now - _lastTime < SameShotSeconds;
        }

        private static bool Holds(List<AlertPlayer> players, int playerId)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Id == playerId) return true;
            }

            return false;
        }
    }
}
