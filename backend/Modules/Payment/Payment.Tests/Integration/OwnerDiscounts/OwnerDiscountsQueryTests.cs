using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.OwnerDiscounts;
using Payment.Application.Products;
using Payment.Domain.Discounts;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.OwnerDiscounts;

public sealed class OwnerDiscountsQueryTests : BaseIntegrationTest
{
    public OwnerDiscountsQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task The_discount_list_holds_only_the_owners_discounts_with_their_status()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var discounts = (await client.GetFromJsonAsync<PageResult<OwnerDiscountDto>>(
            "/api/payment/discounts", JsonOptions))!;

        discounts.Items.Select(discount => discount.Id).Should().BeEquivalentTo(DiscountSeed.All
            .Where(discount => discount.OwnerId == WellKnownUsers.Explorer).Select(discount => discount.Id));
        discounts.Items.Single(discount => discount.Id == DiscountSeed.ExplorerFinished.Id)
            .Status.Should().Be(DiscountStatus.Finished);
        discounts.Items.Single(discount => discount.Id == DiscountSeed.ExplorerEndedEarly.Id)
            .Status.Should().Be(DiscountStatus.Finished);
        discounts.Items.Single(discount => discount.Id == DiscountSeed.ExplorerActive.Id)
            .Status.Should().Be(DiscountStatus.Active);
        var scheduled = discounts.Items.Single(discount => discount.Id == DiscountSeed.ExplorerScheduled.Id);
        scheduled.Status.Should().Be(DiscountStatus.Scheduled);
        scheduled.Products.Select(product => product.Name).Should().Equal(
            ProductSeed.DiscountOffer.Name, ProductSeed.ExpensiveOffer.Name);
    }

    [Fact]
    public async Task The_discount_list_is_paged_with_the_latest_start_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var ownDiscounts = DiscountSeed.All.Where(discount => discount.OwnerId == WellKnownUsers.Explorer)
            .OrderByDescending(discount => discount.Period.FirstDay).ToList();

        var secondPage = (await client.GetFromJsonAsync<PageResult<OwnerDiscountDto>>(
            "/api/payment/discounts?page=2&pageSize=1", JsonOptions))!;

        secondPage.TotalCount.Should().Be(ownDiscounts.Count);
        secondPage.Items.Select(discount => discount.Id).Should().Equal(ownDiscounts[1].Id);
    }

    [Fact]
    public async Task The_product_choice_holds_only_the_owners_products_that_are_not_free()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var products = await client.GetFromJsonAsync<List<OwnerProductDto>>(
            "/api/payment/discounts/products", JsonOptions);

        products!.Select(product => product.Id).Should().BeEquivalentTo(ProductSeed.All
            .Where(product => product.OwnerId == WellKnownUsers.Explorer && product.Price > 0)
            .Select(product => product.Id));
    }
}
