using Exploration.Application.KeyPointNarrations;
using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.KeyPointNarrations;
using Shared.Domain.Exceptions;

namespace Exploration.Application.NarrationAnalytics;

public sealed class NarrationAnalyticsQueries
{
    private readonly ITourRepository _tourRepository;
    private readonly IKeyPointNarrationRepository _narrationRepository;
    private readonly ITourExecutionRepository _executionRepository;
    private readonly ListeningAnalytics _listeningAnalytics;

    public NarrationAnalyticsQueries(
        ITourRepository tourRepository,
        IKeyPointNarrationRepository narrationRepository,
        ITourExecutionRepository executionRepository,
        ListeningAnalytics listeningAnalytics)
    {
        _tourRepository = tourRepository;
        _narrationRepository = narrationRepository;
        _executionRepository = executionRepository;
        _listeningAnalytics = listeningAnalytics;
    }

    // The figures are computed by the domain, so the sessions are loaded as aggregates. Every session
    // of the tour is loaded at once; a tour with very many sessions would need the figures kept as
    // they are recorded instead.
    public async Task<TourListeningAnalyticsDto> GetByTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        var narrations = await _narrationRepository.GetByTourAsync(tourId);
        var executions = await _executionRepository.GetByTourAsync(tourId);

        var stats = _listeningAnalytics.Analyze(tour, narrations, executions);

        var keyPoints = stats.KeyPoints
            .Select(keyPoint =>
            {
                var take = narrations.Single(narration => narration.KeyPointId == keyPoint.KeyPointId).ActiveTake!;
                return new KeyPointListeningAnalyticsDto(
                    keyPoint.KeyPointId,
                    tour.GetKeyPoint(keyPoint.KeyPointId).Name,
                    take.Source,
                    take.Audio.Address,
                    take.PlayedDurationInSeconds,
                    take.Trim?.StartInSeconds,
                    take.Trim?.EndInSeconds,
                    keyPoint.ReachedCount,
                    keyPoint.PlayCount,
                    keyPoint.CompletionRate,
                    keyPoint.AverageListenedShare,
                    keyPoint.AverageStopSecond,
                    keyPoint.ReplayCount,
                    keyPoint.StopHeatmap.ToList());
            })
            .ToList();
        return new TourListeningAnalyticsDto(tour.Id, tour.Name, keyPoints, stats.AuthorVoiceCompletionRate,
            stats.GeneratedCompletionRate, stats.WeakestKeyPointId);
    }
}
