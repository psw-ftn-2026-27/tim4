using Jobs.Domain.ScheduledJobs;
using Payment.Application.CartRepricing;

namespace Payment.Tests.Integration.Seeds;

internal static class ScheduledJobSeed
{
    public static readonly ScheduledJob ExplorerScheduledStart;
    public static readonly ScheduledJob ExplorerScheduledEnd;
    public static readonly ScheduledJob ExplorerActiveEnd;
    public static readonly ScheduledJob[] All;

    static ScheduledJobSeed()
    {
        ExplorerScheduledStart = new ScheduledJob(DiscountStartHandler.StartKind,
            DiscountSeed.ExplorerScheduled.Id.ToString(), string.Empty,
            DiscountSeed.ExplorerScheduled.Period.FirstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        ExplorerScheduledEnd = new ScheduledJob(DiscountEndHandler.EndKind,
            DiscountSeed.ExplorerScheduled.Id.ToString(), string.Empty,
            DiscountSeed.ExplorerScheduled.Period.LastDay.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        ExplorerActiveEnd = new ScheduledJob(DiscountEndHandler.EndKind,
            DiscountSeed.ExplorerActive.Id.ToString(), string.Empty,
            DiscountSeed.ExplorerActive.Period.LastDay.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        All = [ExplorerScheduledStart, ExplorerScheduledEnd, ExplorerActiveEnd];
    }
}
