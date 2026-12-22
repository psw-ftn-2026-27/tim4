namespace Payment.Application.OwnerDiscounts;

public sealed record DiscountSuccessDto(Guid DiscountId, List<ProductSuccessDto> Products);

public sealed record ProductSuccessDto(Guid ProductId, string ProductName, PeriodSalesDto During,
    PeriodSalesDto? Before, decimal? AverageChange);

public sealed record PeriodSalesDto(int SaleCount, int DayCount, decimal AveragePerDay);
