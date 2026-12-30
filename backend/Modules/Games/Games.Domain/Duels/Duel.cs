using Games.Domain.Quizzes;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Duels;

// A duel between two explorers, opened at the place of a published quiz. It is opened and joined only
// through DuelOpening, because those rules also need the quiz and the player's other duels.
// When the rounds start and end, and when the duel is finished, is never stored: Outcome derives it from
// StartedAt and the times of the answers, so nothing has to run when time passes.
public sealed class Duel : AggregateRoot
{
    // An open duel nobody joined expires after this period (P6). The repository uses the same constant.
    public const int JoinPeriodInMinutes = 10;
    public const int RoundLengthInSeconds = 10;
    public const int PauseBetweenRoundsInSeconds = 3;

    private readonly List<DuelRound> _rounds = [];

    public Guid QuizId { get; private set; }
    public Guid CreatorId { get; private set; }
    public Guid? OpponentId { get; private set; }
    public DuelCode Code { get; private set; } = null!;
    public DuelStatus Status { get; private set; }
    public DateTime OpenedAt { get; private set; }
    // The moment the opponent joined, which is the start of the first round (P5).
    public DateTime? StartedAt { get; private set; }
    // Ordered by number, because the database does not keep the order of the round rows.
    public IReadOnlyList<DuelRound> Rounds => _rounds.OrderBy(round => round.Number).ToList();
    public Guid? SurrenderedBy { get; private set; }
    public DateTime? SurrenderedAt { get; private set; }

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
    // Both players get the quiz's questions in the same order, one round per question (P1).
    internal void Join(Guid playerId, IReadOnlyList<Question> questions, DateTime now)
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
        StartedAt = now;
        _rounds.AddRange(questions.Select((question, index) => new DuelRound(index + 1, new DuelQuestion(question))));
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

    // A player answers the question of the round that is running at now, at most once (P2).
    public void Answer(Guid playerId, IReadOnlyList<int> selected, DateTime now)
    {
        EnsureIsPlaying(playerId, now);
        var round = Outcome(now).CurrentRound
            ?? throw new DomainException("Ovo pitanje više ne prima odgovor.");

        round.Add(new DuelAnswer(playerId, selected, now, round.Question.IsCorrect(selected)));
    }

    // A surrender ends the duel at once as a loss of the player who surrendered (P7).
    public void Surrender(Guid playerId, DateTime now)
    {
        EnsureIsPlaying(playerId, now);

        SurrenderedBy = playerId;
        SurrenderedAt = now;
    }

    public bool IsExpired(DateTime now)
    {
        return Status == DuelStatus.Open && now - OpenedAt > TimeSpan.FromMinutes(JoinPeriodInMinutes);
    }

    // A duel in progress is finished once its last round has ended or a player has surrendered.
    public bool IsFinished(DateTime now)
    {
        return Outcome(now).IsFinished;
    }

    // A surrendered duel is finished from the surrender on, and the other player wins it (P7). Only the rounds
    // that ended before the surrender were played: the round running at the surrender and the later ones are not.
    public DuelOutcome Outcome(DateTime now)
    {
        if (SurrenderedAt is not DateTime surrenderedAt || now < surrenderedAt)
        {
            return OutcomeByTime(now);
        }

        var playedRounds = OutcomeByTime(surrenderedAt).RoundWinners;
        return new DuelOutcome(playedRounds, null, null, true, SurrenderedBy == CreatorId ? OpponentId : CreatorId);
    }

    // The first round starts when the duel starts, and every next one a pause after the previous one ended.
    private DuelOutcome OutcomeByTime(DateTime now)
    {
        var roundWinners = new List<Guid?>();
        // A duel has rounds only once it has started, so StartedAt is set whenever the loop runs.
        var start = StartedAt.GetValueOrDefault();
        foreach (var round in Rounds)
        {
            if (round.HasEnded(start, now))
            {
                roundWinners.Add(round.Winner());
                start = round.EndedAt(start).AddSeconds(PauseBetweenRoundsInSeconds);
                continue;
            }
            if (now < start)
            {
                return new DuelOutcome(roundWinners, null, null, false, null);
            }

            return new DuelOutcome(roundWinners, round, round.Deadline(start), false, null);
        }

        var isFinished = Status == DuelStatus.InProgress;
        return new DuelOutcome(roundWinners, null, null, isFinished, isFinished ? Winner(roundWinners) : null);
    }

    // The player with more won rounds wins the duel; with as many won rounds it is a draw (P6).
    private Guid? Winner(List<Guid?> roundWinners)
    {
        var creatorScore = roundWinners.Count(winner => winner == CreatorId);
        var opponentScore = roundWinners.Count(winner => winner == OpponentId);
        if (creatorScore == opponentScore)
        {
            return null;
        }

        return creatorScore > opponentScore ? CreatorId : OpponentId;
    }

    private void EnsureIsPlaying(Guid playerId, DateTime now)
    {
        if (playerId != CreatorId && playerId != OpponentId)
        {
            throw new DomainException("Niste učesnik ovog duela.");
        }
        if (Status != DuelStatus.InProgress || IsFinished(now))
        {
            throw new DomainException("Duel nije u toku.");
        }
    }
}
