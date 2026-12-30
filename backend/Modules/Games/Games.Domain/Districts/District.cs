using Games.Domain.LocationChallenges;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Districts;

public sealed class District : AggregateRoot
{
    private readonly List<DistrictBoundaryPoint> _boundary = [];
    private readonly List<DistrictChallenge> _challenges = [];
    private readonly List<DistrictCompletion> _completions = [];
    private readonly List<DistrictOwnershipChange> _ownershipChanges = [];

    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public IReadOnlyList<DistrictBoundaryPoint> Boundary => _boundary.AsReadOnly();
    public IReadOnlyList<DistrictChallenge> Challenges => _challenges.AsReadOnly();
    public IReadOnlyList<DistrictCompletion> Completions => _completions.AsReadOnly();
    public IReadOnlyList<DistrictOwnershipChange> OwnershipChanges => _ownershipChanges.AsReadOnly();
    public Guid? OwnerId { get; private set; }
    public DateTime? DefenseDueAtUtc { get; private set; }
    public Guid? LastForfeitedOwnerId { get; private set; }
    public DateTime? LastForfeitedAtUtc { get; private set; }
    public int MinimumClaimScore { get; private set; }
    public int Version { get; private set; }

    private District() { }

    public District(string name, string description, IReadOnlyList<ChallengeLocation> boundary,
        IReadOnlyList<Guid> challengeIds, IReadOnlyDictionary<Guid, ChallengeLocation> publishedLocations)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("Kvart mora imati naziv i opis.");
        }

        if (boundary.Count < 3 || boundary.Distinct().Count() != boundary.Count)
        {
            throw new DomainException("Granica kvarta mora imati najmanje tri različite tačke, bez ponavljanja.");
        }

        ValidateBoundary(boundary);
        if (challengeIds.Count < 5 || challengeIds.Distinct().Count() != challengeIds.Count)
        {
            throw new DomainException("Kvart mora imati najmanje pet različitih objavljenih izazova.");
        }

        foreach (var challengeId in challengeIds)
        {
            if (!publishedLocations.TryGetValue(challengeId, out var location) || !Contains(boundary, location))
            {
                throw new DomainException("Svaki izabrani izazov mora biti objavljen i počinjati unutar kvarta.");
            }

            _challenges.Add(new DistrictChallenge(challengeId));
        }

        Name = name.Trim();
        Description = description.Trim();
        _boundary.AddRange(boundary.Select((point, index) => new DistrictBoundaryPoint(index, point)));
    }

    public void RecordCompletion(Guid playerId, Guid challengeId, DateTime completedAtUtc) =>
        RecordCompletions([playerId], challengeId, completedAtUtc);

    public void RecordCompletions(IEnumerable<Guid> playerIds, Guid challengeId, DateTime completedAtUtc)
    {
        if (!_challenges.Any(challenge => challenge.ChallengeId == challengeId))
        {
            throw new DomainException("Izazov ne pripada ovom kvartu.");
        }

        var completedPlayers = _completions.Where(item => item.ChallengeId == challengeId).Select(item => item.PlayerId);
        var newPlayers = playerIds.Except(completedPlayers).ToList();
        if (newPlayers.Count == 0)
        {
            return;
        }

        ExpireDefense(completedAtUtc);
        _completions.AddRange(newPlayers.Select(playerId => new DistrictCompletion(playerId, challengeId, completedAtUtc)));
        Version++;

        var leader = DistrictStandings.Rank(_completions, OwnerId)
            .FirstOrDefault(entry => entry.Score >= MinimumClaimScore && CanClaim(entry));
        if (leader is not null && OwnerId != leader.PlayerId)
        {
            ChangeOwner(leader.PlayerId, completedAtUtc);
        }
    }

    public void RecordActivation(Guid playerId, DateTime activatedAtUtc)
    {
        ExpireDefense(activatedAtUtc);
        if (OwnerId == playerId && DefenseDueAtUtc is DateTime due
            && DistrictCalendar.Day(activatedAtUtc).AddDays(1) == DistrictCalendar.Day(due))
        {
            DefenseDueAtUtc = DistrictCalendar.StartOfDay(DistrictCalendar.Day(due).AddDays(1));
            Version++;
        }
    }

    public void ExpireDefense(DateTime nowUtc)
    {
        if (OwnerId.HasValue && DefenseDueAtUtc is null)
        {
            var acquired = _ownershipChanges.MaxBy(change => change.Order)!.ChangedAtUtc;
            DefenseDueAtUtc = DistrictCalendar.StartOfDay(DistrictCalendar.Day(acquired).AddDays(2));
            Version++;
        }

        while (OwnerId is Guid owner && DefenseDueAtUtc is DateTime due && due <= nowUtc)
        {
            var standings = DistrictStandings.Rank(_completions.Where(item => item.CompletedAtUtc < due));
            MinimumClaimScore = standings.First(entry => entry.PlayerId == owner).Score;
            LastForfeitedOwnerId = owner;
            LastForfeitedAtUtc = due;
            var successor = standings.FirstOrDefault(entry => entry.PlayerId != owner && entry.Score >= MinimumClaimScore);
            ChangeOwner(successor?.PlayerId, due);
        }
    }

    private bool CanClaim(DistrictStanding entry) =>
        entry.PlayerId != LastForfeitedOwnerId || entry.ReachedAtUtc > LastForfeitedAtUtc;

    private void ChangeOwner(Guid? playerId, DateTime changedAtUtc)
    {
        OwnerId = playerId;
        DefenseDueAtUtc = playerId is null
            ? null
            : DistrictCalendar.StartOfDay(DistrictCalendar.Day(changedAtUtc).AddDays(2));
        Version++;
        _ownershipChanges.Add(new DistrictOwnershipChange(Version, playerId, changedAtUtc));
    }

    private static void ValidateBoundary(IReadOnlyList<ChallengeLocation> boundary)
    {
        var origin = boundary[0];
        var area = 0.0;
        for (var index = 0; index < boundary.Count; index++)
        {
            var next = (index + 1) % boundary.Count;
            var start = boundary[index];
            var end = boundary[next];
            area += Cross(origin, start, end);

            for (var other = index + 2; other < boundary.Count; other++)
            {
                var otherNext = (other + 1) % boundary.Count;
                if (otherNext != index && Intersects(start, end, boundary[other], boundary[otherNext]))
                {
                    throw new DomainException("Granica kvarta ne sme seći samu sebe.");
                }
            }
        }

        if (area == 0)
        {
            throw new DomainException("Granica kvarta mora ograničavati površinu.");
        }
    }

    private static bool Contains(IReadOnlyList<ChallengeLocation> boundary, ChallengeLocation point)
    {
        var inside = false;
        for (var index = 0; index < boundary.Count; index++)
        {
            var start = boundary[index];
            var end = boundary[(index + 1) % boundary.Count];
            if (Cross(start, end, point) == 0 && IsOnSegment(start, end, point))
            {
                return true;
            }

            // Count intersections with a horizontal ray from the challenge towards the east.
            if ((start.Latitude > point.Latitude) != (end.Latitude > point.Latitude))
            {
                var crossingLongitude = start.Longitude + (end.Longitude - start.Longitude)
                    * (point.Latitude - start.Latitude) / (end.Latitude - start.Latitude);
                if (point.Longitude < crossingLongitude)
                {
                    inside = !inside;
                }
            }
        }

        return inside;
    }

    private static bool Intersects(ChallengeLocation a, ChallengeLocation b, ChallengeLocation c, ChallengeLocation d)
    {
        var abc = Cross(a, b, c);
        var abd = Cross(a, b, d);
        var cda = Cross(c, d, a);
        var cdb = Cross(c, d, b);
        return (abc * abd < 0 && cda * cdb < 0)
            || (abc == 0 && IsOnSegment(a, b, c))
            || (abd == 0 && IsOnSegment(a, b, d))
            || (cda == 0 && IsOnSegment(c, d, a))
            || (cdb == 0 && IsOnSegment(c, d, b));
    }

    private static double Cross(ChallengeLocation start, ChallengeLocation end, ChallengeLocation point) =>
        (end.Longitude - start.Longitude) * (point.Latitude - start.Latitude)
        - (end.Latitude - start.Latitude) * (point.Longitude - start.Longitude);

    private static bool IsOnSegment(ChallengeLocation start, ChallengeLocation end, ChallengeLocation point) =>
        point.Latitude >= Math.Min(start.Latitude, end.Latitude)
        && point.Latitude <= Math.Max(start.Latitude, end.Latitude)
        && point.Longitude >= Math.Min(start.Longitude, end.Longitude)
        && point.Longitude <= Math.Max(start.Longitude, end.Longitude);
}
