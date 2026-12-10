using Games.Application.TreasureHuntAuthoring;
using Games.Application.TreasureHuntPlaying;

namespace Games.Application.TreasureHunts;

public interface ITreasureHuntReadRepository
{
    Task<List<TreasureHuntDto>> GetAllAsync();
    Task<TreasureHuntDetailsDto?> GetDetailsAsync(Guid id);
    Task<List<PublishedTreasureHuntDto>> GetPublishedAsync();
}
