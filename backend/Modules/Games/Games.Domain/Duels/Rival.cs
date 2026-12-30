namespace Games.Domain.Duels;

// A player's finished duels against one opponent, counted by RivalryCalculator.RivalsOf.
public sealed record Rival(Guid OpponentId, int Wins, int Losses, int Draws);
