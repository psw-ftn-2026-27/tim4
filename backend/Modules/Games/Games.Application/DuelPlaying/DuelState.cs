namespace Games.Application.DuelPlaying;

// What the duel page shows. Expired is not stored: it is an open duel whose join period has passed.
public enum DuelState
{
    Open,
    InProgress,
    Cancelled,
    Expired
}
