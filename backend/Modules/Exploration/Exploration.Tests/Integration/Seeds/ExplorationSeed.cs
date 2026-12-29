namespace Exploration.Tests.Integration.Seeds;

internal static class ExplorationSeed
{
    public static object[] All => [.. TourSeed.All, .. TourPreferenceSeed.All, .. TourExecutionSeed.All, .. KeyPointNarrationSeed.All, .. LocationSearchRecordSeed.All];
}
