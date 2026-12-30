using Games.Domain.LocationChallenges;
using Games.Domain.QuizAttempts;
using Games.Domain.SocialChallengeRuns;

namespace Games.Application.Districts;

public sealed class DistrictScoringService
{
    private readonly IDistrictRepository _districts;

    public DistrictScoringService(IDistrictRepository districts)
    {
        _districts = districts;
    }

    public Task RecordAsync(QuizAttempt attempt) =>
        RecordAsync([attempt.PlayerId], attempt.QuizId, attempt.CompletedAt);

    public Task RecordAsync(LocationChallengeAttempt attempt) =>
        RecordAsync([attempt.UserId], attempt.ChallengeId, attempt.CompletedAt);

    public Task RecordAsync(SocialChallengeRun run) =>
        RecordAsync(run.Participants.Select(participant => participant.UserId), run.ChallengeId, run.SolvedAt);

    private async Task RecordAsync(IEnumerable<Guid> playerIds, Guid challengeId, DateTime? completedAtUtc)
    {
        if (completedAtUtc is DateTime completedAt)
        {
            var district = await _districts.GetByChallengeIdAsync(challengeId);
            district?.RecordCompletions(playerIds, challengeId, completedAt);
        }
    }
}
