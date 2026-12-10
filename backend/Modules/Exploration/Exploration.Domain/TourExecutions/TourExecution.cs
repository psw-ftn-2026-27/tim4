using Exploration.Domain.Tours;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// One session of a tourist going through a tour. It is started by TourStarting, which knows the
// rules that need the tour and the tourist's other sessions, and walked by TourWalking, which
// knows how near the tourist is to the tour's key points.
public sealed class TourExecution : AggregateRoot
{
    private readonly List<ReachedKeyPoint> _reachedKeyPoints = [];
    // Sessions stored before details could be found have no found details in their row, and loading
    // such a session leaves this field null. Every member below treats null as an empty list.
    private List<FoundDetail>? _foundDetails = [];

    public Guid TourId { get; private set; }
    public Guid TouristId { get; private set; }
    public TourExecutionStatus Status { get; private set; }
    public DateTime StartedAt { get; private set; }
    public Location StartLocation { get; private set; }
    public DateTime LastActivityAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime? AbandonedAt { get; private set; }
    // In the order they were reached.
    public IReadOnlyList<ReachedKeyPoint> ReachedKeyPoints => _reachedKeyPoints;
    public int ReachedKeyPointCount => _reachedKeyPoints.Count;
    // In the order they were found.
    public IReadOnlyList<FoundDetail> FoundDetails => _foundDetails ?? [];

    private TourExecution()
    {
        StartLocation = null!;
    }

    public TourExecution(Guid tourId, Guid touristId, Location startLocation, DateTime now)
        : base(Guid.NewGuid())
    {
        if (startLocation is null)
        {
            throw new DomainException("Turu možete da pokrenete tek kada postavite svoju poziciju.");
        }

        TourId = tourId;
        TouristId = touristId;
        Status = TourExecutionStatus.InProgress;
        StartedAt = now;
        StartLocation = startLocation;
        LastActivityAt = now;
    }

    public void Continue(DateTime now)
    {
        if (Status != TourExecutionStatus.InProgress)
        {
            throw new DomainException("Nastaviti se može samo tura koja je u toku.");
        }

        LastActivityAt = now;
    }

    public void RecordActivity(DateTime now)
    {
        EnsureInProgress();

        LastActivityAt = now;
    }

    // Reaching the last key point of the tour completes the session.
    public void ReachKeyPoint(Guid keyPointId, bool isLast, DateTime now)
    {
        EnsureInProgress();
        if (HasReached(keyPointId))
        {
            throw new DomainException("Ova ključna tačka je već dostignuta.");
        }

        _reachedKeyPoints.Add(new ReachedKeyPoint(keyPointId, now));
        if (isLast)
        {
            Status = TourExecutionStatus.Completed;
            CompletedAt = now;
        }
    }

    // The key points reached so far stay recorded in the abandoned session.
    public void Abandon(DateTime now)
    {
        EnsureInProgress();

        Status = TourExecutionStatus.Abandoned;
        AbandonedAt = now;
    }

    // The tourist states that they found a detail of a reached key point. A completed session still
    // accepts it, because reaching the last key point completes the session at once; an abandoned
    // one does not. Whether the detail belongs to the key point is checked by DetailFinding.
    public void FindDetail(Guid keyPointId, Guid detailId, DateTime now)
    {
        if (Status == TourExecutionStatus.Abandoned)
        {
            throw new DomainException("U napuštenoj turi detalji ne mogu da se potvrde.");
        }
        if (!HasReached(keyPointId))
        {
            throw new DomainException("Detalj može da se potvrdi tek kada stignete do njegove tačke.");
        }
        if (HasFound(detailId))
        {
            throw new DomainException("Ovaj detalj ste već pronašli.");
        }

        _foundDetails ??= [];
        _foundDetails.Add(new FoundDetail(keyPointId, detailId, now));
    }

    public bool HasReached(Guid keyPointId) =>
        _reachedKeyPoints.Any(reached => reached.KeyPointId == keyPointId);

    public bool HasFound(Guid detailId) =>
        FoundDetails.Any(found => found.DetailId == detailId);

    // The first key point of the tour, in tour order, that this session has not reached yet.
    public Guid NextKeyPointId(IReadOnlyList<Guid> keyPointIds)
    {
        if (keyPointIds.Count == 0)
        {
            throw new DomainException("Tura nema ključnih tačaka.");
        }

        foreach (var keyPointId in keyPointIds)
        {
            if (!HasReached(keyPointId))
            {
                return keyPointId;
            }
        }

        throw new DomainException("Dostigli ste sve ključne tačke ture.");
    }

    private void EnsureInProgress()
    {
        if (Status != TourExecutionStatus.InProgress)
        {
            throw new DomainException("Ova tura više nije u toku.");
        }
    }
}
