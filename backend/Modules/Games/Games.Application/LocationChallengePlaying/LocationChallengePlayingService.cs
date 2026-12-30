using Games.Application.Districts;
using Games.Application.Experience;
using Games.Application.LocationChallenges;
using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;

namespace Games.Application.LocationChallengePlaying;

public sealed class LocationChallengePlayingService
{
    private readonly ILocationChallengeRepository _challenges;
    private readonly ILocationChallengeAttemptRepository _attempts;
    private readonly XpRecordingService _xpRecording;
    private readonly IUnitOfWork _unitOfWork;
    private readonly DistrictDefenseService _districtDefense;
    private readonly LocationChallengeActivation _activation;
    private readonly DistrictScoringService _districtScoring;

    public LocationChallengePlayingService(
        ILocationChallengeRepository challenges, ILocationChallengeAttemptRepository attempts,
        XpRecordingService xpRecording, IUnitOfWork unitOfWork, LocationChallengeActivation activation,
        DistrictScoringService districtScoring, DistrictDefenseService districtDefense)
    {
        _challenges = challenges;
        _attempts = attempts;
        _xpRecording = xpRecording;
        _unitOfWork = unitOfWork;
        _districtDefense = districtDefense;
        _activation = activation;
        _districtScoring = districtScoring;
    }

    public async Task ActivateAsync(Guid challengeId, Guid userId, CheckLocationDto position)
    {
        var attempt = await _attempts.GetByChallengeAndUserAsync(challengeId, userId);
        if (attempt is not null)
        {
            return;
        }

        var challenge = await GetChallengeAsync(challengeId);
        var distance = _activation.DistanceInMeters;
        _attempts.Add(challenge.Activate(userId, new ChallengeLocation(position.Latitude, position.Longitude), distance));
        await _districtDefense.RecordActivationAsync(userId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CheckLocationAsync(Guid challengeId, Guid userId, Guid pointId, CheckLocationDto position)
    {
        var attempt = await _attempts.GetByChallengeAndUserAsync(challengeId, userId)
            ?? throw new NotFoundException("Aktivni pokušaj nije pronađen.");
        var challenge = await GetChallengeAsync(challengeId);
        var award = attempt.CheckLocation(challenge, pointId,
            new ChallengeLocation(position.Latitude, position.Longitude), DateTime.UtcNow);
        if (award is not null)
        {
            await _districtScoring.RecordAsync(attempt);
        }
        var fulfilledGoals = await _xpRecording.RecordAsync(award is null ? [] : [award]);
        await _unitOfWork.SaveChangesAsync();
        await _xpRecording.CancelExpirationsAsync(fulfilledGoals);
    }

    private async Task<LocationChallenge> GetChallengeAsync(Guid challengeId)
    {
        return await _challenges.GetByIdAsync(challengeId)
            ?? throw new NotFoundException("Lokacijski izazov ne postoji.");
    }
}
