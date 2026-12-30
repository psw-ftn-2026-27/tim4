using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Duels;

// One question of the duel. The round does not store when it starts: the duel derives that from its
// StartedAt and the earlier rounds, and passes the start in (P5).
public sealed class DuelRound : Entity
{
    private const int PlayerCount = 2;

    private readonly List<DuelAnswer> _answers = [];

    public int Number { get; private set; }
    public DuelQuestion Question { get; private set; }
    public IReadOnlyList<DuelAnswer> Answers => _answers.AsReadOnly();

    private DuelRound()
    {
        Question = null!;
    }

    internal DuelRound(int number, DuelQuestion question)
        : base(Guid.NewGuid())
    {
        Number = number;
        Question = question;
    }

    public DuelAnswer? AnswerOf(Guid playerId)
    {
        return _answers.SingleOrDefault(answer => answer.PlayerId == playerId);
    }

    // The round accepts answers until its deadline (P2).
    internal DateTime Deadline(DateTime start)
    {
        return start.AddSeconds(Duel.RoundLengthInSeconds);
    }

    // The round ends as soon as both players have answered, and otherwise at its deadline.
    internal bool HasEnded(DateTime start, DateTime now)
    {
        return _answers.Count == PlayerCount || now > Deadline(start);
    }

    internal DateTime EndedAt(DateTime start)
    {
        return _answers.Count == PlayerCount ? _answers.Max(answer => answer.AnsweredAt) : Deadline(start);
    }

    // A round without an answer of a player counts as a wrong answer of that player (P3). Of two correct
    // answers the faster one wins (P4); both are measured from the same start of the round (P5).
    internal Guid? Winner()
    {
        return _answers
            .Where(answer => answer.IsCorrect)
            .OrderBy(answer => answer.AnsweredAt)
            .Select(answer => (Guid?)answer.PlayerId)
            .FirstOrDefault();
    }

    internal void Add(DuelAnswer answer)
    {
        if (AnswerOf(answer.PlayerId) is not null)
        {
            throw new DomainException("Na ovo pitanje ste već odgovorili.");
        }

        _answers.Add(answer);
    }
}
