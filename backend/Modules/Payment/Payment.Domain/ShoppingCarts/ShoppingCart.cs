using Payment.Domain.Coupons;
using Payment.Domain.Discounts;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.ShoppingCarts;

public sealed class ShoppingCart : AggregateRoot
{
    private readonly List<OrderItem> _items = [];
    public Guid UserId { get; private set; }
    public Guid Version { get; private set; }
    public Guid? CheckoutId { get; private set; }
    public AppliedCoupon? AppliedCoupon { get; private set; }
    public AppliedGiftCard? AppliedGiftCard { get; private set; }
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();
    public long Total => _items.Sum(item => item.Price);
    public long TotalAfterCoupon => Total - (AppliedCoupon?.Discount ?? 0);
    public long GiftCardDiscount => AppliedGiftCard?.DiscountOn(TotalAfterCoupon) ?? 0;
    public long TotalToPay => TotalAfterCoupon - GiftCardDiscount;

    private ShoppingCart() { }

    public ShoppingCart(Guid userId) : base(Guid.NewGuid())
    {
        if (userId == Guid.Empty) throw new DomainException("Korpa mora da ima vlasnika.");
        UserId = userId;
        Version = Guid.NewGuid();
    }

    public void Add(Product product, IReadOnlyCollection<Discount> discounts, DateTime now)
    {
        if (product.OwnerId == UserId)
            throw new DomainException("Ne možeš da kupiš sopstveni proizvod.");
        if (_items.Any(item => item.ProductId == product.Id))
            throw new DomainException("Proizvod je već u korpi.");
        var item = CreateItem(product, discounts, now);
        EnsureTotalWithinRange(_items.Append(item));
        _items.Add(item);
        InvalidateCheckout();
    }

    public void Remove(Guid itemId)
    {
        var item = _items.SingleOrDefault(item => item.Id == itemId)
            ?? throw new NotFoundException("Stavka korpe ne postoji.");
        _items.Remove(item);
        InvalidateCheckout();
    }

    public Guid PrepareCheckout(IReadOnlyCollection<Product> products, IReadOnlyCollection<Discount> discounts,
        DateTime now)
    {
        if (_items.Count == 0) throw new DomainException("Nije moguće kupiti praznu korpu.");
        var refreshed = _items.Select(item => products.SingleOrDefault(product => product.Id == item.ProductId)
            ?? throw new NotFoundException("Proizvod u korpi više ne postoji."))
            .Select(product => CreateItem(product, discounts, now)).ToList();
        EnsureTotalWithinRange(refreshed);
        _items.Clear();
        _items.AddRange(refreshed);
        CheckoutId = Guid.NewGuid();
        AppliedCoupon = null;
        AppliedGiftCard = null;
        Version = Guid.NewGuid();
        return CheckoutId.Value;
    }

    // The prepared checkout stays: a buyer who saw the old price is stopped by EnsureTotalToPay.
    // Returns the items whose price dropped in this call, so repeating it with the same discounts returns none.
    public IReadOnlyList<OrderItem> UpdateDiscounts(IReadOnlyCollection<Discount> discounts, DateTime now)
    {
        var previousPrices = _items.Select(item => item.Price).ToList();
        foreach (var item in _items) item.UpdateDiscount(FindActiveDiscount(item.ProductId, discounts, now));
        var cheaperItems = _items.Where((item, index) => item.Price < previousPrices[index]).ToList();
        if (_items.Select(item => item.Price).SequenceEqual(previousPrices)) return cheaperItems;
        if (AppliedCoupon is not null)
        {
            var couponItem = _items.Single(item => item.ProductId == AppliedCoupon.ProductId);
            AppliedCoupon = AppliedCoupon.RecalculateFor(couponItem.Price);
        }
        Version = Guid.NewGuid();
        return cheaperItems;
    }

    internal void ApplyCoupon(Guid checkoutId, AppliedCoupon appliedCoupon)
    {
        EnsureCheckout(checkoutId);
        AppliedCoupon = appliedCoupon;
        Version = Guid.NewGuid();
    }

    public void RemoveCoupon(Guid checkoutId)
    {
        EnsureCheckout(checkoutId);
        AppliedCoupon = null;
        Version = Guid.NewGuid();
    }

    internal void ApplyGiftCard(Guid checkoutId, AppliedGiftCard appliedGiftCard)
    {
        EnsureCheckout(checkoutId);
        AppliedGiftCard = appliedGiftCard;
        Version = Guid.NewGuid();
    }

    public void RemoveGiftCard(Guid checkoutId)
    {
        EnsureCheckout(checkoutId);
        AppliedGiftCard = null;
        Version = Guid.NewGuid();
    }

    public void EnsureTotalToPay(long seenTotal)
    {
        if (seenTotal != TotalToPay)
            throw new DomainException("Cena za plaćanje se promenila. Proverite novu cenu.");
    }

    public void EnsureCheckout(Guid checkoutId)
    {
        if (CheckoutId is null || CheckoutId != checkoutId || _items.Count == 0)
            throw new DomainException("Korpa je izmenjena. Ponovo pređi na plaćanje.");
    }

    public void CompleteCheckout(Guid checkoutId)
    {
        EnsureCheckout(checkoutId);
        _items.Clear();
        InvalidateCheckout();
    }

    private void InvalidateCheckout()
    {
        CheckoutId = null;
        AppliedCoupon = null;
        AppliedGiftCard = null;
        Version = Guid.NewGuid();
    }

    private static OrderItem CreateItem(Product product, IReadOnlyCollection<Discount> discounts, DateTime now)
    {
        var item = new OrderItem(product.Id, product.EntityId, product.OwnerId, product.Name, product.Price);
        item.UpdateDiscount(FindActiveDiscount(product.Id, discounts, now));
        return item;
    }

    private static Discount? FindActiveDiscount(Guid productId, IReadOnlyCollection<Discount> discounts, DateTime now) =>
        discounts.FirstOrDefault(discount => discount.ProductIds.Contains(productId)
            && discount.StatusAt(now) == DiscountStatus.Active);

    // Checks regular prices, so the total stays within range when the discounts end.
    private static void EnsureTotalWithinRange(IEnumerable<OrderItem> items)
    {
        if (items.Sum(item => (decimal)item.RegularPrice) > long.MaxValue)
            throw new DomainException("Ukupan iznos korpe premašuje dozvoljenu vrednost.");
    }
}
