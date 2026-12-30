using Exploration.Application.KeyPointNarrations;
using Exploration.Application.TourExecutions;
using Exploration.Domain.TourExecutions;
using Shared.Domain.Exceptions;

namespace Exploration.Application.NarrationPlayback;

public sealed class NarrationPlaybackQueries
{
    private readonly ITourExecutionRepository _executionRepository;
    private readonly ITourExecutionReadRepository _executionReadRepository;
    private readonly IKeyPointNarrationRepository _narrationRepository;
    private readonly NarrationListening _narrationListening;

    public NarrationPlaybackQueries(
        ITourExecutionRepository executionRepository,
        ITourExecutionReadRepository executionReadRepository,
        IKeyPointNarrationRepository narrationRepository,
        NarrationListening narrationListening)
    {
        _executionRepository = executionRepository;
        _executionReadRepository = executionReadRepository;
        _narrationRepository = narrationRepository;
        _narrationListening = narrationListening;
    }

    // The status of each story is decided by the domain from the session and the story, so both are
    // loaded as aggregates; a tour has few key points.
    public async Task<List<ExecutionNarrationDto>> GetByExecutionAsync(Guid touristId, Guid executionId)
    {
        var execution = await _executionRepository.GetByTouristAsync(touristId, executionId)
            ?? throw new NotFoundException($"Tour execution {executionId} does not exist.");
        var tour = await _executionReadRepository.GetExecutedTourAsync(execution.TourId)
            ?? throw new NotFoundException($"Tour {execution.TourId} does not exist.");
        var narrations = await _narrationRepository.GetByTourAsync(execution.TourId);

        return tour.KeyPoints
            .Select(keyPoint =>
            {
                var narration = narrations.SingleOrDefault(story => story.KeyPointId == keyPoint.Id);
                var status = _narrationListening.StatusOf(execution, narration, keyPoint.Id);
                var take = narration?.ActiveTake;
                var story = take is not null && status != NarrationStatus.NoStory && execution.CanListenTo(keyPoint.Id)
                    ? new PlayableNarrationDto(take.Audio.Address, take.PlayedDurationInSeconds,
                        take.Trim?.StartInSeconds, take.Trim?.EndInSeconds, take.Transcript.Text)
                    : null;
                return new ExecutionNarrationDto(keyPoint.Id, keyPoint.Name, status, story);
            })
            .ToList();
    }
}
