using Jobs.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application;
using Payment.Application.ProductOffering;
using Payment.Application.ProductPricing;
using Payment.Application.Products;
using Payment.Contracts;
using Payment.Infrastructure.Persistence.Products;
using Payment.Application.PersonalWallet;
using Payment.Application.WalletAdministration;
using Payment.Application.Wallets;
using Payment.Infrastructure.Persistence;
using Payment.Infrastructure.Persistence.Wallets;
using Shared.Infrastructure;
using Payment.Application.Purchases;
using Payment.Application.PurchaseAccess;
using Payment.Application.CartCheckout;
using Payment.Application.CartRepricing;
using Payment.Application.ShoppingCarts;
using Payment.Domain.Purchases;
using Payment.Infrastructure.Persistence.Purchases;
using Payment.Infrastructure.Persistence.ShoppingCarts;
using Payment.Application.Coupons;
using Payment.Application.OwnerCoupons;
using Payment.Domain.Coupons;
using Payment.Infrastructure.Persistence.Coupons;
using Payment.Application.GiftCards;
using Payment.Application.PersonalGiftCards;
using Payment.Domain.GiftCards;
using Payment.Infrastructure.Persistence.GiftCards;
using Payment.Application.Discounts;
using Payment.Application.OwnerDiscounts;
using Payment.Domain.Discounts;
using Payment.Infrastructure.Persistence.Discounts;
using Payment.Application.RefundAdministration;
using Payment.Application.RefundAnalytics;
using Payment.Application.CustomerRefunds;
using Payment.Application.Refunds;
using Payment.Domain.Refunds;
using Payment.Infrastructure.Persistence.Refunds;

using Payment.Application.PriceAlertLists;
using Payment.Application.PriceAlerts;
using Payment.Application.PriceHistory;
using Payment.Domain.PriceAlertLists;
using Payment.Infrastructure.Persistence.PriceAlertLists;
using Payment.Infrastructure.Persistence.PriceHistory;

namespace Payment.Infrastructure;

public static class PaymentModuleExtensions
{
    public static IServiceCollection AddPaymentModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<PaymentDbContext>(configuration, "payment");
        services.AddHostedService<PaymentModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<PaymentMapperProfile>());

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<PaymentDbContext>());
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<IWalletReadRepository, WalletReadRepository>();
        services.AddScoped<PersonalWalletQueries>();
        services.AddScoped<WalletAdministrationQueries>();
        services.AddScoped<WalletAdministrationService>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductReadRepository, ProductReadRepository>();
        services.AddScoped<ProductOfferingService>();
        services.AddScoped<ProductPricingQueries>();
        services.AddScoped<IPaymentApi, PaymentApi>();
        services.AddScoped<IShoppingCartRepository, ShoppingCartRepository>();
        services.AddScoped<IShoppingCartReadRepository, ShoppingCartReadRepository>();
        services.AddScoped<IPurchaseRepository, PurchaseRepository>();
        services.AddScoped<IPurchaseReadRepository, PurchaseReadRepository>();
        services.AddScoped<Purchasing>();
        services.AddScoped<CartCheckoutService>();
        services.AddScoped<CartCheckoutQueries>();
        services.AddScoped<PurchaseAccessQueries>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<ICouponReadRepository, CouponReadRepository>();
        services.AddScoped<CouponIssuing>();
        services.AddScoped<OwnerCouponsService>();
        services.AddScoped<OwnerCouponsQueries>();
        services.AddScoped<IGiftCardRepository, GiftCardRepository>();
        services.AddScoped<IGiftCardReadRepository, GiftCardReadRepository>();
        services.AddScoped<GiftCardGiving>();
        services.AddScoped<PersonalGiftCardsService>();
        services.AddScoped<PersonalGiftCardsQueries>();
        services.AddScoped<IDiscountRepository, DiscountRepository>();
        services.AddScoped<IDiscountReadRepository, DiscountReadRepository>();
        services.AddScoped<DiscountPlanning>();
        services.AddScoped<SalesComparing>();
        services.AddScoped<OwnerDiscountsService>();
        services.AddScoped<OwnerDiscountsQueries>();
        services.AddScoped<IRefundRequestRepository, RefundRequestRepository>();
        services.AddScoped<IRefundRequestReadRepository, RefundRequestReadRepository>();
        services.AddScoped<RefundRequesting>();
        services.AddScoped<RefundService>();
        services.AddScoped<RefundAdministrationService>();
        services.AddScoped<RefundAdministrationQueries>();
        services.AddScoped<IRefundAnalyticsReadRepository, RefundAnalyticsReadRepository>();
        services.AddScoped<RefundAnalyticsQueries>();
        services.AddScoped<RefundRiskAssessment>();
        services.AddScoped<Payment.Domain.Refunds.RefundApproval>();
        services.AddScoped<RefundQueries>();
        services.AddScoped<CartRepricingService>();
        services.AddScoped<IJobHandler, DiscountStartHandler>();
        services.AddScoped<IJobHandler, DiscountEndHandler>();
        services.AddScoped<IPriceAlertListRepository, PriceAlertListRepository>();
        services.AddScoped<IPriceAlertListReadRepository, PriceAlertListReadRepository>();
        services.AddScoped<IPriceHistoryEntryRepository, PriceHistoryEntryRepository>();
        services.AddScoped<IPriceHistoryEntryReadRepository, PriceHistoryEntryReadRepository>();
        services.AddScoped<PriceAlertSetting>();
        services.AddScoped<PriceAlertsService>();
        services.AddScoped<PriceAlertsQueries>();

        return services;
    }
}
