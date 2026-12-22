using Payment.Application.Discounts;
using Payment.Application.Products;
using Payment.Application.Purchases;
using Payment.Domain.Discounts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Application.OwnerDiscounts;

public sealed class OwnerDiscountsQueries
{
    private readonly IDiscountReadRepository _discountReads;
    private readonly IProductReadRepository _productReads;
    private readonly IPurchaseReadRepository _purchaseReads;
    private readonly IDiscountRepository _discounts;
    private readonly IProductRepository _products;
    private readonly SalesComparing _salesComparing;

    public OwnerDiscountsQueries(IDiscountReadRepository discountReads, IProductReadRepository productReads,
        IPurchaseReadRepository purchaseReads, IDiscountRepository discounts, IProductRepository products,
        SalesComparing salesComparing)
    {
        _discountReads = discountReads;
        _productReads = productReads;
        _purchaseReads = purchaseReads;
        _discounts = discounts;
        _products = products;
        _salesComparing = salesComparing;
    }

    public Task<PageResult<OwnerDiscountDto>> GetMyDiscountsAsync(Guid ownerId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _discountReads.GetByOwnerAsync(ownerId, DateTime.UtcNow, page, pageSize);
    }

    public Task<List<OwnerProductDto>> GetMyDiscountableProductsAsync(Guid ownerId) =>
        _productReads.GetPaidByOwnerAsync(ownerId);

    public async Task<List<DiscountSuccessDto>> GetDiscountsSuccessAsync(Guid ownerId, List<Guid> discountIds)
    {
        var discounts = await _discounts.GetByIdsAsync(discountIds);
        if (discounts.Count == 0 || discounts.Count != discountIds.Distinct().Count())
            throw new NotFoundException("Popust ne postoji.");
        var now = DateTime.UtcNow;
        discounts.ForEach(discount => discount.EnsureCanBeReviewed(ownerId, now));

        // One read covers the periods of all the discounts; SalesComparing picks the days of each.
        var productIds = discounts.SelectMany(discount => discount.ProductIds).Distinct().ToList();
        var products = await _products.GetByIdsAsync(productIds);
        var saleTimes = await _purchaseReads.GetSaleTimesByProductIdsAsync(productIds,
            discounts.Min(discount => discount.GetOccupiedPeriod().GetPreviousPeriod().FirstDay),
            discounts.Max(discount => discount.GetOccupiedPeriod().LastDay));

        return discounts.Select(discount => new DiscountSuccessDto(discount.Id, products
                .Where(product => discount.ProductIds.Contains(product.Id))
                .OrderBy(product => product.Name).ThenBy(product => product.Id)
                .Select(product => ToDto(product.Id, product.Name,
                    _salesComparing.Compare(discount, product, saleTimes[product.Id])))
                .ToList()))
            .ToList();
    }

    private static ProductSuccessDto ToDto(Guid productId, string productName, SalesComparison comparison) =>
        new(productId, productName, ToDto(comparison.During),
            comparison.Before is null ? null : ToDto(comparison.Before), comparison.AverageChange);

    private static PeriodSalesDto ToDto(PeriodSales sales) =>
        new(sales.SaleCount, sales.DayCount, sales.AveragePerDay);
}
