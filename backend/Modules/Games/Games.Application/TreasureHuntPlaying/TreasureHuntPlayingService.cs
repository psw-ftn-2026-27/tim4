using Games.Application.Districts;
using Games.Application.Experience;
using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHunts;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Jobs.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntPlaying;

public sealed class TreasureHuntPlayingService
{
    private readonly ITreasureHuntRepository _hunts;
    private readonly ITreasureHuntAttemptRepository _attempts;
    private readonly HuntStarting _starting;
    private readonly XpRecordingService _xpRecording;
    private readonly IPaymentApi _paymentApi;
    private readonly IJobScheduler _jobScheduler;
    private readonly IUnitOfWork _unitOfWork;
    private readonly DistrictDefenseService _districtDefense;

    public TreasureHuntPlayingService(ITreasureHuntRepository hunts, ITreasureHuntAttemptRepository attempts,
        HuntStarting starting, XpRecordingService xpRecording, IPaymentApi paymentApi, IJobScheduler jobScheduler,
        IUnitOfWork unitOfWork, DistrictDefenseService districtDefense)
    {
        _hunts = hunts;
        _attempts = attempts;
        _starting = starting;
        _xpRecording = xpRecording;
        _paymentApi = paymentApi;
        _jobScheduler = jobScheduler;
        _unitOfWork = unitOfWork;
        _districtDefense = districtDefense;
    }

    // The cart and its rules belong to Payment, so this command only passes the request on
    // through Payment's contract; Games loads and saves nothing of its own.
    public async Task AddToCartAsync(Guid huntId, Guid userId)
    {
        await _paymentApi.AddToCartAsync(userId, huntId);
    }

    public async Task StartAsync(Guid huntId, Guid userId, HuntPositionDto position)
    {
        var hunt = await GetHuntAsync(huntId);
        var previousAttempts = await _attempts.GetByHuntAndUserAsync(huntId, userId);
        var prices = await _paymentApi.GetPricesByEntityIdsAsync([huntId]);
        var isPurchased = await _paymentApi.HasPurchasedAsync(userId, huntId);

        var attempt = _starting.Start(hunt, previousAttempts, new HuntAccess(prices[huntId], isPurchased), userId,
            new Location(position.Latitude, position.Longitude), DateTime.UtcNow);
        _attempts.Add(attempt);
        await _districtDefense.RecordActivationAsync(userId, attempt.StartedAt);
        await _unitOfWork.SaveChangesAsync();

        await ScheduleDeadlineJobAsync(attempt);
    }

    public async Task AnswerQuestionAsync(Guid huntId, Guid userId, Guid questionId, HuntQuestionAnswerDto answer)
    {
        var attempt = await GetAttemptInProgressAsync(huntId, userId);
        var hunt = await GetHuntAsync(huntId);
        var deadlineBefore = attempt.Deadline;

        attempt.AnswerQuestion(hunt, questionId, answer.SelectedOptions ?? [], DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();

        if (attempt.Deadline != deadlineBefore)
        {
            await ScheduleDeadlineJobAsync(attempt);
        }
    }

    // The XP of a completed hunt is recorded in the same transaction as the completion.
    public async Task CheckLocationAsync(Guid huntId, Guid userId, Guid pointId, HuntPositionDto position)
    {
        var attempt = await GetAttemptInProgressAsync(huntId, userId);
        var hunt = await GetHuntAsync(huntId);
        var deadlineBefore = attempt.Deadline;

        var award = attempt.CheckLocation(hunt, pointId,
            new ChallengeLocation(position.Latitude, position.Longitude), DateTime.UtcNow);
        var fulfilledGoals = await _xpRecording.RecordAsync(award is null ? [] : [award]);
        await _unitOfWork.SaveChangesAsync();

        await _xpRecording.CancelExpirationsAsync(fulfilledGoals);
        if (attempt.Deadline != deadlineBefore)
        {
            await ScheduleDeadlineJobAsync(attempt);
        }
    }

    // The job of the abandoned attempt is not cancelled; when it arrives it finds the attempt no longer
    // in progress and does nothing.
    public async Task AbandonAsync(Guid huntId, Guid userId)
    {
        var attempt = await GetAttemptInProgressAsync(huntId, userId);

        attempt.Abandon();
        await _unitOfWork.SaveChangesAsync();
    }

    // Temporary: every new deadline gets a new job, keyed by the attempt and its current challenge so the keys
    // never collide, and jobs are never moved or cancelled. A stale job does nothing, because AbandonIfOverdue
    // checks the state and the deadline itself. Once Games.Tests gets access to JobsDbContext (so seeded attempts
    // can have their jobs), one job per attempt comes back, moved with RescheduleAsync and stopped with CancelAsync.
    private async Task ScheduleDeadlineJobAsync(TreasureHuntAttempt attempt)
    {
        await _jobScheduler.ScheduleAsync(TreasureHuntDeadlineHandler.DeadlineKind,
            $"{attempt.Id}:{attempt.CurrentOrder}", string.Empty, attempt.Deadline);
    }

    private async Task<TreasureHunt> GetHuntAsync(Guid huntId)
    {
        return await _hunts.GetByIdAsync(huntId)
            ?? throw new NotFoundException("Potraga ne postoji.");
    }

    private async Task<TreasureHuntAttempt> GetAttemptInProgressAsync(Guid huntId, Guid userId)
    {
        return await _attempts.GetInProgressAsync(huntId, userId)
            ?? throw new NotFoundException("Potraga nije započeta.");
    }
}
