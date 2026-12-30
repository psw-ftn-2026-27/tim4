namespace Games.Application.DuelRivalry;

// CorrectAnswerPercentage is between 0 and 100 and AverageAnswerSeconds is in seconds; both are null when there is
// nothing to count (no played round, no answered round).
public sealed record RivalryScoreDto(
    int Wins,
    int Losses,
    int Draws,
    double? CorrectAnswerPercentage,
    double? AverageAnswerSeconds,
    int LongestStreak);
