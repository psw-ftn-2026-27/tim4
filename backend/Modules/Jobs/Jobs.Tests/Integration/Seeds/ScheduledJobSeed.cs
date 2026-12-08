using Jobs.Application.JobPreview;
using Jobs.Domain.ScheduledJobs;

namespace Jobs.Tests.Integration.Seeds;

internal static class ScheduledJobSeed
{
    public static readonly ScheduledJob DueProbe = new(
        ProbeJobHandler.ProbeKind, "due-probe", "{\"shouldFail\":false}",
        new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly ScheduledJob InterruptedProbe = new(
        ProbeJobHandler.ProbeKind, "interrupted-probe", "{\"shouldFail\":false}",
        new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));

    static ScheduledJobSeed()
    {
        InterruptedProbe.Start(new DateTime(2026, 1, 1, 12, 0, 5, DateTimeKind.Utc));
    }

    public static ScheduledJob[] All => [DueProbe, InterruptedProbe];
}
