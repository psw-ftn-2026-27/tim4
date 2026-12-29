using FluentAssertions;
using Jobs.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.CartRepricing;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Payment.Domain.PriceAlertLists;
using Payment.Domain.PriceHistory;
using Xunit;

namespace Payment.Tests.Integration.CartRepricing;

public sealed class CartRepricingCommandTests : BaseIntegrationTest
{
    public CartRepricingCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task The_end_of_a_discount_reprices_every_cart_with_its_product_and_keeps_the_discount_of_another_product()
    {
        using var scope = Factory.Services.CreateScope();
        var handler = scope.ServiceProvider.GetServices<IJobHandler>()
            .Single(handler => handler.Kind == DiscountEndHandler.EndKind);

        await handler.RunAsync(DiscountSeed.SecondExplorerFinished.Id.ToString(), string.Empty);

        using var context = Factory.CreateContext<PaymentDbContext>();
        var withFinished = await context.ShoppingCarts.Include(cart => cart.Items)
            .SingleAsync(cart => cart.Id == ShoppingCartSeed.WithFinishedDiscount.Id);
        withFinished.Total.Should().Be(ProductSeed.CartOffer.Price);
        var withBoth = await context.ShoppingCarts.Include(cart => cart.Items)
            .SingleAsync(cart => cart.Id == ShoppingCartSeed.WithFinishedAndActiveDiscount.Id);
        withBoth.Items.Single(item => item.ProductId == ProductSeed.CartOffer.Id).Price
            .Should().Be(ProductSeed.CartOffer.Price);
        withBoth.Items.Single(item => item.ProductId == ProductSeed.ExpensiveOffer.Id).Price.Should().Be(900);
        withBoth.Total.Should().Be(ProductSeed.CartOffer.Price + 900);
    }

    [Fact]
    public async Task The_job_of_a_deleted_discount_changes_no_cart()
    {
        using var scope = Factory.Services.CreateScope();
        var handler = scope.ServiceProvider.GetServices<IJobHandler>()
            .Single(handler => handler.Kind == DiscountStartHandler.StartKind);

        await handler.RunAsync(Guid.NewGuid().ToString(), string.Empty);

        using var context = Factory.CreateContext<PaymentDbContext>();
        var carts = await context.ShoppingCarts.Include(cart => cart.Items).ToListAsync();
        carts.Select(cart => new { cart.Id, cart.Version, cart.Total }).Should().BeEquivalentTo(
            ShoppingCartSeed.All.Select(cart => new { cart.Id, cart.Version, cart.Total }));
    }

    [Fact]
    public async Task The_start_of_a_discount_ends_a_triggered_price_alert_and_records_the_discounted_price()
    {
        using var scope = Factory.Services.CreateScope();
        var handler = scope.ServiceProvider.GetServices<IJobHandler>()
            .Single(handler => handler.Kind == DiscountStartHandler.StartKind);
        var product = ProductSeed.ExpensiveOffer;
        int historyBefore;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            historyBefore = await arrangeContext.PriceHistoryEntries.CountAsync(entry => entry.ProductId == product.Id);
        }

        await handler.RunAsync(DiscountSeed.ExplorerActive.Id.ToString(), string.Empty);

        using var context = Factory.CreateContext<PaymentDbContext>();
        var list = await context.PriceAlertLists.Include(list => list.Alerts)
            .SingleAsync(list => list.Id == PriceAlertListSeed.WatchingExpensiveOfferBeforeDiscount.Id);
        var alert = list.Alerts.Single(alert => alert.Id == PriceAlertListSeed.ExpensiveOfferAboveDiscountedPrice.Id);
        alert.Status.Should().Be(PriceAlertStatus.TriggeredByPriceDrop);
        alert.NotifiedAt.Should().NotBeNull();
        var history = await context.PriceHistoryEntries.Where(entry => entry.ProductId == product.Id).ToListAsync();
        history.Should().HaveCount(historyBefore + 1);
        history.Should().ContainSingle(entry => entry.Reason == PriceChangeReason.DiscountStarted
            && entry.RegularPrice == product.Price && entry.EffectivePrice == 900 && entry.DiscountPercent == 10);
    }

    [Fact]
    public async Task A_repeated_start_of_a_discount_records_the_discounted_price_only_once()
    {
        using var scope = Factory.Services.CreateScope();
        var handler = scope.ServiceProvider.GetServices<IJobHandler>()
            .Single(handler => handler.Kind == DiscountStartHandler.StartKind);
        var product = ProductSeed.ExpensiveOffer;
        int historyBefore;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            historyBefore = await arrangeContext.PriceHistoryEntries.CountAsync(entry => entry.ProductId == product.Id);
        }

        await handler.RunAsync(DiscountSeed.ExplorerActive.Id.ToString(), string.Empty);
        await handler.RunAsync(DiscountSeed.ExplorerActive.Id.ToString(), string.Empty);

        using var context = Factory.CreateContext<PaymentDbContext>();
        var history = await context.PriceHistoryEntries.CountAsync(entry => entry.ProductId == product.Id);
        history.Should().Be(historyBefore + 1);
    }

    [Fact]
    public async Task A_repeated_start_of_a_discount_notifies_a_buyer_that_the_failed_attempt_did_not_reach()
    {
        // The state a failed attempt leaves behind: the alert is triggered and saved, but not yet notified.
        var list = new PriceAlertList(Guid.NewGuid());
        var alert = list.SetAlert(ProductSeed.ExpensiveOffer.Id, 950, ProductSeed.ExpensiveOffer.Price,
            DateTime.UtcNow);
        list.DeactivateForPriceDrop(ProductSeed.ExpensiveOffer.Id, 900);
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            arrangeContext.PriceAlertLists.Add(list);
            await arrangeContext.SaveChangesAsync();
        }
        using var scope = Factory.Services.CreateScope();
        var handler = scope.ServiceProvider.GetServices<IJobHandler>()
            .Single(handler => handler.Kind == DiscountStartHandler.StartKind);

        await handler.RunAsync(DiscountSeed.ExplorerActive.Id.ToString(), string.Empty);

        using var context = Factory.CreateContext<PaymentDbContext>();
        var saved = await context.PriceAlertLists.Include(saved => saved.Alerts)
            .SingleAsync(saved => saved.Id == list.Id);
        saved.Alerts.Single(saved => saved.Id == alert.Id).NotifiedAt.Should().NotBeNull();
    }
}
