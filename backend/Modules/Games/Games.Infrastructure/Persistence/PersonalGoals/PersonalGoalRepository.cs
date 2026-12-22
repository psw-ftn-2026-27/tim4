using Games.Application.Goals;
using Games.Domain.PersonalGoals;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.PersonalGoals;

internal sealed class PersonalGoalRepository : IPersonalGoalRepository
{
    private readonly GamesDbContext _context;

    public PersonalGoalRepository(GamesDbContext context)
    {
        _context = context;
    }

    public Task<List<PersonalGoal>> GetActiveAsync(Guid userId)
    {
        return _context.PersonalGoals.Where(goal => goal.UserId == userId && goal.Status == GoalStatus.Active)
            .ToListAsync();
    }

    public Task<PersonalGoal?> GetByIdAsync(Guid id, Guid userId)
    {
        return _context.PersonalGoals.SingleOrDefaultAsync(goal => goal.Id == id && goal.UserId == userId);
    }

    public Task<PersonalGoal?> GetByIdAsync(Guid id)
    {
        return _context.PersonalGoals.SingleOrDefaultAsync(goal => goal.Id == id);
    }

    public Task<List<PersonalGoal>> GetOverdueWithoutExpirationJobAsync(DateTime now)
    {
        return _context.PersonalGoals
            .Where(goal => goal.Status == GoalStatus.Active && !goal.HasExpirationJob && goal.Deadline <= now)
            .ToListAsync();
    }

    public void Add(PersonalGoal goal)
    {
        _context.PersonalGoals.Add(goal);
    }

    public void Remove(PersonalGoal goal)
    {
        _context.PersonalGoals.Remove(goal);
    }
}
