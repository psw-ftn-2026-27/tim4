using Games.Domain.TreasureHunts;

namespace Games.Application.TreasureHunts;

public interface ITreasureHuntRepository
{
    Task<TreasureHunt?> GetByIdAsync(Guid id);
    void Add(TreasureHunt hunt);
    void Remove(TreasureHunt hunt);
}
