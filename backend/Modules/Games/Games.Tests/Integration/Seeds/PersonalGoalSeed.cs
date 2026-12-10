using Games.Domain.Experience;
using Games.Domain.PersonalGoals;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class PersonalGoalSeed
{
    public static readonly PersonalGoal ExplorerQuizGoal;
    public static readonly PersonalGoal ExplorerFulfilledLocationGoal;
    public static readonly PersonalGoal ExplorerOverdueLocationGoal;
    public static readonly PersonalGoal SecondExplorerTreasureGoal;

    static PersonalGoalSeed()
    {
        var start = new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);
        var future = new DateTime(2100, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var past = start.AddDays(1);

        ExplorerOverdueLocationGoal = PersonalGoal.Create(WellKnownUsers.Explorer, GoalType.LocationChallenges, 3,
            past, start, []);
        ExplorerQuizGoal = PersonalGoal.Create(WellKnownUsers.Explorer, GoalType.Quizzes, 1,
            future, start.AddHours(1), [ExplorerOverdueLocationGoal]);
        ExplorerFulfilledLocationGoal = PersonalGoal.Create(WellKnownUsers.Explorer, GoalType.LocationChallenges, 1,
            future, start.AddHours(1), [ExplorerOverdueLocationGoal, ExplorerQuizGoal]);
        ExplorerFulfilledLocationGoal.RecordActivity(new EarnedXp(WellKnownUsers.Explorer, XpSource.Location,
            Guid.NewGuid(), 20, start.AddHours(2)));
        SecondExplorerTreasureGoal = PersonalGoal.Create(WellKnownUsers.SecondExplorer, GoalType.TreasureHunts, 1,
            future, start, []);
    }

    public static PersonalGoal[] All =>
        [ExplorerQuizGoal, ExplorerFulfilledLocationGoal, ExplorerOverdueLocationGoal, SecondExplorerTreasureGoal];
}
