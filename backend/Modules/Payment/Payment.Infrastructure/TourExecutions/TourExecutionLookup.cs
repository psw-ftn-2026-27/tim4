using System.Data.Common;
using Exploration.Contracts;
using Microsoft.Extensions.Logging;
using Payment.Application.Refund;

namespace Payment.Infrastructure.TourExecutions;

internal sealed class TourExecutionLookup : ITourExecutionLookup
{
    private readonly IExplorationApi _exploration;
    private readonly ILogger<TourExecutionLookup> _logger;

    public TourExecutionLookup(IExplorationApi exploration, ILogger<TourExecutionLookup> logger)
    {
        _exploration = exploration;
        _logger = logger;
    }

    public async Task<bool?> HasEverStartedAsync(Guid userId, Guid entityId)
    {
        try
        {
            return await _exploration.HasEverStartedTourAsync(userId, entityId);
        }
        catch (Exception exception) when (exception is TimeoutException or DbException { IsTransient: true })
        {
            _logger.LogWarning(exception, "Tour execution check temporarily unavailable for tour {TourId}", entityId);
            return null;
        }
    }
}
