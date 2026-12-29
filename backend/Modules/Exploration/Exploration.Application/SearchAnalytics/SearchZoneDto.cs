namespace Exploration.Application.SearchAnalytics;

// The bounds of a zone in degrees and its center, so the client can draw it and centre a map on it.
public sealed record SearchZoneDto(
    int Row,
    int Column,
    double South,
    double West,
    double North,
    double East,
    double CenterLatitude,
    double CenterLongitude);
