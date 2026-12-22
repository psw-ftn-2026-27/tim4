namespace Jobs.Tests.Integration.Seeds;

internal static class JobsSeed
{
    public static object[] All => [.. ScheduledJobSeed.All, .. RecurringJobSeed.All];
}
