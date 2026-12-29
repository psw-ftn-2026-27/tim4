namespace Exploration.Domain.LocationSearchRecords;

public sealed record SearchZoneStats(
    SearchZone Zone,
    int SearchCount,
    // Never null for a zone the analytics shows, which always has a search in the period.
    double? AverageResultCount,
    bool IsUnderserved,
    // From 1 to 4, by the number of searches, so the map can colour the zones.
    int Level,
    // Null when no tour published in the period passes through the zone.
    ZoneCoverage? Coverage);
