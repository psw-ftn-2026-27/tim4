using Games.Application.Goals;
using Games.Domain.PersonalGoals;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.PersonalGoals;

internal sealed class PersonalGoalReadRepository : IPersonalGoalReadRepository
{
    private readonly GamesDbContext _context;

    public PersonalGoalReadRepository(GamesDbContext context)
    {
        _context = context;
    }

    public Task<List<PersonalGoalDto>> GetActiveAsync(Guid userId, DateTime now)
    {
        var active = _context.PersonalGoals.AsNoTracking()
            .Where(goal => goal.UserId == userId && goal.Status == GoalStatus.Active && goal.Deadline > now)
            .OrderBy(goal => goal.Deadline).ThenBy(goal => goal.Id);
        return Project(active, now).ToListAsync();
    }

    public async Task<PageResult<PersonalGoalDto>> GetHistoryAsync(Guid userId, DateTime now, int page, int pageSize)
    {
        var history = History(userId, now);
        var totalCount = await history.CountAsync();
        var requestedPage = history.OrderByDescending(goal => goal.FulfilledAt ?? goal.Deadline)
            .ThenBy(goal => goal.Id).Skip((page - 1) * pageSize).Take(pageSize);
        return new PageResult<PersonalGoalDto>(await Project(requestedPage, now).ToListAsync(), totalCount);
    }

    public async Task<List<GoalStatisticsDto>> GetStatisticsAsync(Guid userId, DateTime now)
    {
        var totals = await History(userId, now).GroupBy(goal => goal.Type)
            .Select(group => new
            {
                Type = group.Key,
                Count = group.Count(),
                Fulfilled = group.Count(goal => goal.Status == GoalStatus.Fulfilled),
                AverageDuration = group.Average(goal => (double?)(goal.FulfilledAt!.Value - goal.CreatedAt).TotalMinutes)
            })
            .ToListAsync();
        return totals.OrderBy(total => total.Type)
            .Select(total => new GoalStatisticsDto(total.Type, total.Fulfilled, total.Count - total.Fulfilled,
                100.0 * total.Fulfilled / total.Count, total.AverageDuration))
            .ToList();
    }

    private IQueryable<PersonalGoal> History(Guid userId, DateTime now)
    {
        return _context.PersonalGoals.AsNoTracking()
            .Where(goal => goal.UserId == userId && (goal.Status != GoalStatus.Active || goal.Deadline <= now));
    }

    private static IQueryable<PersonalGoalDto> Project(IQueryable<PersonalGoal> goals, DateTime now)
    {
        return goals.Select(goal => new PersonalGoalDto(goal.Id, goal.Type,
            goal.Status == GoalStatus.Active && goal.Deadline <= now ? GoalStatus.Expired : goal.Status,
            goal.Target, goal.Progress,
            goal.CreatedAt, goal.Deadline, goal.FulfilledAt));
    }
}
