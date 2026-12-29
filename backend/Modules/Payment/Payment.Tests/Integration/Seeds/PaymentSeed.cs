namespace Payment.Tests.Integration.Seeds;

internal static class PaymentSeed
{
    public static object[] All => [.. WalletSeed.All, .. ProductSeed.All, .. ShoppingCartSeed.All, .. PurchaseSeed.All, .. CouponSeed.All, .. GiftCardSeed.All, .. DiscountSeed.All, .. RefundRequestSeed.All, .. PriceAlertListSeed.All, .. PriceHistoryEntrySeed.All];
}
