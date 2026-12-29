using Exploration.Domain.LocationSearchRecords;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

public sealed class Tour : AggregateRoot
{
    private const int MinimumDescriptionLengthForPublishing = 100;
    private const int MinimumKeyPointsForPublishing = 2;

    private const int MaximumYearsToPlanAhead = 5;

    // How long every place in a plan must stay open after the tourist arrives.
    private static readonly TimeSpan PlannedStay = TimeSpan.FromMinutes(45);

    private readonly List<TransportTime> _transportTimes = [];
    private readonly List<KeyPoint> _keyPoints = [];

    public Guid AuthorId { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public TourDifficulty Difficulty { get; private set; }
    public List<string> Tags { get; private set; }
    public TourStatus Status { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public DateTime? ArchivedAt { get; private set; }
    public RecommendedGroupSize RecommendedGroupSize { get; private set; }
    public IReadOnlyList<TransportTime> TransportTimes => _transportTimes;
    public IReadOnlyList<KeyPoint> KeyPoints => _keyPoints;
    public double LengthInKm { get; private set; }
    // The zone of searches the author created the tour from, or null for a tour created otherwise.
    public SearchZone? SourceZone { get; private set; }

    private Tour()
    {
        Name = null!;
        Description = null!;
        Tags = null!;
        RecommendedGroupSize = null!;
    }

    public Tour(Guid authorId, string name, string description, TourDifficulty difficulty, List<string> tags,
        RecommendedGroupSize recommendedGroupSize)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A tour requires a name.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A tour requires a description.");
        }
        if (tags is null || tags.Count == 0)
        {
            throw new DomainException("A tour requires at least one tag.");
        }
        if (recommendedGroupSize is null)
        {
            throw new DomainException("A tour requires a recommended group size.");
        }

        AuthorId = authorId;
        Name = name;
        Description = description;
        Difficulty = difficulty;
        Tags = tags;
        RecommendedGroupSize = recommendedGroupSize;
        Status = TourStatus.Draft;
    }

    public void MarkAsCreatedFrom(SearchZone zone)
    {
        if (zone is null)
        {
            throw new DomainException("Zona pretrage je obavezna.");
        }
        if (Status != TourStatus.Draft || SourceZone is not null)
        {
            throw new DomainException("Zona iz koje je tura nastala beleži se samo jednom, dok je tura u pripremi.");
        }

        SourceZone = zone;
    }

    public void AddTransportTime(TransportMode transport, int minutes)
    {
        if (_transportTimes.Any(time => time.Transport == transport))
        {
            throw new DomainException($"The tour already has a time for {transport}.");
        }

        _transportTimes.Add(new TransportTime(transport, minutes));
    }

    public void AddKeyPoint(KeyPoint keyPoint, double lengthInKm)
    {
        EnsureKeyPointsCanChange(lengthInKm);
        if (keyPoint is null)
        {
            throw new DomainException("A key point is required.");
        }

        _keyPoints.Add(keyPoint);
        LengthInKm = lengthInKm;
    }

    public void UpdateKeyPoint(Guid keyPointId, KeyPoint changes, double lengthInKm)
    {
        EnsureKeyPointsCanChange(lengthInKm);
        if (changes is null)
        {
            throw new DomainException("A key point is required.");
        }

        GetKeyPoint(keyPointId).ChangeTo(changes);
        LengthInKm = lengthInKm;
    }

    public void RemoveKeyPoint(Guid keyPointId, double lengthInKm)
    {
        EnsureKeyPointsCanChange(lengthInKm);

        _keyPoints.Remove(GetKeyPoint(keyPointId));
        LengthInKm = lengthInKm;
    }

    public void AddKeyPointDetail(Guid keyPointId, string name, string story, DetailFrame frame)
    {
        EnsureDetailsCanChange();

        GetKeyPoint(keyPointId).AddDetail(name, story, frame);
    }

    public void ChangeKeyPointDetail(Guid keyPointId, Guid detailId, string name, string story, DetailFrame frame)
    {
        EnsureDetailsCanChange();

        GetKeyPoint(keyPointId).ChangeDetail(detailId, name, story, frame);
    }

    public void RemoveKeyPointDetail(Guid keyPointId, Guid detailId)
    {
        EnsureDetailsCanChange();

        GetKeyPoint(keyPointId).RemoveDetail(detailId);
    }

    // isAvailableNearby tells whether Games reports the challenge as active and at most
    // KeyPointChallenge.MaximumDistanceInMeters from the key point.
    public void AttachChallenge(Guid keyPointId, KeyPointChallenge challenge, bool isAvailableNearby)
    {
        EnsureChallengesCanChange();
        if (challenge is null)
        {
            throw new DomainException("Izazov je obavezan.");
        }

        var keyPoint = GetKeyPoint(keyPointId);
        if (keyPoint == _keyPoints[^1])
        {
            throw new DomainException("Poslednja tačka ture ne može imati izazov.");
        }
        if (!isAvailableNearby)
        {
            throw new DomainException($"Može se vezati samo aktivan izazov udaljen najviše {KeyPointChallenge.MaximumDistanceInMeters} m od tačke.");
        }
        if (_keyPoints.Any(other => other != keyPoint && other.Challenge == challenge))
        {
            throw new DomainException("Izazov je već vezan za drugu tačku ove ture.");
        }

        keyPoint.AttachChallenge(challenge);
    }

    public void DetachChallenge(Guid keyPointId)
    {
        EnsureChallengesCanChange();

        GetKeyPoint(keyPointId).DetachChallenge();
    }

    // Availability can change in every status of the tour, because places close after publishing too.
    public void ChangeAvailability(Guid keyPointId, Availability availability)
    {
        GetKeyPoint(keyPointId).ChangeAvailability(availability);
    }

    public void ChangeAlternativeAvailability(Guid keyPointId, Guid alternativeId, Availability availability)
    {
        GetKeyPoint(keyPointId).GetAlternative(alternativeId).ChangeAvailability(availability);
    }

    public void MarkAsSecondary(Guid keyPointId)
    {
        EnsureMarksCanChange();

        GetKeyPoint(keyPointId).MarkAsSecondary();
    }

    public void MarkAsEssential(Guid keyPointId)
    {
        EnsureMarksCanChange();

        GetKeyPoint(keyPointId).MarkAsEssential();
    }

    // Allowed in every state: a new alternative at the end of the list takes nothing from the buyers
    // of a published tour, and replaces a place that closed after publishing.
    public void AddAlternative(Guid keyPointId, string name, Location location, string story)
    {
        GetKeyPoint(keyPointId).AddAlternative(name, location, story);
    }

    public void ChangeAlternative(Guid keyPointId, Guid alternativeId, string name, Location location, string story)
    {
        EnsureExistingAlternativesCanChange();

        GetKeyPoint(keyPointId).GetAlternative(alternativeId).ChangeTo(name, location, story);
    }

    public void MoveAlternative(Guid keyPointId, Guid alternativeId, int position)
    {
        EnsureExistingAlternativesCanChange();

        GetKeyPoint(keyPointId).MoveAlternative(alternativeId, position);
    }

    public void RemoveAlternative(Guid keyPointId, Guid alternativeId)
    {
        EnsureExistingAlternativesCanChange();

        GetKeyPoint(keyPointId).RemoveAlternative(alternativeId);
    }

    // availableChallenges holds the bound challenges that Games reports as active and at most
    // KeyPointChallenge.MaximumDistanceInMeters from their own key point.
    public void Publish(TourPricing pricing, IReadOnlyCollection<KeyPointChallenge> availableChallenges)
    {
        if (pricing is null)
        {
            throw new DomainException("A tour can be published only with a pricing.");
        }
        if (Status != TourStatus.Draft)
        {
            throw new DomainException("Only a draft tour can be published.");
        }
        if (Description.Length < MinimumDescriptionLengthForPublishing)
        {
            throw new DomainException($"A tour can be published only with a description of at least {MinimumDescriptionLengthForPublishing} characters.");
        }
        if (_transportTimes.Count == 0)
        {
            throw new DomainException("A tour can be published only with at least one transport time.");
        }
        if (_keyPoints.Count < MinimumKeyPointsForPublishing)
        {
            throw new DomainException($"A tour can be published only with at least {MinimumKeyPointsForPublishing} key points.");
        }
        // Removing the last key point can leave a challenge on the new last one.
        if (_keyPoints[^1].Challenge is not null)
        {
            throw new DomainException($"Tačka „{_keyPoints[^1].Name}”: poslednja tačka ture ne može imati izazov.");
        }
        var unavailable = _keyPoints.FirstOrDefault(keyPoint =>
            keyPoint.Challenge is not null && !availableChallenges.Contains(keyPoint.Challenge));
        if (unavailable is not null)
        {
            throw new DomainException($"Tačka „{unavailable.Name}”: vezani izazov više nije aktivan ili je udaljen više od {KeyPointChallenge.MaximumDistanceInMeters} m.");
        }

        Status = TourStatus.Published;
        PublishedAt = DateTime.UtcNow;
    }

    public void Archive()
    {
        if (Status != TourStatus.Published)
        {
            throw new DomainException("Only a published tour can be archived.");
        }

        Status = TourStatus.Archived;
        ArchivedAt = DateTime.UtcNow;
    }

    public void Reactivate()
    {
        if (Status != TourStatus.Archived)
        {
            throw new DomainException("Only an archived tour can be reactivated.");
        }

        Status = TourStatus.Published;
        ArchivedAt = null;
    }

    // The tour adjusted to a departure: an available key point is kept, an unavailable one is replaced by
    // its first available alternative or dropped. Both moments are in local time.
    public TourPlan PlanFor(DateTime departure, TransportMode transport, DateTime now)
    {
        // The departure is entered in whole minutes, so the current minute is not in the past yet.
        if (departure < now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute)))
        {
            throw new DomainException("Izaberite termin koji nije u prošlosti.");
        }
        if (departure > now.AddYears(MaximumYearsToPlanAhead))
        {
            throw new DomainException($"Izaberite termin u narednih {MaximumYearsToPlanAhead} godina.");
        }
        var transportTime = _transportTimes.SingleOrDefault(time => time.Transport == transport)
            ?? throw new DomainException("Izaberite način kretanja za koji tura ima uneto trajanje.");

        var minutesPerKm = MinutesPerKm(transportTime);
        var stops = new List<PlannedStop>();
        foreach (var keyPoint in _keyPoints)
        {
            var lastVisited = stops.LastOrDefault(stop => stop.IsVisited);
            stops.Add(PlanStop(keyPoint, lastVisited, departure, minutesPerKm));
        }

        return new TourPlan(departure, transport, stops);
    }

    // The pace of the whole tour, over the straight lines between its key points.
    private double MinutesPerKm(TransportTime transportTime)
    {
        var distanceInKm = _keyPoints
            .Zip(_keyPoints.Skip(1), (from, to) => from.Location.DistanceInKm(to.Location))
            .Sum();
        return distanceInKm == 0 ? 0 : transportTime.Minutes / distanceInKm;
    }

    private static PlannedStop PlanStop(KeyPoint keyPoint, PlannedStop? lastVisited, DateTime departure, double minutesPerKm)
    {
        var arrival = ArrivalAt(keyPoint.Location, lastVisited, departure, minutesPerKm);
        var reason = keyPoint.Availability.ReasonUnavailableFor(arrival, PlannedStay);
        if (reason is null)
        {
            return new PlannedStop(keyPoint, arrival, arrival, PlannedStopOutcome.Kept, null, null);
        }

        foreach (var alternative in keyPoint.Alternatives)
        {
            // The way to the alternative takes its own time, so it is checked at its own arrival.
            var alternativeArrival = ArrivalAt(alternative.Location, lastVisited, departure, minutesPerKm);
            if (alternative.Availability.IsOpenFor(alternativeArrival, PlannedStay))
            {
                return new PlannedStop(keyPoint, alternativeArrival, arrival, PlannedStopOutcome.Replaced, alternative, reason);
            }
        }

        return new PlannedStop(keyPoint, arrival, arrival, PlannedStopOutcome.Dropped, null, reason);
    }

    // The first visited place is reached at departure.
    private static DateTime ArrivalAt(Location place, PlannedStop? lastVisited, DateTime departure, double minutesPerKm) =>
        lastVisited is null
            ? departure
            : lastVisited.Arrival.AddMinutes(lastVisited.VisitedLocation!.DistanceInKm(place) * minutesPerKm);

    private void EnsureKeyPointsCanChange(double lengthInKm)
    {
        if (Status != TourStatus.Draft)
        {
            throw new DomainException("Key points can be changed only while the tour is a draft.");
        }
        if (!double.IsFinite(lengthInKm) || lengthInKm < 0)
        {
            throw new DomainException("A tour length must be a finite number that is not negative.");
        }
    }

    // A change after publishing would alter content buyers paid for and the finds of tourists who
    // already confirmed a detail.
    private void EnsureDetailsCanChange()
    {
        if (Status != TourStatus.Draft)
        {
            throw new DomainException("Key point details can be changed only while the tour is a draft.");
        }
    }

    private void EnsureChallengesCanChange()
    {
        if (Status != TourStatus.Draft)
        {
            throw new DomainException("Izazovi tačaka mogu se menjati samo dok je tura u pripremi.");
        }
    }

    private void EnsureMarksCanChange()
    {
        if (Status != TourStatus.Draft)
        {
            throw new DomainException("Oznaka tačke može se menjati samo dok je tura u pripremi.");
        }
    }

    private void EnsureExistingAlternativesCanChange()
    {
        if (Status != TourStatus.Draft)
        {
            throw new DomainException("Postojeće alternative mogu se menjati samo dok je tura u pripremi.");
        }
    }

    public KeyPoint GetKeyPoint(Guid keyPointId) =>
        _keyPoints.SingleOrDefault(keyPoint => keyPoint.Id == keyPointId)
        ?? throw new NotFoundException("The key point does not exist.");
}
