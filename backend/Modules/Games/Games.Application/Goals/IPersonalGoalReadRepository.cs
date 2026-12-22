using Shared.Domain;

namespace Games.Application.Goals;

public interface IPersonalGoalReadRepository
{
    Task<List<PersonalGoalDto>> GetActiveAsync(Guid userId, DateTime now);
    Task<PageResult<PersonalGoalDto>> GetHistoryAsync(Guid userId, DateTime now, int page, int pageSize);
    Task<List<GoalStatisticsDto>> GetStatisticsAsync(Guid userId, DateTime now);
}
