namespace Games.Domain.Duels;

// One player's performance in one finished duel, derived by Duel.PlayerSummary.
// PlayedRounds are the rounds that ended before the duel did, so in a surrendered duel only those that ended
// before the surrender (P2). AnswerTimes has one entry per played round the player answered (P3).
// LongestStreak is the most rounds the player won in a row in this duel (P4). RoundStrip has one entry per
// played round, in order.
public sealed record DuelPlayerSummary(
    DuelResult Result,
    int PlayedRounds,
    int CorrectAnswers,
    IReadOnlyList<TimeSpan> AnswerTimes,
    int LongestStreak,
    IReadOnlyList<DuelRoundResult> RoundStrip);
