namespace Games.Domain.Duels;

// A finished duel as one of its players sees it. A surrendered duel is a loss of the player who surrendered (P2).
public enum DuelResult
{
    Win,
    Loss,
    Draw
}
