namespace Exploration.Domain.LocationSearchRecords;

// A search may give only one end of the range, so either end may be null.
public sealed record PriceRangeUsage(long? PriceFrom, long? PriceTo, int Count);
