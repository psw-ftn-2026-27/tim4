using Shared.Domain.Exceptions;

namespace Payment.Domain.Discounts;

public sealed record DiscountPeriod
{
    public const int MaxDays = 14;

    public DateOnly FirstDay { get; private init; }
    public DateOnly LastDay { get; private init; }
    public int DayCount => LastDay.DayNumber - FirstDay.DayNumber + 1;

    private DiscountPeriod() { }

    public DiscountPeriod(DateOnly firstDay, DateOnly lastDay)
    {
        if (lastDay < firstDay)
            throw new DomainException("Kraj popusta ne može biti pre početka.");
        if (lastDay.DayNumber - firstDay.DayNumber + 1 > MaxDays)
            throw new DomainException($"Popust može da traje najviše {MaxDays} dana.");

        FirstDay = firstDay;
        LastDay = lastDay;
    }

    public bool SharesDayWith(DiscountPeriod other) => FirstDay <= other.LastDay && other.FirstDay <= LastDay;

    // The same number of days, right before this period starts.
    public DiscountPeriod GetPreviousPeriod() => new(FirstDay.AddDays(-DayCount), FirstDay.AddDays(-1));
}
