using Games.Domain.Experience;

namespace Games.Application.TreasureHuntPlaying;

// Before purchase StartPoint and Attempt are null, so neither the start point nor any challenge content leaves the server.
public sealed record TreasureHuntPlayDto(
    Guid Id,
    string Name,
    string Description,
    int XpReward,
    int ChallengeCount,
    long? Price,
    bool IsPurchased,
    HuntStartPointDto? StartPoint,
    HuntAttemptDto? Attempt);

public sealed record HuntStartPointDto(double Latitude, double Longitude, int RangeInMeters);

// Quiz is set only while the quiz is the current challenge. LocationChallenges holds the unlocked ones only.
public sealed record HuntAttemptDto(
    DateTime StartedAt,
    int CurrentOrder,
    HuntQuizPlayDto? Quiz,
    List<HuntLocationChallengePlayDto> LocationChallenges,
    HuntCompletionDto? Completion);

// AnsweredCount and CorrectAnswerCount describe the current round. When IsRoundFailed is true, the round is
// finished and not solved: the page shows CorrectAnswerCount and "Pokušaj ponovo", and the next answer is
// to the first question.
public sealed record HuntQuizPlayDto(
    List<HuntQuizQuestionDto> Questions, int AnsweredCount, int CorrectAnswerCount, bool IsRoundFailed);

public sealed record HuntQuizQuestionDto(Guid Id, string Text, List<string> Options);

public sealed record HuntLocationChallengePlayDto(int OrderNumber, bool IsSolved, List<HuntPointPlayDto> Points);

public sealed record HuntPointPlayDto(Guid PointId, string ImageAddress, bool IsFound);

// NewTitle is the title reached by this completion, or null when it reached none.
public sealed record HuntCompletionDto(DateTime CompletedAt, TimeSpan Duration, int EarnedXp, PlayerTitle? NewTitle);
