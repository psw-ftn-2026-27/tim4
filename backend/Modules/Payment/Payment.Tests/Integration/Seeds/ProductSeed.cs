using Payment.Domain.Products;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class ProductSeed
{
    public static readonly Product ExistingOffer;
    public static readonly Product CartOffer;
    public static readonly Product ExpensiveOffer;
    public static readonly Product FreeOffer;
    public static readonly Product DiscountOffer;
    public static readonly Product ReviewedOffer;
    public static readonly Product ReviewedOfferWithShortHistory;
    public static readonly Product[] All;

    static ProductSeed()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        ExistingOffer = new Product(Guid.NewGuid(), "Existing digital resource", WellKnownUsers.SecondExplorer, 25);
        CartOffer = new Product(Guid.NewGuid(), "Cart resource", WellKnownUsers.SecondExplorer, 30);
        ExpensiveOffer = new Product(Guid.NewGuid(), "Expensive resource", WellKnownUsers.Explorer, 1000);
        FreeOffer = new Product(Guid.NewGuid(), "Free resource", WellKnownUsers.Explorer, 0);
        DiscountOffer = new Product(Guid.NewGuid(), "Discount resource", WellKnownUsers.Explorer, 40);
        ReviewedOffer = new Product(Guid.NewGuid(), "Reviewed resource", WellKnownUsers.Explorer, 60, today.AddDays(-90));
        ReviewedOfferWithShortHistory = new Product(Guid.NewGuid(), "Reviewed resource with short history",
            WellKnownUsers.Explorer, 40, today.AddDays(-23));
        All = [ExistingOffer, CartOffer, ExpensiveOffer, FreeOffer, DiscountOffer, ReviewedOffer,
            ReviewedOfferWithShortHistory];
    }
}
