using Games.Domain.PersonalGoals;
using Jobs.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.Goals;

public sealed class GoalsService
{
    private readonly IPersonalGoalRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJobScheduler _jobScheduler;

    public GoalsService(IPersonalGoalRepository repository, IUnitOfWork unitOfWork, IJobScheduler jobScheduler)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _jobScheduler = jobScheduler;
    }

    public async Task<Guid> CreateAsync(Guid userId, CreateGoalDto dto)
    {
        var activeGoals = await _repository.GetActiveAsync(userId);
        var now = DateTime.UtcNow;
        var goal = PersonalGoal.Create(userId, dto.Type, dto.Target, dto.Deadline.UtcDateTime, now, activeGoals);
        foreach (var activeGoal in activeGoals)
        {
            activeGoal.Expire(now);
        }

        goal.UseScheduledExpiration();
        _repository.Add(goal);
        await _unitOfWork.SaveChangesAsync();

        await ScheduleExpirationAsync(goal);
        return goal.Id;
    }

    public async Task UpdateAsync(Guid userId, Guid id, UpdateGoalDto dto)
    {
        var goal = await GetGoalAsync(id, userId);
        var hadExpirationJob = goal.HasExpirationJob;
        var previousDeadline = goal.Deadline;
        goal.Update(dto.Target, dto.Deadline.UtcDateTime, DateTime.UtcNow);
        if (goal.Status == GoalStatus.Active && !hadExpirationJob)
        {
            goal.UseScheduledExpiration();
        }
        await _unitOfWork.SaveChangesAsync();

        if (goal.Status == GoalStatus.Fulfilled)
        {
            await CancelExpirationAsync(goal);
        }
        else if (!hadExpirationJob)
        {
            await ScheduleExpirationAsync(goal);
        }
        else if (goal.Deadline != previousDeadline)
        {
            await _jobScheduler.RescheduleAsync(GoalExpirationHandler.ExpirationKind, goal.Id.ToString(), goal.Deadline);
        }
    }

    public async Task DeleteAsync(Guid userId, Guid id)
    {
        var goal = await GetGoalAsync(id, userId);
        goal.EnsureActive(DateTime.UtcNow);
        _repository.Remove(goal);
        await _unitOfWork.SaveChangesAsync();

        await CancelExpirationAsync(goal);
    }

    private Task ScheduleExpirationAsync(PersonalGoal goal)
    {
        return _jobScheduler.ScheduleAsync(GoalExpirationHandler.ExpirationKind, goal.Id.ToString(),
            string.Empty, goal.Deadline);
    }

    private Task CancelExpirationAsync(PersonalGoal goal)
    {
        return goal.HasExpirationJob
            ? _jobScheduler.CancelAsync(GoalExpirationHandler.ExpirationKind, goal.Id.ToString())
            : Task.CompletedTask;
    }

    private async Task<PersonalGoal> GetGoalAsync(Guid id, Guid userId)
    {
        return await _repository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Cilj nije pronađen.");
    }
}
