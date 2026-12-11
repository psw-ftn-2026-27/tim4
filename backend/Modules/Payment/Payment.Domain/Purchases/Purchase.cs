using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.ShoppingCarts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Purchases;

public sealed class Purchase : AggregateRoot
{
    private readonly List<PurchaseItem> _items = [];
    public Guid UserId { get; private set; }
    public Guid CheckoutId { get; private set; }
    public DateTime PurchasedAt { get; private set; }
    public AppliedCoupon? AppliedCoupon { get; private set; }
    public AppliedGiftCard? AppliedGiftCard { get; private set; }
    public long GiftCardDiscount { get; private set; }
    public IReadOnlyList<PurchaseItem> Items => _items.AsReadOnly();
    public long Total => _items.Sum(item => item.Price);

    private Purchase() { }

    public PurchaseItem GetRefundableItem(Guid buyerId, Guid itemId, DateTime now)
    {
        if (buyerId != UserId)
            throw new NotFoundException("Kupovina ne postoji.");
        var item = _items.SingleOrDefault(item => item.Id == itemId)
            ?? throw new NotFoundException("Kupljena stavka ne postoji.");
        if (now < PurchasedAt || now > PurchasedAt.AddDays(7))
            throw new DomainException("Rok od sedam dana za podnosenje zahteva je istekao.");
        if (item.Refunded) throw new DomainException("Stavka je vec refundirana.");
        if (item.Price == 0)
            throw new DomainException("Za stavku bez placenih EC nije moguc povracaj.");
        return item;
    }

    public PurchaseItem GetItemForRefund(Guid buyerId, Guid itemId)
    {
        if (buyerId != UserId) throw new DomainException("Zahtev ne pripada kupcu ove kupovine.");
        var item = _items.SingleOrDefault(item => item.Id == itemId)
            ?? throw new NotFoundException("Kupljena stavka ne postoji.");
        if (item.Refunded || item.Price <= 0)
            throw new DomainException("Stavka je vec refundirana ili nema placene EC.");
        return item;
    }

    public void RefundItem(Guid buyerId, Guid itemId) => GetItemForRefund(buyerId, itemId).MarkRefunded();

    internal Purchase(Guid userId, Guid checkoutId, IReadOnlyCollection<OrderItem> items,
        AppliedCoupon? appliedCoupon, AppliedGiftCard? appliedGiftCard, long giftCardDiscount, DateTime purchasedAt)
        : base(Guid.NewGuid())
    {
        if (userId == Guid.Empty || checkoutId == Guid.Empty || items.Count == 0)
            throw new DomainException("Kupovina mora da ima kupca i najmanje jednu stavku za plaćanje.");
        if (giftCardDiscount < 0 || (appliedGiftCard is null && giftCardDiscount != 0))
            throw new DomainException("Umanjenje poklon karticom mora da pripada primenjenoj kartici.");
        UserId = userId;
        CheckoutId = checkoutId;
        PurchasedAt = purchasedAt;
        AppliedCoupon = appliedCoupon is null ? null : appliedCoupon with { };
        AppliedGiftCard = appliedGiftCard is null ? null : appliedGiftCard with { };
        GiftCardDiscount = giftCardDiscount;
        // Every item keeps the price paid from the wallet: the coupon discount goes to its product, and the gift
        // card discount covers the items in order until it is spent.
        var giftCardLeft = giftCardDiscount;
        foreach (var item in items)
        {
            var price = item.ProductId == appliedCoupon?.ProductId ? item.Price - appliedCoupon.Discount : item.Price;
            var coveredByGiftCard = Math.Min(giftCardLeft, price);
            giftCardLeft -= coveredByGiftCard;
            _items.Add(new PurchaseItem(userId, item, price - coveredByGiftCard));
        }
    }
}
