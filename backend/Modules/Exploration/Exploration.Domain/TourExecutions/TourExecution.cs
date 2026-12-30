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
    private readonly List<ListenedNarration> _listenedNarrations = [];
    // Sessions stored before details could be found have no found details in their row, and loading
    // such a session leaves this field null. Every member below treats null as an empty list.
    private List<FoundDetail>? _foundDetails = [];
    // Sessions stored before stories could be unlocked have no unlocked key points in their row, and
    // loading such a session leaves this field null. Every member below treats null as an empty list.
    private List<UnlockedKeyPoint>? _unlockedKeyPoints = [];
    // Sessions stored before the path was recorded have no positions in their row, and loading such a
    // session leaves this field null. Every member below treats null as an empty list.
    private List<WalkedPosition>? _walkedPositions = [];
    // Sessions stored before an abandoned session could be resumed have no pauses in their row, and
    // loading such a session leaves this field null. Every member below treats null as an empty list.
    private List<TourPause>? _pauses = [];
    // Sessions stored before plans existed have no closed places and no declined changes in their row, and
    // loading such a session leaves these fields null. Every member below treats null as an empty list.
    private List<ClosedPlace>? _closedPlaces = [];
    private List<DeclinedChange>? _declinedChanges = [];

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
    // One per key point whose story was played, in the order of their first playback.
    public IReadOnlyList<ListenedNarration> ListenedNarrations => _listenedNarrations;
    // In the order they were found.
    public IReadOnlyList<FoundDetail> FoundDetails => _foundDetails ?? [];
    // In the order they were unlocked.
    public IReadOnlyList<UnlockedKeyPoint> UnlockedKeyPoints => _unlockedKeyPoints ?? [];
    // The path the tourist walked: one position per check, in the order they were recorded.
    public IReadOnlyList<WalkedPosition> WalkedPositions => _walkedPositions ?? [];
    // One per resumption, in the order they happened.
    public IReadOnlyList<TourPause> Pauses => _pauses ?? [];
    // Null for a session started before plans existed; such a session walks in tour order.
    public ExecutionPlan? Plan { get; private set; }
    // The places that never return to the plan of this session, in the order they were recorded.
    public IReadOnlyList<ClosedPlace> ClosedPlaces => _closedPlaces ?? [];
    public IReadOnlyList<DeclinedChange> DeclinedChanges => _declinedChanges ?? [];
    // Changes with every change of the session, so that of two requests that loaded the same session,
    // the second save fails instead of overwriting the first one's change.
    public Guid Version { get; private set; }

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
        Version = Guid.NewGuid();
    }

    // closedPlaceIds are the places reported by other tourists that this one left out of the plan. now has the
    // tourist's offset.
    public TourExecution(Guid tourId, Guid touristId, Location startLocation, ExecutionPlan plan,
        IReadOnlyCollection<Guid> closedPlaceIds, DateTimeOffset now)
        : this(tourId, touristId, startLocation, now.UtcDateTime)
    {
        Plan = plan;
        AddClosedPlaces(closedPlaceIds, false, now);
    }

    public void Continue(DateTime now)
    {
        if (Status != TourExecutionStatus.InProgress)
        {
            throw new DomainException("Nastaviti se može samo tura koja je u toku.");
        }

        LastActivityAt = now;
        Version = Guid.NewGuid();
    }

    // Every check of the position extends the walked path, also when no key point is near.
    public void RecordPosition(Location position, DateTime now)
    {
        EnsureInProgress();

        _walkedPositions ??= [];
        _walkedPositions.Add(new WalkedPosition(position, now));
        LastActivityAt = now;
        Version = Guid.NewGuid();
    }

    // Reaching the last stop of the plan completes the session. isLast tells the same for a session without a
    // plan, which does not know the tour. wasChallengeSolvedWhenReached is null for a key point without a
    // challenge. A replaced key point is reached at its alternative.
    public void ReachKeyPoint(Guid keyPointId, bool? wasChallengeSolvedWhenReached, bool isLast, DateTime now)
    {
        EnsureInProgress();
        if (HasReached(keyPointId))
        {
            throw new DomainException("Ova ključna tačka je već dostignuta.");
        }
        if (Plan is not null && RemainingStops().FirstOrDefault()?.KeyPointId != keyPointId)
        {
            throw new DomainException("Ova ključna tačka nije sledeća u planu.");
        }

        _reachedKeyPoints.Add(new ReachedKeyPoint(keyPointId, now, wasChallengeSolvedWhenReached));
        if (Plan is null ? isLast : RemainingStops().Count == 0)
        {
            Status = TourExecutionStatus.Completed;
            CompletedAt = now;
        }
        Version = Guid.NewGuid();
    }

    // The tourist found the next place of the plan closed, so the rest of the plan changes at once. now has
    // the tourist's offset.
    public void ReportClosed(Guid placeId, ExecutionPlan newPlan, DateTimeOffset now)
    {
        EnsurePlanCanChange();
        if (RemainingStops().FirstOrDefault()?.PlaceId != placeId)
        {
            throw new DomainException("Kao zatvoreno možete da prijavite samo sledeće mesto u planu.");
        }

        AddClosedPlaces([placeId], true, now);
        ChangePlan(newPlan, now);
    }

    // The tourist agreed to change the rest of the plan. reportedPlaceIds are the places accepted from other
    // tourists' reports; a change by the author closes no place, because the new plan already follows it.
    public void AcceptPlanChange(IReadOnlyCollection<Guid> reportedPlaceIds, ExecutionPlan newPlan, DateTimeOffset now)
    {
        EnsurePlanCanChange();

        AddClosedPlaces(reportedPlaceIds, false, now);
        ChangePlan(newPlan, now);
    }

    // The tourist goes on by the same plan and is not warned about the same changes again.
    public void KeepPlan(IReadOnlyCollection<PlanWarning> declined, DateTimeOffset now)
    {
        EnsurePlanCanChange();

        _declinedChanges ??= [];
        _declinedChanges.AddRange(declined.Select(warning => new DeclinedChange(warning.PlaceId, warning.Cause, now)));
        LastActivityAt = now.UtcDateTime;
        Version = Guid.NewGuid();
    }

    public ExecutionPlan GetPlan() =>
        Plan ?? throw new DomainException("Ovu turu ste pokrenuli bez plana obilaska, pa plan ne može da se menja.");

    // The unreached places of the plan, in order; empty for a session without a plan.
    public IReadOnlyList<ExecutionStop> RemainingStops() =>
        Plan is null ? [] : Plan.Stops.Where(stop => stop.IsVisited && !HasReached(stop.KeyPointId)).ToList();

    // How long the rest of the path takes by the plan, from the last reached stop or from the moment the
    // plan was made.
    public TimeSpan RemainingDuration()
    {
        var plan = GetPlan();
        var remaining = RemainingStops();
        if (remaining.Count == 0)
        {
            return TimeSpan.Zero;
        }

        var passedUntil = plan.Stops
            .Where(stop => HasReached(stop.KeyPointId))
            .Select(stop => stop.Arrival)
            .Append(plan.PlannedAt)
            .Max();
        return remaining[^1].Arrival - passedUntil;
    }

    // The place the tourist visits for a key point: its alternative when the plan replaces it.
    public Guid PlaceIdOf(Guid keyPointId) =>
        Plan?.Stops.SingleOrDefault(stop => stop.KeyPointId == keyPointId)?.PlaceId ?? keyPointId;

    // False for a key point the plan dropped or replaced by an alternative.
    public bool Visits(Guid keyPointId) =>
        Plan is null || Plan.Stops.Any(stop => stop.KeyPointId == keyPointId && stop.Outcome == PlannedStopOutcome.Kept);

    // The last stop of a plan ends the tour, so its story needs no solved challenge. The challenge belongs to
    // the key point itself, so it does not lock the story of the alternative that replaces it.
    public bool AsksForChallengeAt(Guid keyPointId) =>
        Visits(keyPointId) && !IsLastInPlan(keyPointId);

    private bool IsLastInPlan(Guid keyPointId) =>
        Plan?.Stops.LastOrDefault(stop => stop.IsVisited)?.KeyPointId == keyPointId;

    // A report is valid for one day, so declining it is too: a report made on a later day is a new one.
    public bool HasDeclined(Guid placeId, PlanChangeCause cause, DateTimeOffset now) =>
        DeclinedChanges.Any(declined => declined.PlaceId == placeId && declined.Cause == cause
            && (cause == PlanChangeCause.AuthorChange || declined.DeclinedAt.ToOffset(now.Offset).Date == now.Date));

    // The key points reached so far stay recorded in the abandoned session.
    public void Abandon(DateTime now)
    {
        EnsureInProgress();

        Status = TourExecutionStatus.Abandoned;
        AbandonedAt = now;
        Version = Guid.NewGuid();
    }

    // An abandoned session goes on with everything it already holds; the time it stood abandoned is kept
    // as a pause. It is called through TourResuming, which knows the tourist's other sessions.
    internal void Resume(DateTime now)
    {
        if (Status != TourExecutionStatus.Abandoned)
        {
            throw new DomainException("Nastaviti se može samo napuštena tura.");
        }

        _pauses ??= [];
        _pauses.Add(new TourPause(AbandonedAt!.Value, now));
        Status = TourExecutionStatus.InProgress;
        AbandonedAt = null;
        LastActivityAt = now;
        Version = Guid.NewGuid();
    }

    // The first playback of a key point's story starts its listening; every later one is a replay.
    // It is called through NarrationListening, which knows the take the tourist hears.
    internal void RecordListening(Guid keyPointId, Guid takeId, double durationInSeconds, double listenedSeconds,
        DateTime now)
    {
        if (!CanListenTo(keyPointId))
        {
            throw new DomainException("Priča se pušta samo za dostignutu ključnu tačku ture koja je u toku.");
        }

        var index = _listenedNarrations.FindIndex(listened => listened.KeyPointId == keyPointId);
        if (index < 0)
        {
            _listenedNarrations.Add(new ListenedNarration(keyPointId, takeId, durationInSeconds, listenedSeconds));
        }
        else
        {
            _listenedNarrations[index] = _listenedNarrations[index].Replayed(listenedSeconds);
        }
        if (Status == TourExecutionStatus.InProgress)
        {
            LastActivityAt = now;
        }
        Version = Guid.NewGuid();
    }

    // Reaching the last key point completes the session at that same moment, so its story can still
    // be heard in the completed session. No other key point of a finished session can.
    public bool CanListenTo(Guid keyPointId)
    {
        return Status switch
        {
            TourExecutionStatus.InProgress => HasReached(keyPointId),
            TourExecutionStatus.Completed => _reachedKeyPoints[^1].KeyPointId == keyPointId,
            _ => false
        };
    }

    // Null when the story of that key point was not played in this session.
    public ListenedNarration? GetListening(Guid keyPointId) =>
        _listenedNarrations.SingleOrDefault(listened => listened.KeyPointId == keyPointId);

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
        Version = Guid.NewGuid();
    }

    // The tourist unlocks the story of a reached key point. Whether the key point has a challenge, and
    // whether the challenge lets the story be unlocked, is checked by StoryUnlocking.
    public void UnlockStory(Guid keyPointId, StoryUnlockMethod by, DateTime now)
    {
        EnsureInProgress();
        if (!HasReached(keyPointId))
        {
            throw new DomainException("Priča može da se otključa tek kada stignete do njene tačke.");
        }
        if (HasUnlocked(keyPointId))
        {
            throw new DomainException("Priča ove tačke je već otključana.");
        }

        _unlockedKeyPoints ??= [];
        _unlockedKeyPoints.Add(new UnlockedKeyPoint(keyPointId, now, by));
        Version = Guid.NewGuid();
    }

    public bool HasReached(Guid keyPointId) =>
        _reachedKeyPoints.Any(reached => reached.KeyPointId == keyPointId);

    public bool HasFound(Guid detailId) =>
        FoundDetails.Any(found => found.DetailId == detailId);

    public bool HasUnlocked(Guid keyPointId) =>
        UnlockedKeyPoints.Any(unlocked => unlocked.KeyPointId == keyPointId);

    // The first unreached key point of the plan. Without a plan it is the first unreached one of the given
    // key points of the tour, which are in tour order.
    public Guid NextKeyPointId(IReadOnlyList<Guid> keyPointIds)
    {
        if (Plan is not null)
        {
            return RemainingStops().FirstOrDefault()?.KeyPointId
                ?? throw new DomainException("Dostigli ste sve tačke iz plana.");
        }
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

    // The walked path in parts: where the session was paused one part ends and the next one begins, because
    // nobody recorded how the tourist got from one place to the other.
    public IReadOnlyList<IReadOnlyList<WalkedPosition>> WalkedPathParts()
    {
        var parts = new List<IReadOnlyList<WalkedPosition>>();
        var partStart = DateTime.MinValue;
        foreach (var pause in Pauses)
        {
            AddPart(parts, partStart, pause.ResumedAt);
            partStart = pause.ResumedAt;
        }
        AddPart(parts, partStart, DateTime.MaxValue);
        return parts;
    }

    // The straight-line distances between consecutive recorded positions, without the pauses.
    public double WalkedDistanceInKm()
    {
        return WalkedPathParts()
            .Sum(part => part.Zip(part.Skip(1), (from, to) => from.Location.DistanceInKm(to.Location)).Sum());
    }

    // From the start to the end of the session, without the pauses. A session in progress has no end yet, so
    // it lasts until its last activity: the time since the tourist closed the app is not walking.
    public TimeSpan Duration()
    {
        var end = CompletedAt ?? AbandonedAt ?? LastActivityAt;
        return Pauses.Aggregate(end - StartedAt, (duration, pause) => duration - (pause.ResumedAt - pause.AbandonedAt));
    }

    private void AddPart(List<IReadOnlyList<WalkedPosition>> parts, DateTime from, DateTime until)
    {
        var part = WalkedPositions
            .Where(walked => walked.RecordedAt >= from && walked.RecordedAt < until)
            .ToList();
        if (part.Count > 0)
        {
            parts.Add(part);
        }
    }

    private void AddClosedPlaces(IReadOnlyCollection<Guid> placeIds, bool isReportedByTourist, DateTimeOffset now)
    {
        _closedPlaces ??= [];
        _closedPlaces.AddRange(placeIds.Select(placeId => new ClosedPlace(placeId, now, isReportedByTourist)));
    }

    // Without remaining places the session ends: completed when at least one was reached, otherwise abandoned.
    private void ChangePlan(ExecutionPlan newPlan, DateTimeOffset now)
    {
        Plan = newPlan;
        // The new plan follows the author's latest conditions, so any later change of them is a new one.
        _declinedChanges?.RemoveAll(declined => declined.Cause == PlanChangeCause.AuthorChange);
        if (RemainingStops().Count == 0)
        {
            Finish(now.UtcDateTime);
        }
        LastActivityAt = now.UtcDateTime;
        Version = Guid.NewGuid();
    }

    private void Finish(DateTime now)
    {
        if (ReachedKeyPointCount > 0)
        {
            Status = TourExecutionStatus.Completed;
            CompletedAt = now;
        }
        else
        {
            Status = TourExecutionStatus.Abandoned;
            AbandonedAt = now;
        }
    }

    private void EnsurePlanCanChange()
    {
        EnsureInProgress();
        // Throws for a session without a plan.
        GetPlan();
    }

    private void EnsureInProgress()
    {
        if (Status != TourExecutionStatus.InProgress)
        {
            throw new DomainException("Ova tura više nije u toku.");
        }
    }
}
