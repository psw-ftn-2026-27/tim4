using Games.Domain.Duels;

namespace Games.Application.DuelRivalry;

// One field of a round strip: who won the round and, in seconds from the start of the round, how fast the winner
// answered; WinnerAnswerSeconds is null when nobody won it.
public sealed record RivalryRoundDto(RoundWonBy WonBy, double? WinnerAnswerSeconds);
