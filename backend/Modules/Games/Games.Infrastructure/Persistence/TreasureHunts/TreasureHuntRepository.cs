using Games.Application.TreasureHunts;
using Games.Domain.TreasureHunts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.TreasureHunts;

internal sealed class TreasureHuntRepository : ITreasureHuntRepository
{
    private readonly GamesDbContext _context;

    public TreasureHuntRepository(GamesDbContext context)
    {
        _context = context;
    }

    public Task<TreasureHunt?> GetByIdAsync(Guid id)
    {
        return _context.TreasureHunts.SingleOrDefaultAsync(hunt => hunt.Id == id);
    }

    public void Add(TreasureHunt hunt)
    {
        _context.TreasureHunts.Add(hunt);
    }

    public void Remove(TreasureHunt hunt)
    {
        _context.TreasureHunts.Remove(hunt);
    }
}
