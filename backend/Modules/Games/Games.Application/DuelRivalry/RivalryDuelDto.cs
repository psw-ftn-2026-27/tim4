using Games.Domain.Duels;

namespace Games.Application.DuelRivalry;

// Result and Rounds are from the side of the explorer who asks. QuizName is null when the quiz has since been
// deleted.
public sealed record RivalryDuelDto(
    Guid DuelId,
    DateTime PlayedAt,
    string? QuizName,
    DuelResult Result,
    List<RivalryRoundDto> Rounds);
