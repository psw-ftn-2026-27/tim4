using Payment.Domain.Discounts;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PriceAlertLists;

public sealed class PriceAlertSetting
{
    // A product that is not offered has no Product in Payment, so it arrives here as null.
    public PriceAlert SetAlert(PriceAlertList list, Product? product, Discount? activeDiscount, bool ownsProduct,
        long targetPrice, DateTime now)
    {
        var reason = UnavailableReason(list.BuyerId, product, ownsProduct);
        if (reason is not null) throw new DomainException(reason);

        return list.SetAlert(product!.Id, targetPrice, CalculateEffectivePrice(product, activeDiscount), now);
    }

    // The reason a buyer cannot watch the product's price, or null when they can.
    public string? UnavailableReason(Guid buyerId, Product? product, bool ownsProduct)
    {
        if (product is null) return "Proizvod nije u ponudi.";
        if (product.OwnerId == buyerId) return "Ne možete da pratite cenu sopstvenog proizvoda.";
        return ownsProduct ? "Već posedujete ovaj proizvod." : null;
    }

    // The current price is the regular price less the active discount, without a coupon or a gift card.
    public long CalculateEffectivePrice(Product product, Discount? activeDiscount) =>
        activeDiscount?.CalculateDiscountedPrice(product.Price) ?? product.Price;

    public Discount? FindActiveDiscount(Product product, IReadOnlyCollection<Discount> discounts, DateTime now) =>
        discounts.FirstOrDefault(discount => discount.ProductIds.Contains(product.Id)
            && discount.StatusAt(now) == DiscountStatus.Active);
}
