using Games.Domain.TreasureHuntAttempts;

namespace Games.Application.TreasureHuntAttempts;

public interface ITreasureHuntAttemptRepository
{
    Task<TreasureHuntAttempt?> GetByIdAsync(Guid id);
    Task<List<TreasureHuntAttempt>> GetByHuntAndUserAsync(Guid huntId, Guid userId);
    Task<TreasureHuntAttempt?> GetInProgressAsync(Guid huntId, Guid userId);
    Task<List<TreasureHuntAttempt>> GetInProgressByHuntAsync(Guid huntId);
    void Add(TreasureHuntAttempt attempt);
}
