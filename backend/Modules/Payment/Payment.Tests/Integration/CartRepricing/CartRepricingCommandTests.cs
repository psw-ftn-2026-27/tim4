using FluentAssertions;
using Jobs.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.CartRepricing;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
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
}
