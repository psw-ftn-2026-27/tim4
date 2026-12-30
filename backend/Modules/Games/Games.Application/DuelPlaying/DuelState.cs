namespace Games.Application.DuelPlaying;

// What the duel page shows. Neither Expired nor Finished is stored: Expired is an open duel whose join period
// has passed, and Finished a duel in progress whose last round has ended or in which a player surrendered.
public enum DuelState
{
    Open,
    InProgress,
    Cancelled,
    Expired,
    Finished
}
