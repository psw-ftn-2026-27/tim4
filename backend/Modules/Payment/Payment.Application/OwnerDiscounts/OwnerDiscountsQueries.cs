using Payment.Application.Discounts;
using Payment.Application.Products;
using Shared.Domain;

namespace Payment.Application.OwnerDiscounts;

public sealed class OwnerDiscountsQueries
{
    private readonly IDiscountReadRepository _discounts;
    private readonly IProductReadRepository _products;

    public OwnerDiscountsQueries(IDiscountReadRepository discounts, IProductReadRepository products)
    {
        _discounts = discounts;
        _products = products;
    }

    public Task<PageResult<OwnerDiscountDto>> GetMyDiscountsAsync(Guid ownerId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _discounts.GetByOwnerAsync(ownerId, DateTime.UtcNow, page, pageSize);
    }

    public Task<List<OwnerProductDto>> GetMyDiscountableProductsAsync(Guid ownerId) =>
        _products.GetPaidByOwnerAsync(ownerId);
}
