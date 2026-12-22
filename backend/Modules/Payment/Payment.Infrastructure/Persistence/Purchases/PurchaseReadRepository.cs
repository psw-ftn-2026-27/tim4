using Microsoft.EntityFrameworkCore;
using Payment.Application.Purchases;
using Payment.Application.CartCheckout;

namespace Payment.Infrastructure.Persistence.Purchases;

internal sealed class PurchaseReadRepository : IPurchaseReadRepository
{
    private readonly PaymentDbContext _context;
    public PurchaseReadRepository(PaymentDbContext context) { _context = context; }

    public Task<bool> HasPurchasedAsync(Guid userId, Guid entityId) => _context.Purchases
        .AnyAsync(purchase => purchase.UserId == userId && purchase.Items.Any(item => item.EntityId == entityId && !item.Refunded));

    public Task<List<Guid>> GetPurchasedEntityIdsAsync(Guid userId) => _context.Purchases
        .Where(purchase => purchase.UserId == userId)
        .SelectMany(purchase => purchase.Items)
        .Where(item => !item.Refunded)
        .Select(item => item.EntityId)
        .OrderBy(entityId => entityId)
        .ToListAsync();

    public async Task<Dictionary<Guid, List<DateTime>>> GetSaleTimesByProductIdsAsync(
        IReadOnlyCollection<Guid> productIds, DateOnly firstDay, DateOnly lastDay)
    {
        var from = firstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var until = lastDay.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var sales = await _context.Purchases
            .Where(purchase => purchase.PurchasedAt >= from && purchase.PurchasedAt < until)
            .SelectMany(purchase => purchase.Items, (purchase, item) => new { item.ProductId, purchase.PurchasedAt })
            .Where(sale => productIds.Contains(sale.ProductId))
            .ToListAsync();

        return productIds.ToDictionary(productId => productId, productId => sales
            .Where(sale => sale.ProductId == productId).Select(sale => sale.PurchasedAt).ToList());
    }

    public Task<CompletedPurchaseDto?> GetCompletedAsync(Guid userId, Guid purchaseId) => _context.Purchases
        .Where(purchase => purchase.Id == purchaseId && purchase.UserId == userId)
        .Select(purchase => new CompletedPurchaseDto(purchase.Id, purchase.PurchasedAt,
            purchase.Items.OrderBy(item => item.Id).Select(item => new PurchasedItemDto(
                item.Id, item.ProductId, item.EntityId, item.Name, item.Price)).ToList(),
            purchase.Items.Sum(item => item.Price),
            purchase.AppliedCoupon == null ? null : new PurchaseCouponDto(purchase.AppliedCoupon.Code,
                purchase.AppliedCoupon.ProductId, purchase.AppliedCoupon.DiscountPercent,
                purchase.AppliedCoupon.Discount),
            purchase.AppliedGiftCard == null ? null : new PurchaseGiftCardDto(purchase.AppliedGiftCard.GiftCardId,
                purchase.AppliedGiftCard.Amount, purchase.GiftCardDiscount))).SingleOrDefaultAsync();
}
