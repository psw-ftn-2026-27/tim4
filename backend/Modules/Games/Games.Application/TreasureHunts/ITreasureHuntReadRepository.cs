using Games.Application.TreasureHuntAuthoring;

namespace Games.Application.TreasureHunts;

public interface ITreasureHuntReadRepository
{
    Task<List<TreasureHuntDto>> GetAllAsync();
    Task<TreasureHuntDetailsDto?> GetDetailsAsync(Guid id);
}
