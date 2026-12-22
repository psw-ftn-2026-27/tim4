using Jobs.Domain.RecurringJobs;

namespace Jobs.Tests.Integration.Seeds;

internal static class RecurringJobSeed
{
    public static readonly RecurringJob DueHourly = new(
        "tests.hourly-check", TimeSpan.FromHours(1), new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));

    public static RecurringJob[] All => [DueHourly];
}
