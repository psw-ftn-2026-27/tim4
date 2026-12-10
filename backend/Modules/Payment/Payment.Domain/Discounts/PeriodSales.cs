namespace Payment.Domain.Discounts;

public sealed record PeriodSales(int SaleCount, int DayCount)
{
    public decimal AveragePerDay => (decimal)SaleCount / DayCount;
}
