using Games.Domain.Quizzes;
using Games.Domain.TreasureHuntAttempts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHunts;

public sealed class TreasureHunt : AggregateRoot
{
    public const int QuizOrderNumber = 1;
    private const int MinimumLocationChallengeCount = 2;

    private readonly List<HuntLocationChallenge> _locationChallenges = [];

    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int XpReward { get; private set; }
    public TreasureHuntStatus Status { get; private set; }
    public HuntQuiz Quiz { get; private set; } = null!;
    public IReadOnlyList<HuntLocationChallenge> LocationChallenges => _locationChallenges.AsReadOnly();

    private TreasureHunt() { }

    public TreasureHunt(string name, string description, int xpReward, HuntQuiz quiz,
        List<HuntLocationChallenge> locationChallenges)
        : base(Guid.NewGuid())
    {
        SetContent(name, description, xpReward, quiz, locationChallenges);
        Status = TreasureHuntStatus.Draft;
    }

    public void Edit(string name, string description, int xpReward, HuntQuiz quiz,
        List<HuntLocationChallenge> locationChallenges)
    {
        if (Status != TreasureHuntStatus.Draft)
        {
            throw new DomainException("Možete izmeniti samo nacrt potrage.");
        }

        SetContent(name, description, xpReward, quiz, locationChallenges);
    }

    public void EnsureCanBeDeleted()
    {
        if (Status != TreasureHuntStatus.Draft && Status != TreasureHuntStatus.Archived)
        {
            throw new DomainException("Možete obrisati samo nacrt ili arhiviranu potragu.");
        }
    }

    // The pricing decision is required, but its amount is not stored here: a paid hunt
    // becomes a product in the Payment module.
    public void Publish(HuntPricing pricing)
    {
        if (Status != TreasureHuntStatus.Draft)
        {
            throw new DomainException("Možete objaviti samo nacrt potrage.");
        }
        if (pricing is null)
        {
            throw new DomainException("Pri objavi morate izabrati da li je potraga besplatna ili se plaća.");
        }

        Status = TreasureHuntStatus.Published;
    }

    public void Retire()
    {
        if (Status != TreasureHuntStatus.Published)
        {
            throw new DomainException("Možete povući samo objavljenu potragu.");
        }

        Status = TreasureHuntStatus.Retired;
    }

    public void Archive()
    {
        if (Status != TreasureHuntStatus.Retired)
        {
            throw new DomainException("Možete arhivirati samo povučenu potragu.");
        }

        Status = TreasureHuntStatus.Archived;
    }

    public Location StartPoint()
    {
        return Quiz.Location;
    }

    public TreasureHuntAttempt StartAttempt(Guid userId, Location position, DateTime now)
    {
        if (Status != TreasureHuntStatus.Published)
        {
            throw new DomainException("Možete započeti samo objavljenu potragu.");
        }
        if (StartPoint().DistanceInMetersTo(position) > Quiz.RangeInMeters)
        {
            throw new DomainException("Približite se početnoj tački potrage.");
        }

        return new TreasureHuntAttempt(Id, userId, now);
    }

    public string PhotoOf(Guid pointId)
    {
        var point = _locationChallenges
            .SelectMany(challenge => challenge.HiddenLocations)
            .FirstOrDefault(point => point.PointId == pointId);
        if (point is null)
        {
            throw new DomainException("Zadržati se može samo fotografija skrivene tačke ove potrage.");
        }

        return point.ImageAddress;
    }

    public IReadOnlyList<string> PhotoUrls()
    {
        return _locationChallenges
            .SelectMany(challenge => challenge.HiddenLocations)
            .Select(point => point.ImageAddress)
            .ToList();
    }

    private void SetContent(string name, string description, int xpReward, HuntQuiz quiz,
        List<HuntLocationChallenge> locationChallenges)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Potraga mora imati naziv.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("Potraga mora imati opis.");
        }
        if (xpReward <= 0)
        {
            throw new DomainException("XP za pronalazak blaga mora biti veći od nule.");
        }
        if (quiz is null)
        {
            throw new DomainException("Prvi izazov potrage mora biti kviz.");
        }
        if (locationChallenges is null || locationChallenges.Count < MinimumLocationChallengeCount)
        {
            throw new DomainException(
                $"Posle kviza potraga mora imati najmanje {MinimumLocationChallengeCount} lokacijska izazova.");
        }

        Name = name;
        Description = description;
        XpReward = xpReward;
        Quiz = quiz;
        _locationChallenges.Clear();
        _locationChallenges.AddRange(locationChallenges);
        for (var index = 0; index < _locationChallenges.Count; index++)
        {
            _locationChallenges[index].AssignOrderNumber(QuizOrderNumber + 1 + index);
        }
    }
}
