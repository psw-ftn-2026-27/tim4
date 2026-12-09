using Games.Domain.PersonalGoals;
using Shared.Domain.Exceptions;

namespace Games.Application.Goals;

public sealed class GoalsService
{
    private readonly IPersonalGoalRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public GoalsService(IPersonalGoalRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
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

        _repository.Add(goal);
        await _unitOfWork.SaveChangesAsync();
        return goal.Id;
    }

    public async Task UpdateAsync(Guid userId, Guid id, UpdateGoalDto dto)
    {
        var goal = await GetGoalAsync(id, userId);
        goal.Update(dto.Target, dto.Deadline.UtcDateTime, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid userId, Guid id)
    {
        var goal = await GetGoalAsync(id, userId);
        goal.EnsureActive(DateTime.UtcNow);
        _repository.Remove(goal);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<PersonalGoal> GetGoalAsync(Guid id, Guid userId)
    {
        return await _repository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Cilj nije pronađen.");
    }
}
