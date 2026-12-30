using Games.Domain.Districts;
using Games.Domain.LocationChallenges;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class DistrictSeed
{
    public static readonly District Riverside;
    public static readonly DateOnly HistoricalDay = new(2025, 10, 22);

    static DistrictSeed()
    {
        var locations = new Dictionary<Guid, ChallengeLocation>
        {
            [LocationChallengeSeed.SinglePointChallenge.Id] = new(45.25, 19.85),
            [LocationChallengeSeed.ParkChallenge.Id] = new(45.18, 19.84),
            [LocationChallengeSeed.BridgeChallenge.Id] = new(45.19, 19.84),
            [SocialChallengeSeed.PublishedAllDay.Id] = new(45.2671, 19.8335),
            [QuizSeed.PublishedMonasteriesQuiz.Id] = new(45.1453, 19.8125)
        };
        Riverside = new District("Dunavska obala", "Izazovi na obali.",
            [new(45.14, 19.80), new(45.14, 19.86), new(45.27, 19.86), new(45.27, 19.80)],
            locations.Keys.ToList(), locations);
        var historicalStart = DistrictCalendar.StartOfDay(HistoricalDay);
        var recentStart = DistrictCalendar.StartOfDay(DistrictCalendar.Day(DateTime.UtcNow));
        Riverside.RecordCompletion(WellKnownUsers.SecondExplorer, LocationChallengeSeed.ParkChallenge.Id, historicalStart);
        Riverside.ExpireDefense(DistrictCalendar.StartOfDay(HistoricalDay.AddDays(2)));
        Riverside.RecordCompletion(WellKnownUsers.Explorer, LocationChallengeSeed.BridgeChallenge.Id, recentStart);
    }

    public static District[] All => [Riverside];
}
