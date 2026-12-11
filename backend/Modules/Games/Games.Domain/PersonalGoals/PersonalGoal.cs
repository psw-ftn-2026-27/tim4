using Games.Domain.Experience;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.PersonalGoals;

public sealed class PersonalGoal : AggregateRoot
{
    public const int MaxActive = 5;

    public Guid UserId { get; private set; }
    public GoalType Type { get; private set; }
    public GoalStatus Status { get; private set; }
    public int Target { get; private set; }
    public int Progress { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime Deadline { get; private set; }
    public DateTime? FulfilledAt { get; private set; }
    public int? ActiveSlot { get; private set; }
    public int Version { get; private set; }
    public bool HasExpirationJob { get; private set; }

    private PersonalGoal() { }

    private PersonalGoal(Guid userId, GoalType type, int target, DateTime deadline, DateTime now, int activeSlot)
        : base(Guid.NewGuid())
    {
        UserId = userId;
        Type = type;
        Target = target;
        Deadline = deadline;
        CreatedAt = now;
        ActiveSlot = activeSlot;
    }

    public static PersonalGoal Create(Guid userId, GoalType type, int target, DateTime deadline,
        DateTime now, IReadOnlyList<PersonalGoal> activeGoals)
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomainException("Izaberite tip cilja.");
        }

        ValidateTargetAndDeadline(target, deadline, now, 0);
        var occupiedSlots = activeGoals.Where(goal => goal.Deadline > now).Select(goal => goal.ActiveSlot);
        var slot = Enumerable.Range(1, MaxActive).FirstOrDefault(slot => !occupiedSlots.Contains(slot));
        if (slot == 0)
        {
            throw new DomainException("Možete imati najviše pet aktivnih ciljeva.");
        }

        return new PersonalGoal(userId, type, target, deadline, now, slot);
    }

    public void Update(int target, DateTime deadline, DateTime now)
    {
        EnsureActive(now);
        ValidateTargetAndDeadline(target, deadline, now, Progress);
        Target = target;
        Deadline = deadline;
        FulfillIfReached(now);
        Version++;
    }

    public void UseScheduledExpiration()
    {
        HasExpirationJob = true;
    }

    public bool RecordActivity(EarnedXp award)
    {
        if (Status != GoalStatus.Active || UserId != award.UserId ||
            award.EarnedAt <= CreatedAt || award.EarnedAt >= Deadline)
        {
            return false;
        }

        var increase = Type switch
        {
            GoalType.Experience => award.Xp,
            GoalType.SocialChallenges when award.Source == XpSource.Social => 1,
            GoalType.Quizzes when award.Source == XpSource.Quiz => 1,
            GoalType.LocationChallenges when award.Source == XpSource.Location => 1,
            GoalType.TreasureHunts when award.Source == XpSource.TreasureHunt => 1,
            _ => 0
        };
        if (increase <= 0)
        {
            return false;
        }

        Progress += Math.Min(increase, Target - Progress);
        FulfillIfReached(award.EarnedAt);
        Version++;
        return Status == GoalStatus.Fulfilled;
    }

    public bool Expire(DateTime now)
    {
        if (Status == GoalStatus.Active && now >= Deadline)
        {
            Status = GoalStatus.Expired;
            ActiveSlot = null;
            Version++;
            return true;
        }
        return false;
    }

    public void EnsureActive(DateTime now)
    {
        if (Status != GoalStatus.Active || now >= Deadline)
        {
            throw new DomainException("Možete menjati ili brisati samo aktivne ciljeve.");
        }
    }

    private void FulfillIfReached(DateTime now)
    {
        if (Progress >= Target)
        {
            Status = GoalStatus.Fulfilled;
            FulfilledAt = now;
            ActiveSlot = null;
        }
    }

    private static void ValidateTargetAndDeadline(int target, DateTime deadline, DateTime now, int progress)
    {
        if (target <= 0 || target < progress)
        {
            throw new DomainException("Ciljna vrednost mora biti pozitivna i najmanje jednaka trenutnom napretku.");
        }
        if (deadline <= now)
        {
            throw new DomainException("Rok mora biti u budućnosti.");
        }
    }
}
