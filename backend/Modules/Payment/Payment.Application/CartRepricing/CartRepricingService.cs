using Payment.Application.Discounts;
using Payment.Application.ShoppingCarts;

namespace Payment.Application.CartRepricing;

public sealed class CartRepricingService
{
    private readonly IDiscountRepository _discounts;
    private readonly IShoppingCartRepository _carts;
    private readonly IUnitOfWork _unitOfWork;

    public CartRepricingService(IDiscountRepository discounts, IShoppingCartRepository carts, IUnitOfWork unitOfWork)
    {
        _discounts = discounts;
        _carts = carts;
        _unitOfWork = unitOfWork;
    }

    // Started only by a job, so a discount that no longer exists is not an error: there is nothing to recalculate.
    public async Task RecalculateCartsAsync(Guid discountId)
    {
        var discount = await _discounts.GetByIdAsync(discountId);
        if (discount is null) return;

        var carts = await _carts.GetByProductIdsAsync(discount.ProductIds);
        // The discounts of every product in these carts, so recalculating one discount keeps the others.
        var productIds = carts.SelectMany(cart => cart.Items).Select(item => item.ProductId).Distinct().ToList();
        var discounts = await _discounts.GetByProductIdsAsync(productIds);
        var now = DateTime.UtcNow;
        foreach (var cart in carts) cart.UpdateDiscounts(discounts, now);
        await _unitOfWork.SaveChangesAsync();
    }
}
