using Jobs.Domain.ScheduledJobs;
using Payment.Application.CartRepricing;

namespace Payment.Tests.Integration.Seeds;

internal static class ScheduledJobSeed
{
    public static readonly ScheduledJob ExplorerScheduledStart;
    public static readonly ScheduledJob ExplorerScheduledEnd;
    public static readonly ScheduledJob ExplorerScheduledLaterStart;
    public static readonly ScheduledJob ExplorerScheduledLaterEnd;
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
        ExplorerScheduledLaterStart = new ScheduledJob(DiscountStartHandler.StartKind,
            DiscountSeed.ExplorerScheduledLater.Id.ToString(), string.Empty,
            DiscountSeed.ExplorerScheduledLater.Period.FirstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        ExplorerScheduledLaterEnd = new ScheduledJob(DiscountEndHandler.EndKind,
            DiscountSeed.ExplorerScheduledLater.Id.ToString(), string.Empty,
            DiscountSeed.ExplorerScheduledLater.Period.LastDay.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        ExplorerActiveEnd = new ScheduledJob(DiscountEndHandler.EndKind,
            DiscountSeed.ExplorerActive.Id.ToString(), string.Empty,
            DiscountSeed.ExplorerActive.Period.LastDay.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        All = [ExplorerScheduledStart, ExplorerScheduledEnd, ExplorerScheduledLaterStart, ExplorerScheduledLaterEnd,
            ExplorerActiveEnd];
    }
}
