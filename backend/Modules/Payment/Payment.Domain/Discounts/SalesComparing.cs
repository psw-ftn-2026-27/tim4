using Payment.Domain.Products;

namespace Payment.Domain.Discounts;

public sealed class SalesComparing
{
    public SalesComparison Compare(Discount discount, Product product, IReadOnlyCollection<DateTime> saleTimes)
    {
        var period = discount.GetOccupiedPeriod();
        return new SalesComparison(
            CountSales(saleTimes, period.FirstDay, period.LastDay),
            CountSalesBefore(period, product, saleTimes));
    }

    private static PeriodSales? CountSalesBefore(DiscountPeriod period, Product product,
        IReadOnlyCollection<DateTime> saleTimes)
    {
        // A product without the day it was first offered counts as always on sale.
        var previous = period.GetPreviousPeriod();
        var firstDay = product.OfferedSince > previous.FirstDay ? product.OfferedSince.Value : previous.FirstDay;

        return firstDay <= previous.LastDay ? CountSales(saleTimes, firstDay, previous.LastDay) : null;
    }

    private static PeriodSales CountSales(IReadOnlyCollection<DateTime> saleTimes, DateOnly firstDay, DateOnly lastDay)
    {
        var saleCount = saleTimes.Select(DateOnly.FromDateTime).Count(day => day >= firstDay && day <= lastDay);
        return new PeriodSales(saleCount, lastDay.DayNumber - firstDay.DayNumber + 1);
    }
}
