using Games.Application.DistrictParticipants;
using Games.Domain.DistrictParticipants;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.DistrictParticipants;

internal sealed class DistrictParticipantRepository : IDistrictParticipantRepository
{
    private readonly GamesDbContext _context;

    public DistrictParticipantRepository(GamesDbContext context)
    {
        _context = context;
    }

    public Task<DistrictParticipant?> GetByUserIdAsync(Guid userId) =>
        _context.DistrictParticipants.SingleOrDefaultAsync(participant => participant.UserId == userId);

    public void Add(DistrictParticipant participant)
    {
        _context.DistrictParticipants.Add(participant);
    }
}
