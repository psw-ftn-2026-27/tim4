using Games.Domain.PersonalGoals;

namespace Games.Application.Goals;

public interface IPersonalGoalRepository
{
    Task<List<PersonalGoal>> GetActiveAsync(Guid userId);
    Task<PersonalGoal?> GetByIdAsync(Guid id, Guid userId);
    void Add(PersonalGoal goal);
    void Remove(PersonalGoal goal);
}
