using Jobs.Application.JobPreview;
using Jobs.Domain.ScheduledJobs;

namespace Jobs.Tests.Integration.Seeds;

internal static class ScheduledJobSeed
{
    public static readonly ScheduledJob DueProbe = new(
        ProbeJobHandler.ProbeKind, "due-probe", "{\"shouldFail\":false}",
        new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly ScheduledJob DueFailingProbe = new(
        ProbeJobHandler.ProbeKind, "due-failing-probe", "{\"shouldFail\":true}",
        new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly ScheduledJob FutureProbe = new(
        ProbeJobHandler.ProbeKind, "future-probe", "{\"shouldFail\":false}",
        new DateTime(2027, 3, 1, 18, 0, 0, DateTimeKind.Utc));

    public static readonly ScheduledJob CancelledProbe = new(
        ProbeJobHandler.ProbeKind, "cancelled-probe", "{\"shouldFail\":false}",
        new DateTime(2027, 3, 1, 18, 0, 0, DateTimeKind.Utc));

    public static readonly ScheduledJob InterruptedProbe = new(
        ProbeJobHandler.ProbeKind, "interrupted-probe", "{\"shouldFail\":false}",
        new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly ScheduledJob FailedReminder = new(
        "tests.failed-reminder", "failed-reminder", string.Empty,
        new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));

    static ScheduledJobSeed()
    {
        CancelledProbe.Cancel();
        InterruptedProbe.Start(new DateTime(2026, 1, 1, 12, 0, 5, DateTimeKind.Utc));
        FailedReminder.Start(new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));
        FailedReminder.Fail("Mail server nije dostupan.", new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));
        FailedReminder.Start(new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc));
        FailedReminder.Fail("Mail server i dalje nije dostupan.", new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc));
        FailedReminder.Start(new DateTime(2026, 1, 1, 12, 3, 0, DateTimeKind.Utc));
        FailedReminder.Fail("Mail server odbija vezu.", new DateTime(2026, 1, 1, 12, 3, 0, DateTimeKind.Utc));
    }

    public static ScheduledJob[] All =>
        [DueProbe, DueFailingProbe, FutureProbe, CancelledProbe, InterruptedProbe, FailedReminder];
}
