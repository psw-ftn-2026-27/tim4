using Games.Domain.PersonalGoals;

namespace Games.Application.Goals;

public interface IPersonalGoalRepository
{
    Task<List<PersonalGoal>> GetActiveAsync(Guid userId);
    Task<List<PersonalGoal>> GetOverdueWithoutExpirationJobAsync(DateTime now);
    Task<PersonalGoal?> GetByIdAsync(Guid id);
    Task<PersonalGoal?> GetByIdAsync(Guid id, Guid userId);
    void Add(PersonalGoal goal);
    void Remove(PersonalGoal goal);
}
