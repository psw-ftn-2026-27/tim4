using Games.Domain.Experience;
using Games.Domain.LocationChallenges;
using Games.Domain.TreasureHunts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHuntAttempts;

public sealed class TreasureHuntAttempt : AggregateRoot
{
    private const double DiscoveryDistanceInMeters = 20;
    private static readonly TimeSpan TimeForNextChallenge = TimeSpan.FromHours(24);

    private readonly List<HuntAnswer> _quizAnswers = [];
    private Guid[] _foundPointIds = [];

    public Guid HuntId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public TreasureHuntAttemptStatus Status { get; private set; }
    // The moment by which the next challenge must be solved (P1); it moves with every solved challenge (P2).
    public DateTime Deadline { get; private set; }
    public int CurrentOrder { get; private set; }
    public IReadOnlyList<HuntAnswer> QuizAnswers => _quizAnswers.AsReadOnly();
    public IReadOnlyList<Guid> FoundPointIds => Array.AsReadOnly(_foundPointIds);

    private TreasureHuntAttempt() { }

    internal TreasureHuntAttempt(Guid huntId, Guid userId, DateTime startedAt)
        : base(Guid.NewGuid())
    {
        HuntId = huntId;
        UserId = userId;
        StartedAt = startedAt;
        Status = TreasureHuntAttemptStatus.InProgress;
        Deadline = startedAt + TimeForNextChallenge;
        CurrentOrder = TreasureHunt.QuizOrderNumber;
    }

    // The answers of one round of the quiz. After the last question the quiz is solved with at least half
    // of the answers correct, and the answers are cleared for the next challenge. A failed round keeps its
    // answers, so its score stays visible, until the first answer of the next round clears them.
    // An attempt whose deadline has passed accepts nothing, even before the job abandons it (P5).
    public void AnswerQuestion(TreasureHunt hunt, Guid questionId, IReadOnlyList<int> selectedOptions, DateTime now)
    {
        EnsureCanPlay(hunt, now);
        if (CurrentOrder != TreasureHunt.QuizOrderNumber)
        {
            throw new DomainException("Kviz ove potrage je već rešen.");
        }
        if (IsQuizRoundFailed(hunt))
        {
            _quizAnswers.Clear();
        }

        var questions = hunt.Quiz.Questions;
        var nextQuestion = questions[_quizAnswers.Count];
        if (nextQuestion.Id != questionId)
        {
            throw new DomainException("Na pitanja kviza potrage odgovara se redom.");
        }

        _quizAnswers.Add(new HuntAnswer(questionId, nextQuestion.IsAnsweredCorrectly(selectedOptions)));
        if (_quizAnswers.Count < questions.Count)
        {
            return;
        }

        if (CorrectQuizAnswerCount() * 2 >= questions.Count)
        {
            _quizAnswers.Clear();
            CurrentOrder++;
            Deadline = now + TimeForNextChallenge;
        }
    }

    // A round is failed when every question of the quiz is answered and the quiz is still the current challenge.
    public bool IsQuizRoundFailed(TreasureHunt hunt)
    {
        return CurrentOrder == TreasureHunt.QuizOrderNumber && _quizAnswers.Count == hunt.Quiz.Questions.Count;
    }

    public int CorrectQuizAnswerCount()
    {
        return _quizAnswers.Count(answer => answer.IsCorrect);
    }

    // The hunt's state is not checked, so an attempt started before the hunt was retired can be completed.
    public EarnedXp? CheckLocation(TreasureHunt hunt, Guid pointId, ChallengeLocation position, DateTime now)
    {
        EnsureCanPlay(hunt, now);
        var challenge = hunt.LocationChallenges
            .SingleOrDefault(item => item.HiddenLocations.Any(point => point.PointId == pointId))
            ?? throw new NotFoundException("Skrivena tačka nije pronađena.");
        if (challenge.OrderNumber != CurrentOrder)
        {
            throw new DomainException("Tačka ne pripada tekućem izazovu potrage.");
        }
        if (_foundPointIds.Contains(pointId))
        {
            return null;
        }

        var point = challenge.HiddenLocations.Single(item => item.PointId == pointId);
        if (point.Location().DistanceTo(position) > DiscoveryDistanceInMeters)
        {
            throw new DomainException("Niste dovoljno blizu skrivene tačke.");
        }

        _foundPointIds = [.. _foundPointIds, pointId];
        if (_foundPointIds.Length != challenge.HiddenLocations.Count)
        {
            return null;
        }

        // The deadline is for the next challenge, so the last one completes the attempt without moving it.
        _foundPointIds = [];
        if (challenge.OrderNumber != hunt.LocationChallenges.Max(item => item.OrderNumber))
        {
            CurrentOrder++;
            Deadline = now + TimeForNextChallenge;
            return null;
        }

        Status = TreasureHuntAttemptStatus.Completed;
        CompletedAt = now;
        return new EarnedXp(UserId, XpSource.TreasureHunt, HuntId, hunt.XpReward, now);
    }

    public void Abandon()
    {
        if (!IsInProgress())
        {
            throw new DomainException("Možete napustiti samo potragu koja je u toku.");
        }

        Status = TreasureHuntAttemptStatus.Abandoned;
    }

    // Called by the deadline job. A job may arrive late, again, or after the deadline was moved, so it
    // abandons only an attempt that is still in progress and whose deadline has passed, and otherwise does nothing.
    public void AbandonIfOverdue(DateTime now)
    {
        if (IsInProgress() && IsOverdue(now))
        {
            Status = TreasureHuntAttemptStatus.Abandoned;
        }
    }

    // A challenge is unlocked once every challenge before it is solved. So a challenge is solved
    // exactly when the order after it is unlocked, and the last one when the attempt is completed.
    public bool IsUnlocked(int order)
    {
        return Status == TreasureHuntAttemptStatus.Completed || order <= CurrentOrder;
    }

    public TimeSpan? Duration()
    {
        return CompletedAt - StartedAt;
    }

    public bool IsInProgress()
    {
        return Status == TreasureHuntAttemptStatus.InProgress;
    }

    public bool IsCompleted()
    {
        return Status == TreasureHuntAttemptStatus.Completed;
    }

    private bool IsOverdue(DateTime now)
    {
        return now >= Deadline;
    }

    private void EnsureCanPlay(TreasureHunt hunt, DateTime now)
    {
        if (hunt.Id != HuntId)
        {
            throw new DomainException("Pokušaj ne pripada ovoj potrazi.");
        }
        if (!IsInProgress())
        {
            throw new DomainException("Ova potraga nije u toku.");
        }
        if (IsOverdue(now))
        {
            throw new DomainException("Rok za sledeći izazov je istekao, pa je potraga napuštena.");
        }
    }
}
