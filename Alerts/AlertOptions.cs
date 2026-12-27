namespace AdminHelper
{
    public enum AlertKind
    {
        Teamkill,
        Fic,
        OutOfSpacing,
        Rambo,
        RamboDanger
    }

    public enum AlertAction
    {
        None,
        ReviveVictim,
        SlayPlayer,
        SlayAndRevive,
        SlapPlayer,
        RegimentTeleport
    }

    public enum AlertSound
    {
        SquadNotification,
        DrumRoll
    }

    public enum AlertPlace
    {
        Right,
        Left
    }
}
