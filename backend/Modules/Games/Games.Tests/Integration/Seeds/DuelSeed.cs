using Games.Domain.Duels;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class DuelSeed
{
    // Opened when the seeds are first built, so it stays open (not expired) for Duel.JoinPeriodInMinutes of the test run.
    public static readonly Duel ExplorerOpenMonasteriesDuel;
    // Played long before the test run, so every round has ended. The explorer won the first round as the only
    // correct answer and the second as the faster of two correct answers; nobody answered the last two, so the
    // explorer won 2 : 0 against the second explorer.
    public static readonly Duel ExplorerWonMonasteriesDuel;
    // The two players of the duel whose first round is running; they play in no other seeded duel.
    public static readonly Guid RunningDuelCreatorId = Guid.Parse("40000000-0000-0000-0000-000000000001");
    public static readonly Guid RunningDuelOpponentId = Guid.Parse("40000000-0000-0000-0000-000000000002");

    static DuelSeed()
    {
        var quiz = QuizSeed.PublishedMonasteriesQuiz;

        ExplorerOpenMonasteriesDuel = new DuelOpening().Open(quiz, WellKnownUsers.Explorer, quiz.Location, [], [],
            DateTime.UtcNow);

        var wonDuelStartedAt = new DateTime(2026, 12, 1, 10, 1, 0, DateTimeKind.Utc);
        ExplorerWonMonasteriesDuel = new DuelOpening().Open(quiz, WellKnownUsers.Explorer, quiz.Location, [], [],
            wonDuelStartedAt.AddMinutes(-1));
        new DuelOpening().JoinByCode(ExplorerWonMonasteriesDuel, quiz, WellKnownUsers.SecondExplorer, quiz.Location, [],
            wonDuelStartedAt);
        ExplorerWonMonasteriesDuel.Answer(WellKnownUsers.Explorer, [0], wonDuelStartedAt.AddSeconds(1));
        ExplorerWonMonasteriesDuel.Answer(WellKnownUsers.SecondExplorer, [1], wonDuelStartedAt.AddSeconds(2));
        ExplorerWonMonasteriesDuel.Answer(WellKnownUsers.Explorer, [0], wonDuelStartedAt.AddSeconds(6));
        ExplorerWonMonasteriesDuel.Answer(WellKnownUsers.SecondExplorer, [0], wonDuelStartedAt.AddSeconds(7));
    }

    public static Duel[] All => [ExplorerOpenMonasteriesDuel, ExplorerWonMonasteriesDuel, RunningMonasteriesDuel()];

    // Built again every time All is read, so at each reseed: its first round then runs for
    // Duel.RoundLengthInSeconds, long enough for one request. A new instance gets a new ID, so tests find it
    // by its players. The opponent has already answered the first round correctly; the creator has not.
    private static Duel RunningMonasteriesDuel()
    {
        var quiz = QuizSeed.PublishedMonasteriesQuiz;
        var now = DateTime.UtcNow;
        var duel = new DuelOpening().Open(quiz, RunningDuelCreatorId, quiz.Location, [], [], now);
        new DuelOpening().JoinByCode(duel, quiz, RunningDuelOpponentId, quiz.Location, [], now);
        duel.Answer(RunningDuelOpponentId, [0], now);
        return duel;
    }
}
