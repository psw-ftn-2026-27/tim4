namespace Games.Domain.Duels;

// What Duel.Outcome derives at one moment.
// RoundWinners has one entry per ended round, in order, and the entry is null when nobody won that round (P4).
// RoundStarts has the start of each of those ended rounds, in the same order.
// CurrentRound is the round that accepts answers at that moment, with its deadline; both are null in the
// pause between rounds and once the duel is finished.
// WinnerId is null while the duel is not finished, and for a finished duel that is a draw (P6).
public sealed record DuelOutcome(
    IReadOnlyList<Guid?> RoundWinners,
    IReadOnlyList<DateTime> RoundStarts,
    DuelRound? CurrentRound,
    DateTime? CurrentRoundDeadline,
    bool IsFinished,
    Guid? WinnerId)
{
    public int ScoreOf(Guid playerId)
    {
        return RoundWinners.Count(winner => winner == playerId);
    }
}
