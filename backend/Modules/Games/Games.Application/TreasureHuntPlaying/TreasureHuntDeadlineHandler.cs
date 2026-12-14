using Games.Application.TreasureHuntAttempts;
using Jobs.Contracts;

namespace Games.Application.TreasureHuntPlaying;

// Abandons an attempt whose deadline for the next challenge has passed (P1). The key is
// "{attemptId}:{currentOrder}" (see TreasureHuntPlayingService.ScheduleDeadlineJobAsync).
// AbandonIfOverdue checks the state and the deadline itself, so a job that arrives again, late,
// or for a deadline that has since moved does nothing.
public sealed class TreasureHuntDeadlineHandler : IJobHandler
{
    public const string DeadlineKind = "games.istek-potrage";

    private readonly ITreasureHuntAttemptRepository _attempts;
    private readonly IUnitOfWork _unitOfWork;

    public TreasureHuntDeadlineHandler(ITreasureHuntAttemptRepository attempts, IUnitOfWork unitOfWork)
    {
        _attempts = attempts;
        _unitOfWork = unitOfWork;
    }

    public string Kind => DeadlineKind;

    public async Task RunAsync(string key, string payload)
    {
        var attemptId = Guid.Parse(key.Split(':')[0]);
        var attempt = await _attempts.GetByIdAsync(attemptId);
        if (attempt is null)
        {
            return;
        }

        attempt.AbandonIfOverdue(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }
}
