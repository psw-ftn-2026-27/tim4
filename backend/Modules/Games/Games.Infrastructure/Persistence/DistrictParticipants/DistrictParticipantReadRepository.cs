using Games.Application.DistrictParticipants;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.DistrictParticipants;

internal sealed class DistrictParticipantReadRepository : IDistrictParticipantReadRepository
{
    private readonly GamesDbContext _context;

    public DistrictParticipantReadRepository(GamesDbContext context)
    {
        _context = context;
    }

    public Task<Dictionary<Guid, string>> GetNicknamesAsync(IReadOnlyList<Guid> userIds) =>
        _context.DistrictParticipants.AsNoTracking()
            .Where(participant => userIds.Contains(participant.UserId))
            .ToDictionaryAsync(participant => participant.UserId, participant => participant.Nickname);
}
