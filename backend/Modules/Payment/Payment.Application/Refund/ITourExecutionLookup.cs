namespace Payment.Application.Refund;

public interface ITourExecutionLookup
{
    // null means the integration cannot currently answer; it must never be treated as not started.
    Task<bool?> HasEverStartedAsync(Guid userId, Guid entityId);
}
