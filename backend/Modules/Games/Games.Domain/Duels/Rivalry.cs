namespace Games.Domain.Duels;

// The score of two players over their finished duels, from the side of the player who asks.
// RecentDuels are the latest RivalryCalculator.RecentDuelCount of them, newest first.
public sealed record Rivalry(RivalryScore Player, RivalryScore Opponent, IReadOnlyList<RivalryDuel> RecentDuels);
