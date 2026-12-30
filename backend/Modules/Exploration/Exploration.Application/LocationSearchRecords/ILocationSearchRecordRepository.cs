using Exploration.Domain.LocationSearchRecords;

namespace Exploration.Application.LocationSearchRecords;

public interface ILocationSearchRecordRepository
{
    // Every search whose center lies in the area and that was run within the period.
    Task<List<LocationSearchRecord>> GetInAsync(SearchArea area, SearchPeriod period);
    void Add(LocationSearchRecord record);
}
