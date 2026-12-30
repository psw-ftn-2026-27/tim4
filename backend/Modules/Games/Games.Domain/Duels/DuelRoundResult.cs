namespace Games.Domain.Duels;

// One field of a round strip. WinnerAnswerTime runs from the start of the round to the winner's answer, and is
// null when nobody won the round.
public sealed record DuelRoundResult(RoundWonBy WonBy, TimeSpan? WinnerAnswerTime);
