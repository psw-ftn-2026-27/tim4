namespace Exploration.Domain.TourExecutions;

// A detail of a reached key point the tourist found in the session, with the time it was found.
// The detail belongs to the tour, so the session refers to it and its key point by ID only.
public sealed record FoundDetail
{
    public Guid KeyPointId { get; private init; }
    public Guid DetailId { get; private init; }
    public DateTime FoundAt { get; private init; }

    private FoundDetail() { }

    public FoundDetail(Guid keyPointId, Guid detailId, DateTime foundAt)
    {
        KeyPointId = keyPointId;
        DetailId = detailId;
        FoundAt = foundAt;
    }
}
