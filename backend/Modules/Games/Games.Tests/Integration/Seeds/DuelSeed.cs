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
    // Opened by the second explorer and joined by the explorer, long before the test run. The second explorer won
    // the first round as the faster of two correct answers and surrendered in the second, so the explorer won it
    // with one played round.
    public static readonly Duel SecondExplorerSurrenderedMonasteriesDuel;
    // Played long before the test run between the second explorer and an outsider, who plays in no other seeded
    // duel. The second explorer won the first round as the only one to answer; nobody answered the others.
    public static readonly Duel SecondExplorerWonAgainstOutsiderDuel;
    public static readonly Guid OutsiderId = Guid.Parse("40000000-0000-0000-0000-000000000003");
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

        var surrenderedDuelStartedAt = new DateTime(2026, 12, 2, 10, 1, 0, DateTimeKind.Utc);
        SecondExplorerSurrenderedMonasteriesDuel = new DuelOpening().Open(quiz, WellKnownUsers.SecondExplorer,
            quiz.Location, [], [], surrenderedDuelStartedAt.AddMinutes(-1));
        new DuelOpening().JoinByCode(SecondExplorerSurrenderedMonasteriesDuel, quiz, WellKnownUsers.Explorer,
            quiz.Location, [], surrenderedDuelStartedAt);
        SecondExplorerSurrenderedMonasteriesDuel.Answer(WellKnownUsers.SecondExplorer, [0],
            surrenderedDuelStartedAt.AddSeconds(1));
        SecondExplorerSurrenderedMonasteriesDuel.Answer(WellKnownUsers.Explorer, [0],
            surrenderedDuelStartedAt.AddSeconds(3));
        SecondExplorerSurrenderedMonasteriesDuel.Surrender(WellKnownUsers.SecondExplorer,
            surrenderedDuelStartedAt.AddSeconds(8));

        var outsiderDuelStartedAt = new DateTime(2026, 12, 3, 10, 1, 0, DateTimeKind.Utc);
        SecondExplorerWonAgainstOutsiderDuel = new DuelOpening().Open(quiz, WellKnownUsers.SecondExplorer,
            quiz.Location, [], [], outsiderDuelStartedAt.AddMinutes(-1));
        new DuelOpening().JoinByCode(SecondExplorerWonAgainstOutsiderDuel, quiz, OutsiderId, quiz.Location, [],
            outsiderDuelStartedAt);
        SecondExplorerWonAgainstOutsiderDuel.Answer(WellKnownUsers.SecondExplorer, [0],
            outsiderDuelStartedAt.AddSeconds(1));
    }

    public static Duel[] All =>
    [
        ExplorerOpenMonasteriesDuel, ExplorerWonMonasteriesDuel, SecondExplorerSurrenderedMonasteriesDuel,
        SecondExplorerWonAgainstOutsiderDuel, RunningMonasteriesDuel()
    ];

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
