using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Games.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourExecutions;

public sealed class TourExecutionsService
{
    private readonly ITourExecutionRepository _executionRepository;
    private readonly ITourExecutionReadRepository _executionReadRepository;
    private readonly ITourRepository _tourRepository;
    private readonly IPaymentApi _paymentApi;
    private readonly IGamesApi _gamesApi;
    private readonly PathPlanning _pathPlanning;
    private readonly TourStarting _tourStarting;
    private readonly TourResuming _tourResuming;
    private readonly TourWalking _tourWalking;
    private readonly DetailFinding _detailFinding;
    private readonly StoryUnlocking _storyUnlocking;
    private readonly IUnitOfWork _unitOfWork;

    public TourExecutionsService(ITourExecutionRepository executionRepository,
        ITourExecutionReadRepository executionReadRepository, ITourRepository tourRepository,
        IPaymentApi paymentApi, IGamesApi gamesApi, PathPlanning pathPlanning, TourStarting tourStarting,
        TourResuming tourResuming, TourWalking tourWalking, DetailFinding detailFinding, StoryUnlocking storyUnlocking,
        IUnitOfWork unitOfWork)
    {
        _executionRepository = executionRepository;
        _executionReadRepository = executionReadRepository;
        _tourRepository = tourRepository;
        _paymentApi = paymentApi;
        _gamesApi = gamesApi;
        _pathPlanning = pathPlanning;
        _tourStarting = tourStarting;
        _tourResuming = tourResuming;
        _tourWalking = tourWalking;
        _detailFinding = detailFinding;
        _storyUnlocking = storyUnlocking;
        _unitOfWork = unitOfWork;
    }

    public async Task StartAsync(Guid touristId, StartTourDto dto)
    {
        var tour = await _tourRepository.GetByIdAsync(dto.TourId)
            ?? throw new NotFoundException($"Tour {dto.TourId} does not exist.");
        var isPurchased = await _paymentApi.HasPurchasedAsync(touristId, dto.TourId);
        var inProgress = await _executionRepository.GetInProgressByTouristAsync(touristId);
        var location = new Location(dto.Latitude, dto.Longitude);

        // The server can run in another time zone, so now is moved to the tourist's offset.
        var now = DateTimeOffset.UtcNow.ToOffset(dto.Moment.Offset);
        // One local day is never longer than the last 24 hours; the domain picks the reports of that day.
        var reports = await _executionReadRepository.GetPlaceReportsAsync([tour.Id], now.UtcDateTime.AddDays(-1));
        // A place no other tourist reported today stays in the plan, whatever the client sends.
        var omittedPlaceIds = (dto.OmittedPlaceIds ?? [])
            .Distinct()
            .Where(placeId => reports.Any(report => report.PlaceId == placeId && report.Warns(touristId, now)))
            .ToList();
        // A session in progress goes on by its own plan, so the tour is planned only for a new one.
        var plan = inProgress is null
            ? _pathPlanning.PlanFor(tour, new Departure(now.DateTime, dto.Transport, now.DateTime), omittedPlaceIds)
            : null;

        var execution = _tourStarting.Start(tour, touristId, isPurchased, inProgress,
            new SessionStart(location, plan, omittedPlaceIds), now);
        // A continued session is already stored; only a new one is added.
        if (execution != inProgress)
        {
            // The tourist has already answered these reports, so the session does not warn about them again.
            var keptPlaceIds = dto.KeptPlaceIds ?? [];
            var kept = _pathPlanning.FindWarnings(tour, execution, reports, now)
                .Where(warning => warning.Cause == PlanChangeCause.TouristReport && keptPlaceIds.Contains(warning.PlaceId))
                .ToList();
            execution.KeepPlan(kept, now);
            _executionRepository.Add(execution);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<PositionCheckResultDto> CheckPositionAsync(Guid touristId, CheckPositionDto dto)
    {
        var execution = await _executionRepository.GetInProgressByTouristAsync(touristId)
            ?? throw new NotFoundException("Nemate turu u toku.");
        var tour = await _tourRepository.GetByIdAsync(execution.TourId)
            ?? throw new NotFoundException($"Tour {execution.TourId} does not exist.");
        var position = new Location(dto.Latitude, dto.Longitude);
        var nextKeyPointId = execution.NextKeyPointId(tour.KeyPoints.Select(keyPoint => keyPoint.Id).ToList());
        var progress = await GetChallengeProgressAsync(tour.GetKeyPoint(nextKeyPointId).Challenge, touristId);

        var outcome = _tourWalking.CheckPosition(tour, execution, position, progress.IsCompleted, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
        return new PositionCheckResultDto(outcome);
    }

    public async Task AbandonAsync(Guid touristId)
    {
        var execution = await _executionRepository.GetInProgressByTouristAsync(touristId)
            ?? throw new NotFoundException("Nemate turu u toku.");

        execution.Abandon(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    // Another tourist's session does not exist for the caller, as in the session query.
    public async Task ResumeAsync(Guid touristId, Guid executionId)
    {
        var execution = await _executionRepository.GetByTouristAsync(touristId, executionId)
            ?? throw new NotFoundException($"Tour execution {executionId} does not exist.");
        var touristsExecutions = await _executionRepository.GetAllByTouristAsync(touristId);
        var isPurchased = await _paymentApi.HasPurchasedAsync(touristId, execution.TourId);

        _tourResuming.Resume(execution, touristsExecutions, isPurchased, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    // Another tourist's session does not exist for the caller, as in the session query.
    public async Task FindDetailAsync(Guid touristId, Guid executionId, FindDetailDto dto)
    {
        var execution = await _executionRepository.GetByTouristAsync(touristId, executionId)
            ?? throw new NotFoundException($"Tour execution {executionId} does not exist.");
        var tour = await _tourRepository.GetByIdAsync(execution.TourId)
            ?? throw new NotFoundException($"Tour {execution.TourId} does not exist.");

        _detailFinding.Find(tour, execution, dto.KeyPointId, dto.DetailId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    // Another tourist's session does not exist for the caller, as in the session query.
    public async Task UnlockStoryAsync(Guid touristId, Guid executionId, UnlockStoryDto dto)
    {
        var execution = await _executionRepository.GetByTouristAsync(touristId, executionId)
            ?? throw new NotFoundException($"Tour execution {executionId} does not exist.");
        var tour = await _tourRepository.GetByIdAsync(execution.TourId)
            ?? throw new NotFoundException($"Tour {execution.TourId} does not exist.");
        var progress = await GetChallengeProgressAsync(tour.GetKeyPoint(dto.KeyPointId).Challenge, touristId);

        _storyUnlocking.Unlock(tour, execution, dto.KeyPointId, progress.IsActive, progress.IsCompleted, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    // Games knows nothing about a key point without a challenge, so it is not asked; the domain decides
    // what such a key point means.
    private async Task<ChallengeProgress> GetChallengeProgressAsync(KeyPointChallenge? challenge, Guid touristId)
    {
        if (challenge is null)
        {
            return new ChallengeProgress(false, false);
        }
        return await _gamesApi.GetChallengeProgressAsync(GamesChallenges.ToChallengeReference(challenge), touristId);
    }
}
