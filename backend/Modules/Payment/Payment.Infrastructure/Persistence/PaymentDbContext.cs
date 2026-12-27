using Microsoft.EntityFrameworkCore;
using Payment.Application;
using Payment.Domain.Coupons;
using Payment.Domain.Discounts;
using Payment.Domain.GiftCards;
using Payment.Domain.Wallets;
using Payment.Domain.Products;
using Payment.Domain.PriceAlertLists;
using Payment.Domain.PriceHistory;
using Payment.Infrastructure.Persistence.PriceAlertLists;
using Payment.Infrastructure.Persistence.PriceHistory;
using Payment.Infrastructure.Persistence.Coupons;
using Payment.Infrastructure.Persistence.Discounts;
using Payment.Domain.Refunds;
using Payment.Infrastructure.Persistence.Refunds;
using Payment.Infrastructure.Persistence.GiftCards;
using Payment.Infrastructure.Persistence.Products;
using Payment.Infrastructure.Persistence.Wallets;
using Payment.Domain.Purchases;
using Payment.Domain.ShoppingCarts;
using Payment.Infrastructure.Persistence.Purchases;
using Payment.Infrastructure.Persistence.ShoppingCarts;

namespace Payment.Infrastructure.Persistence;

internal sealed class PaymentDbContext : DbContext, IUnitOfWork
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options) { }

    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ShoppingCart> ShoppingCarts => Set<ShoppingCart>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<GiftCard> GiftCards => Set<GiftCard>();
    public DbSet<Discount> Discounts => Set<Discount>();
    public DbSet<RefundRequest> RefundRequests => Set<RefundRequest>();
    public DbSet<PriceAlertList> PriceAlertLists => Set<PriceAlertList>();
    public DbSet<PriceHistoryEntry> PriceHistoryEntries => Set<PriceHistoryEntry>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("payment");
        builder.ConfigureWallets();
        builder.ConfigureProducts();
        builder.ConfigureShoppingCarts();
        builder.ConfigurePurchases();
        builder.ConfigureCoupons();
        builder.ConfigureGiftCards();
        builder.ConfigureDiscounts();
        builder.ConfigureRefundRequests();
        builder.ConfigurePriceAlertLists();
        builder.ConfigurePriceHistoryEntries();
    }

}
