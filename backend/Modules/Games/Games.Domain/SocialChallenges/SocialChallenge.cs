using Games.Domain.LocationChallenges;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallenges;

public sealed class SocialChallenge : AggregateRoot
{
    public string Name { get; private set; } = null!;
    public ActivityTime ActivityTime { get; private set; } = null!;
    public int RequiredParticipants { get; private set; }
    public decimal RangeInMeters { get; private set; }
    public int XpReward { get; private set; }
    public string CompletionMessage { get; private set; } = null!;
    public double? Latitude { get; private set; }
    public double? Longitude { get; private set; }
    public SocialChallengeStatus Status { get; private set; }

    private SocialChallenge() { }

    public SocialChallenge(string name, ActivityTime activityTime, int requiredParticipants,
        decimal rangeInMeters, int xpReward, string completionMessage, double? latitude = null, double? longitude = null) : base(Guid.NewGuid())
    {
        SetDetails(new SocialChallengeDetails(name, activityTime, requiredParticipants, rangeInMeters, xpReward, completionMessage),
            new ChallengeLocation(latitude, longitude));
        Status = SocialChallengeStatus.Draft;
    }

    public void UpdateDetails(string name, ActivityTime activityTime, int requiredParticipants,
        decimal rangeInMeters, int xpReward, string completionMessage, double? latitude = null, double? longitude = null)
    {
        if (Status != SocialChallengeStatus.Draft)
        {
            throw new DomainException("Moguće je izmeniti samo nacrt izazova.");
        }

        SetDetails(new SocialChallengeDetails(name, activityTime, requiredParticipants, rangeInMeters, xpReward, completionMessage),
            new ChallengeLocation(latitude, longitude));
    }

    public void Publish()
    {
        if (Status != SocialChallengeStatus.Draft && Status != SocialChallengeStatus.Retired)
        {
            throw new DomainException("Možete objaviti samo nacrt ili povučeni izazov.");
        }

        _ = new ChallengeLocation(Latitude, Longitude);
        Status = SocialChallengeStatus.Published;
    }

    public void Retire()
    {
        if (Status != SocialChallengeStatus.Published)
        {
            throw new DomainException("Moguće je povući samo objavljen izazov.");
        }

        Status = SocialChallengeStatus.Retired;
    }

    public void ReturnToDraft()
    {
        if (Status != SocialChallengeStatus.Published)
        {
            throw new DomainException("Samo objavljeni sadržaj možete vratiti u nacrt.");
        }

        Status = SocialChallengeStatus.Draft;
    }

    public void Unarchive()
    {
        if (Status != SocialChallengeStatus.Archived)
        {
            throw new DomainException("Samo arhivirani sadržaj možete vratiti u povučeno stanje.");
        }

        Status = SocialChallengeStatus.Retired;
    }

    public void Archive()
    {
        if (Status != SocialChallengeStatus.Retired)
        {
            throw new DomainException("Moguće je arhivirati samo povučen izazov.");
        }

        Status = SocialChallengeStatus.Archived;
    }

    public void EnsureCanBeJoined(ChallengeLocation position, DateTime now)
    {
        if (Status != SocialChallengeStatus.Published)
        {
            throw new DomainException("Moguće je aktivirati samo objavljen izazov.");
        }

        if (!IsInRange(position))
        {
            throw new DomainException("Niste u opsegu izazova.");
        }

        var time = TimeOnly.FromDateTime(now.ToLocalTime());
        if (time < ActivityTime.Start || time > ActivityTime.End)
        {
            throw new DomainException("Izazov trenutno nije aktivan.");
        }
    }

    internal bool IsInRange(ChallengeLocation position)
    {
        var location = new ChallengeLocation(Latitude, Longitude);
        return location.DistanceTo(position) <= (double)RangeInMeters;
    }

    public void EnsureCanBeDeleted()
    {
        if (Status != SocialChallengeStatus.Draft && Status != SocialChallengeStatus.Archived)
        {
            throw new DomainException("Moguće je obrisati samo nacrt ili arhivirani izazov.");
        }
    }

    private void SetDetails(SocialChallengeDetails details, ChallengeLocation location)
    {
        Name = details.Name;
        ActivityTime = details.ActivityTime;
        RequiredParticipants = details.RequiredParticipants;
        RangeInMeters = details.RangeInMeters;
        XpReward = details.XpReward;
        CompletionMessage = details.CompletionMessage;
        Latitude = location.Latitude;
        Longitude = location.Longitude;
    }
}
