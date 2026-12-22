using Games.Domain.Experience;
using Games.Domain.TreasureHuntAttempts;

namespace Games.Application.TreasureHuntPlaying;

// Before purchase StartPoint and Attempt are null, so neither the start point nor any challenge content leaves the server.
// IsRetired is true whenever the hunt is not published (retired or archived), so it cannot be started again.
public sealed record TreasureHuntPlayDto(
    Guid Id,
    string Name,
    string Description,
    int XpReward,
    int ChallengeCount,
    long? Price,
    bool IsPurchased,
    bool IsRetired,
    HuntStartPointDto? StartPoint,
    HuntAttemptDto? Attempt);

public sealed record HuntStartPointDto(double Latitude, double Longitude, int RangeInMeters);

// The explorer's latest attempt. Quiz is set only while the quiz is the current challenge. LocationChallenges
// holds the unlocked ones only. Deadline is the moment by which the next challenge must be solved, meaningful
// while Status is InProgress; an Abandoned attempt means the hunt can be started again.
public sealed record HuntAttemptDto(
    TreasureHuntAttemptStatus Status,
    DateTime Deadline,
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
