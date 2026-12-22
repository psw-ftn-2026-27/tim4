namespace Payment.Domain.Discounts;

// Before is empty when the product was not on sale before the discount, so there is nothing to compare with.
public sealed record SalesComparison(PeriodSales During, PeriodSales? Before)
{
    public decimal? AverageChange => During.AveragePerDay - Before?.AveragePerDay;
}
