namespace Games.Domain.Duels;

// An expired duel has no status of its own: it stays Open, and Duel.IsExpired derives the expiry from the time (P6).
public enum DuelStatus
{
    Open,
    InProgress,
    Cancelled
}
