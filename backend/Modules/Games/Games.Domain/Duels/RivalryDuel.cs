namespace Games.Domain.Duels;

// One of the recent duels of a rivalry. PlayedAt is when the duel started; Result and RoundStrip are from the side
// of the player who asks.
public sealed record RivalryDuel(
    Guid DuelId,
    DateTime PlayedAt,
    Guid QuizId,
    DuelResult Result,
    IReadOnlyList<DuelRoundResult> RoundStrip);
