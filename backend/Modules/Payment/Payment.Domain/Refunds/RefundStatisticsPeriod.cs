using Shared.Domain.Exceptions;

namespace Payment.Domain.Refunds;

public sealed record RefundStatisticsPeriod
{
    public DateTime FromUtc { get; }
    public DateTime UntilUtc { get; }

    public RefundStatisticsPeriod(DateOnly from, DateOnly to)
    {
        if (to < from || to.DayNumber - from.DayNumber >= 366 || to == DateOnly.MaxValue)
            throw new DomainException("Izaberite ispravan period od najviše 366 dana.");
        FromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        UntilUtc = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
    }
}
