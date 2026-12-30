using Games.Domain.Duels;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class DuelSeed
{
    // Opened when the seeds are first built, so it stays open (not expired) for Duel.JoinPeriodInMinutes of the test run.
    public static readonly Duel ExplorerOpenMonasteriesDuel;

    static DuelSeed()
    {
        var quiz = QuizSeed.PublishedMonasteriesQuiz;

        ExplorerOpenMonasteriesDuel = new DuelOpening().Open(quiz, WellKnownUsers.Explorer, quiz.Location, [], [],
            DateTime.UtcNow);
    }

    public static Duel[] All => [ExplorerOpenMonasteriesDuel];
}
