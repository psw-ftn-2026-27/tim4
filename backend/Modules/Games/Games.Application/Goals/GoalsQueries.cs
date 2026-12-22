using Shared.Domain;

namespace Games.Application.Goals;

public sealed class GoalsQueries
{
    private readonly IPersonalGoalReadRepository _repository;

    public GoalsQueries(IPersonalGoalReadRepository repository)
    {
        _repository = repository;
    }

    public Task<List<PersonalGoalDto>> GetActiveAsync(Guid userId)
    {
        return _repository.GetActiveAsync(userId, DateTime.UtcNow);
    }

    public Task<PageResult<PersonalGoalDto>> GetHistoryAsync(Guid userId, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Clamp(page, 1, int.MaxValue / pageSize);
        return _repository.GetHistoryAsync(userId, DateTime.UtcNow, page, pageSize);
    }

    public Task<List<GoalStatisticsDto>> GetStatisticsAsync(Guid userId)
    {
        return _repository.GetStatisticsAsync(userId, DateTime.UtcNow);
    }
}
