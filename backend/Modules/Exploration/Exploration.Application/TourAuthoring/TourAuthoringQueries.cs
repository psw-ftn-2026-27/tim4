using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourAuthoring;

public sealed class TourAuthoringQueries
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly ITourRepository _tourRepository;
    private readonly ITourExecutionRepository _executionRepository;
    private readonly ChallengeAnalytics _challengeAnalytics;

    public TourAuthoringQueries(ITourReadRepository tourReadRepository, ITourRepository tourRepository,
        ITourExecutionRepository executionRepository, ChallengeAnalytics challengeAnalytics)
    {
        _tourReadRepository = tourReadRepository;
        _tourRepository = tourRepository;
        _executionRepository = executionRepository;
        _challengeAnalytics = challengeAnalytics;
    }

    public Task<List<TourDto>> GetByAuthorAsync(Guid authorId)
    {
        return _tourReadRepository.GetByAuthorAsync(authorId);
    }

    // The funnel is derived from the tour and all its sessions by a domain service, so both are loaded
    // as aggregates; nothing is saved. Another author's tour does not exist for this author.
    public async Task<ChallengeFunnelDto> GetChallengeAnalyticsAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        var executions = await _executionRepository.GetAllByTourAsync(tourId);

        var funnel = _challengeAnalytics.Analyze(tour, executions);
        return new ChallengeFunnelDto(
            tour.Id,
            tour.Name,
            funnel.Steps
                .Select(step => new ChallengeFunnelStepDto(step.KeyPointId, step.KeyPointName, step.ReachedCount,
                    step.UnlockedCount, step.UnlockRate, step.AverageMinutesToUnlock, step.AbandonedWhileLockedCount,
                    step.IsHardest))
                .ToList());
    }
}
