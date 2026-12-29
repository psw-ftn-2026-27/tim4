using Exploration.Application.LocationSearchRecords;
using Exploration.Domain.LocationSearchRecords;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.LocationSearchRecords;

internal sealed class LocationSearchRecordRepository : ILocationSearchRecordRepository
{
    private readonly ExplorationDbContext _dbContext;

    public LocationSearchRecordRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<LocationSearchRecord>> GetInAsync(SearchArea area, SearchPeriod period)
    {
        return _dbContext.LocationSearchRecords
            .Where(record => record.Center.Latitude >= area.South && record.Center.Latitude <= area.North
                && record.Center.Longitude >= area.West && record.Center.Longitude <= area.East
                && record.SearchedAt >= period.Start && record.SearchedAt < period.End)
            .ToListAsync();
    }

    public void Add(LocationSearchRecord record)
    {
        _dbContext.LocationSearchRecords.Add(record);
    }
}
