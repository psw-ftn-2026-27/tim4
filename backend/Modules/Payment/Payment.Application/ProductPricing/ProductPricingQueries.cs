using Payment.Application.Discounts;
using Payment.Application.Products;
using Payment.Contracts;
using Payment.Domain.Discounts;

namespace Payment.Application.ProductPricing;

public sealed class ProductPricingQueries
{
    private readonly IProductReadRepository _productReads;
    private readonly IProductRepository _products;
    private readonly IDiscountRepository _discounts;

    public ProductPricingQueries(IProductReadRepository productReads, IProductRepository products,
        IDiscountRepository discounts)
    {
        _productReads = productReads;
        _products = products;
        _discounts = discounts;
    }

    public Task<Dictionary<Guid, long?>> GetPricesByEntityIdsAsync(IReadOnlyCollection<Guid> entityIds) =>
        _productReads.GetPricesByEntityIdsAsync(entityIds);

    // The discount itself tells whether it is active and what it makes of the price, so the price shown
    // here is the one the cart charges.
    public async Task<Dictionary<Guid, PriceWithDiscount?>> GetPricesWithDiscountsByEntityIdsAsync(
        IReadOnlyCollection<Guid> entityIds)
    {
        var products = await _products.GetByEntityIdsAsync(entityIds);
        var discounts = await _discounts.GetByProductIdsAsync(products.Select(product => product.Id).ToList());
        var now = DateTime.UtcNow;
        var active = discounts.Where(discount => discount.StatusAt(now) == DiscountStatus.Active).ToList();

        var prices = entityIds.Distinct().ToDictionary(entityId => entityId, _ => (PriceWithDiscount?)null);
        foreach (var product in products)
        {
            var discount = active.FirstOrDefault(candidate => candidate.ProductIds.Contains(product.Id));
            prices[product.EntityId] = new PriceWithDiscount(product.Price,
                discount?.CalculateDiscountedPrice(product.Price) ?? product.Price, discount?.Percent);
        }

        return prices;
    }
}
