using Games.Domain.Experience;
using Games.Domain.LocationChallenges;
using Games.Domain.TreasureHunts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHuntAttempts;

public sealed class TreasureHuntAttempt : AggregateRoot
{
    private const double DiscoveryDistanceInMeters = 20;

    private readonly List<HuntAnswer> _quizAnswers = [];
    private Guid[] _foundPointIds = [];

    public Guid HuntId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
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
        CurrentOrder = TreasureHunt.QuizOrderNumber;
    }

    // The answers of one round of the quiz. After the last question the quiz is solved with at least half
    // of the answers correct, and the answers are cleared for the next challenge. A failed round keeps its
    // answers, so its score stays visible, until the first answer of the next round clears them.
    public void AnswerQuestion(TreasureHunt hunt, Guid questionId, IReadOnlyList<int> selectedOptions)
    {
        EnsureInProgress(hunt);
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
        EnsureInProgress(hunt);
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

        _foundPointIds = [];
        if (challenge.OrderNumber != hunt.LocationChallenges.Max(item => item.OrderNumber))
        {
            CurrentOrder++;
            return null;
        }

        CompletedAt = now;
        return new EarnedXp(UserId, XpSource.TreasureHunt, HuntId, hunt.XpReward, now);
    }

    // A challenge is unlocked once every challenge before it is solved. So a challenge is solved
    // exactly when the order after it is unlocked, and the last one when the attempt is completed.
    public bool IsUnlocked(int order)
    {
        return CompletedAt.HasValue || order <= CurrentOrder;
    }

    public TimeSpan? Duration()
    {
        return CompletedAt - StartedAt;
    }

    public bool IsInProgress()
    {
        return CompletedAt is null;
    }

    private void EnsureInProgress(TreasureHunt hunt)
    {
        if (hunt.Id != HuntId)
        {
            throw new DomainException("Pokušaj ne pripada ovoj potrazi.");
        }
        if (!IsInProgress())
        {
            throw new DomainException("Ova potraga je već završena.");
        }
    }
}
