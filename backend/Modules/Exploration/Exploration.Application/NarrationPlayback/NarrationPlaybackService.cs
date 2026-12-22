using Exploration.Application.KeyPointNarrations;
using Exploration.Application.TourExecutions;
using Exploration.Domain.TourExecutions;
using Shared.Domain.Exceptions;

namespace Exploration.Application.NarrationPlayback;

public sealed class NarrationPlaybackService
{
    private readonly ITourExecutionRepository _executionRepository;
    private readonly IKeyPointNarrationRepository _narrationRepository;
    private readonly NarrationListening _narrationListening;
    private readonly IUnitOfWork _unitOfWork;

    public NarrationPlaybackService(
        ITourExecutionRepository executionRepository,
        IKeyPointNarrationRepository narrationRepository,
        NarrationListening narrationListening,
        IUnitOfWork unitOfWork)
    {
        _executionRepository = executionRepository;
        _narrationRepository = narrationRepository;
        _narrationListening = narrationListening;
        _unitOfWork = unitOfWork;
    }

    // Takes the session by its ID rather than the one in progress, because the story of the last
    // key point is heard after that key point has completed the session.
    public async Task RecordListeningAsync(Guid touristId, Guid executionId, RecordListeningDto dto)
    {
        var execution = await _executionRepository.GetByTouristAsync(touristId, executionId)
            ?? throw new NotFoundException($"Tour execution {executionId} does not exist.");
        var narration = await _narrationRepository.GetByKeyPointAsync(dto.KeyPointId);

        _narrationListening.Record(execution, narration, dto.KeyPointId, dto.ListenedSeconds, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }
}
