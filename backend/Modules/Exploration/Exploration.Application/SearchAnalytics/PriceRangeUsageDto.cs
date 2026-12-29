namespace Exploration.Application.SearchAnalytics;

public sealed record PriceRangeUsageDto(long? PriceFrom, long? PriceTo, int Count);
