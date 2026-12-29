using Games.Application.Districts;
using Games.Application.Experience;
using Games.Application.SocialChallengeRuns;
using Games.Application.SocialChallenges;
using Games.Domain.LocationChallenges;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;

namespace Games.Application.SocialChallengePlaying;

public sealed class SocialChallengePlayingService
{
    private readonly ISocialChallengeRepository _challenges;
    private readonly ISocialChallengeRunRepository _runs;
    private readonly XpRecordingService _xpRecording;
    private readonly SocialChallengeJoining _joining;
    private readonly IUnitOfWork _unitOfWork;
    private readonly DistrictDefenseService _districtDefense;
    private readonly DistrictScoringService _districtScoring;

    public SocialChallengePlayingService(ISocialChallengeRepository challenges, ISocialChallengeRunRepository runs,
        XpRecordingService xpRecording, SocialChallengeJoining joining, IUnitOfWork unitOfWork,
        DistrictDefenseService districtDefense, DistrictScoringService districtScoring)
    {
        _challenges = challenges;
        _runs = runs;
        _xpRecording = xpRecording;
        _joining = joining;
        _unitOfWork = unitOfWork;
        _districtDefense = districtDefense;
        _districtScoring = districtScoring;
    }

    public async Task ActivateAsync(Guid challengeId, Guid userId, SocialChallengePositionDto position)
    {
        var challenge = await GetChallengeAsync(challengeId);
        var activeRun = await _runs.GetActiveByChallengeAsync(challengeId);
        var solvedRuns = await _runs.GetSolvedByChallengeAndParticipantAsync(challengeId, userId);

        var now = DateTime.UtcNow;
        var alreadyJoined = activeRun?.IsActiveParticipant(userId, now) == true;
        var run = _joining.Join(challenge, activeRun, solvedRuns, userId,
            new ChallengeLocation(position.Latitude, position.Longitude), now);
        if (!alreadyJoined)
        {
            await _districtDefense.RecordActivationAsync(userId, now);
        }
        if (activeRun is null)
        {
            _runs.Add(run);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ReportLocationAsync(Guid challengeId, Guid userId, SocialChallengePositionDto position)
    {
        var challenge = await GetChallengeAsync(challengeId);
        var run = await _runs.GetActiveByChallengeAsync(challengeId)
            ?? throw new NotFoundException("Aktivna izvedba izazova ne postoji.");

        var awards = run.ReportLocation(challenge, userId,
            new ChallengeLocation(position.Latitude, position.Longitude), DateTime.UtcNow);
        if (awards.Count > 0)
        {
            await _districtScoring.RecordAsync(run);
        }
        var fulfilledGoals = await _xpRecording.RecordAsync(awards);
        await _unitOfWork.SaveChangesAsync();
        await _xpRecording.CancelExpirationsAsync(fulfilledGoals);
    }

    private async Task<SocialChallenge> GetChallengeAsync(Guid challengeId)
    {
        return await _challenges.GetByIdAsync(challengeId)
            ?? throw new NotFoundException("Društveni izazov ne postoji.");
    }
}
