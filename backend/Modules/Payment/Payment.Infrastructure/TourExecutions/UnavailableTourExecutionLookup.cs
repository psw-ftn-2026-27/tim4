using Payment.Application.Refund;

namespace Payment.Infrastructure.TourExecutions;

internal sealed class UnavailableTourExecutionLookup : ITourExecutionLookup
{
    public Task<bool?> HasEverStartedAsync(Guid userId, Guid entityId) => Task.FromResult<bool?>(null);
}
