namespace Games.Domain.Duels;

// One player's side of a rivalry. CorrectAnswerPercentage is taken over all played rounds of the duels together,
// not as an average of the duels' percentages, and AverageAnswerTime over the answered rounds only (P3); both are
// null when there is nothing to count. LongestStreak is the longest one within a single duel, because a streak
// ends with its duel (P4).
public sealed record RivalryScore(
    int Wins,
    int Losses,
    int Draws,
    double? CorrectAnswerPercentage,
    TimeSpan? AverageAnswerTime,
    int LongestStreak);
