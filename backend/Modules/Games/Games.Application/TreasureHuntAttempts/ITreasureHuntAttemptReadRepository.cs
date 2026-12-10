using Games.Application.TreasureHuntPlaying;
using Shared.Domain;

namespace Games.Application.TreasureHuntAttempts;

public interface ITreasureHuntAttemptReadRepository
{
    Task<PageResult<LeaderboardEntryDto>> GetLeaderboardAsync(Guid huntId, int page, int pageSize);
}
