using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Duels;

// A duel between two explorers, opened at the place of a published quiz. It is opened and joined only
// through DuelOpening, because those rules also need the quiz and the player's other duels.
public sealed class Duel : AggregateRoot
{
    // An open duel nobody joined expires after this period (P6). The read side uses the same constant.
    public const int JoinPeriodInMinutes = 10;

    public Guid QuizId { get; private set; }
    public Guid CreatorId { get; private set; }
    public Guid? OpponentId { get; private set; }
    public DuelCode Code { get; private set; } = null!;
    public DuelStatus Status { get; private set; }
    public DateTime OpenedAt { get; private set; }

    private Duel() { }

    internal Duel(Guid quizId, Guid creatorId, DuelCode code, DateTime openedAt)
        : base(Guid.NewGuid())
    {
        QuizId = quizId;
        CreatorId = creatorId;
        Code = code;
        Status = DuelStatus.Open;
        OpenedAt = openedAt;
    }

    // Once the opponent is in, the duel is in progress and its code no longer admits anyone (P3).
    internal void Join(Guid playerId, DateTime now)
    {
        if (Status != DuelStatus.Open)
        {
            throw new DomainException("Duel više ne prima protivnika.");
        }
        if (IsExpired(now))
        {
            throw new DomainException("Vreme za pridruživanje duelu je isteklo.");
        }
        if (playerId == CreatorId)
        {
            throw new DomainException("Ne možete se pridružiti sopstvenom duelu.");
        }

        OpponentId = playerId;
        Status = DuelStatus.InProgress;
    }

    public void Cancel(Guid playerId)
    {
        if (playerId != CreatorId)
        {
            throw new DomainException("Samo istraživač koji je otvorio duel može da ga otkaže.");
        }
        if (Status != DuelStatus.Open)
        {
            throw new DomainException("Možete otkazati samo otvoren duel.");
        }

        Status = DuelStatus.Cancelled;
    }

    public bool IsExpired(DateTime now)
    {
        return Status == DuelStatus.Open && now - OpenedAt > TimeSpan.FromMinutes(JoinPeriodInMinutes);
    }
}
