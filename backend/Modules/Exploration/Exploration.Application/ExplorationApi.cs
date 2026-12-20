using Exploration.Application.TourExecutions;
using Exploration.Contracts;

namespace Exploration.Application;

public sealed class ExplorationApi : IExplorationApi
{
    private readonly ITourExecutionReadRepository _tourExecutions;

    public ExplorationApi(ITourExecutionReadRepository tourExecutions)
    {
        _tourExecutions = tourExecutions;
    }

    public Task<bool> HasEverStartedTourAsync(Guid touristId, Guid tourId)
    {
        return _tourExecutions.HasStartedTourAsync(touristId, tourId);
    }
}
