using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallenges;

public sealed record SocialChallengeDetails
{
    public string Name { get; }
    public ActivityTime ActivityTime { get; }
    public int RequiredParticipants { get; }
    public decimal RangeInMeters { get; }
    public int XpReward { get; }
    public string CompletionMessage { get; }

    public SocialChallengeDetails(string name, ActivityTime activityTime, int requiredParticipants,
        decimal rangeInMeters, int xpReward, string completionMessage)
    {
        ValidateDescription(name, activityTime);
        ValidateParticipation(requiredParticipants, rangeInMeters);
        ValidateReward(xpReward, completionMessage);

        Name = name;
        ActivityTime = activityTime;
        RequiredParticipants = requiredParticipants;
        RangeInMeters = rangeInMeters;
        XpReward = xpReward;
        CompletionMessage = completionMessage;
    }

    private static void ValidateDescription(string name, ActivityTime activityTime)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Naziv izazova je obavezan.");
        }

        if (activityTime is null)
        {
            throw new DomainException("Vremenski interval je obavezan.");
        }
    }

    private static void ValidateParticipation(int requiredParticipants, decimal rangeInMeters)
    {
        if (requiredParticipants < 2)
        {
            throw new DomainException("Potrebna su najmanje dva učesnika.");
        }

        if (rangeInMeters <= 0)
        {
            throw new DomainException("Opseg u metrima mora biti veći od nule.");
        }
    }

    private static void ValidateReward(int xpReward, string completionMessage)
    {
        if (xpReward <= 0)
        {
            throw new DomainException("XP nagrada mora biti veća od nule.");
        }

        if (string.IsNullOrWhiteSpace(completionMessage))
        {
            throw new DomainException("Završna poruka je obavezna.");
        }

        if (completionMessage.Length > 500)
        {
            throw new DomainException("Završna poruka može imati najviše 500 znakova.");
        }
    }
}
