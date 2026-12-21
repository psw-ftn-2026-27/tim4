using Payment.Domain.Discounts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.ShoppingCarts;

public sealed class OrderItem : Entity
{
    public Guid ProductId { get; private set; }
    public Guid EntityId { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Name { get; private set; }
    public long Price { get; private set; }
    // What the active discount takes off the regular price; 0 without one.
    public long DiscountAmount { get; private set; }
    public long RegularPrice => Price + DiscountAmount;

    private OrderItem() { Name = null!; }

    internal OrderItem(Guid productId, Guid entityId, Guid ownerId, string name, long regularPrice) : base(Guid.NewGuid())
    {
        if (regularPrice < 0)
            throw new DomainException("Cena proizvoda ne može biti negativna.");
        ProductId = productId;
        EntityId = entityId;
        OwnerId = ownerId;
        Name = name;
        Price = regularPrice;
    }

    // Starts from the regular price every time, so repeating it gives the same result.
    internal void UpdateDiscount(Discount? activeDiscount)
    {
        var regularPrice = RegularPrice;
        Price = activeDiscount?.CalculateDiscountedPrice(regularPrice) ?? regularPrice;
        DiscountAmount = regularPrice - Price;
    }
}
