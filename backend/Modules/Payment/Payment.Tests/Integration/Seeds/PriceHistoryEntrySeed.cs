using Payment.Domain.PriceHistory;

namespace Payment.Tests.Integration.Seeds;

internal static class PriceHistoryEntrySeed
{
    public static readonly PriceHistoryEntry ExistingOfferRecent;
    public static readonly PriceHistoryEntry ExistingOfferOlderThanChart;
    public static readonly PriceHistoryEntry[] All;

    static PriceHistoryEntrySeed()
    {
        // Whole seconds, so the time read back from the database is the same.
        var now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds()).UtcDateTime;
        ExistingOfferRecent = new PriceHistoryEntry(ProductSeed.ExistingOffer.Id, ProductSeed.ExistingOffer.Price,
            ProductSeed.ExistingOffer.Price, null, PriceChangeReason.RegularPriceChanged, now.AddDays(-10));
        ExistingOfferOlderThanChart = new PriceHistoryEntry(ProductSeed.ExistingOffer.Id, 40, 40, null,
            PriceChangeReason.RegularPriceChanged, now.AddDays(-100));
        All = [ExistingOfferRecent, ExistingOfferOlderThanChart];
    }
}
