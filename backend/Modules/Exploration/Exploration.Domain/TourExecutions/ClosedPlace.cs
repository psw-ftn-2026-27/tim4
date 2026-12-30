namespace Exploration.Domain.TourExecutions;

// A key point or an alternative that is closed for one session. The moment keeps the tourist's offset, so
// it tells both the tourist's local day and the order of reports. A place the tourist did not report was
// accepted from another tourist's report, so it does not count as a new one.
public sealed record ClosedPlace
{
    public Guid PlaceId { get; private init; }
    public DateTimeOffset RecordedAt { get; private init; }
    public bool IsReportedByTourist { get; private init; }

    private ClosedPlace() { }

    public ClosedPlace(Guid placeId, DateTimeOffset recordedAt, bool isReportedByTourist)
    {
        PlaceId = placeId;
        RecordedAt = recordedAt;
        IsReportedByTourist = isReportedByTourist;
    }
}
