using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.OwnerDiscounts;
using Payment.Application.Products;
using Payment.Domain.Discounts;
using Payment.Domain.Products;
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
    public async Task The_discount_list_shows_the_day_a_discount_really_ended()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var endedEarly = DiscountSeed.ExplorerEndedEarly;
        var finished = DiscountSeed.ExplorerFinished;

        var discounts = (await client.GetFromJsonAsync<PageResult<OwnerDiscountDto>>(
            "/api/payment/discounts", JsonOptions))!;

        discounts.Items.Single(discount => discount.Id == endedEarly.Id)
            .LastDay.Should().Be(DateOnly.FromDateTime(endedEarly.EndedAt!.Value));
        discounts.Items.Single(discount => discount.Id == finished.Id).LastDay.Should().Be(finished.Period.LastDay);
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

    [Fact]
    public async Task Every_product_of_a_finished_discount_has_its_own_sales_during_the_discount_and_before_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var discount = DiscountSeed.ExplorerFinishedWithSales;
        var (firstDay, lastDay) = (discount.Period.FirstDay, discount.Period.LastDay);
        var offer = ProductSeed.ReviewedOffer;
        var offerWithShortHistory = ProductSeed.ReviewedOfferWithShortHistory;

        var discountsSuccess = await client.GetFromJsonAsync<List<DiscountSuccessDto>>(
            $"/api/payment/discounts/success?ids={discount.Id}", JsonOptions);

        var success = discountsSuccess!.Single(item => item.DiscountId == discount.Id).Products;
        success.Select(product => product.ProductName).Should().Equal(offer.Name, offerWithShortHistory.Name);
        var offerSuccess = success.Single(product => product.ProductId == offer.Id);
        offerSuccess.During.Should().Be(SeededSales(offer, firstDay, lastDay));
        offerSuccess.Before.Should().Be(SeededSales(offer, firstDay.AddDays(-6), firstDay.AddDays(-1)));
        offerSuccess.AverageChange.Should().BePositive();
        var shortHistorySuccess = success.Single(product => product.ProductId == offerWithShortHistory.Id);
        shortHistorySuccess.During.Should().Be(SeededSales(offerWithShortHistory, firstDay, lastDay));
        shortHistorySuccess.Before.Should().Be(SeededSales(offerWithShortHistory,
            offerWithShortHistory.OfferedSince!.Value, firstDay.AddDays(-1)));
        shortHistorySuccess.AverageChange.Should().BeNegative();
    }

    [Fact]
    public async Task Discounts_seen_together_each_have_the_sales_of_their_own_days()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var finished = DiscountSeed.ExplorerFinishedWithSales;
        var endedEarly = DiscountSeed.ExplorerEndedEarly;
        var endedOn = DateOnly.FromDateTime(endedEarly.EndedAt!.Value);

        var success = await client.GetFromJsonAsync<List<DiscountSuccessDto>>(
            $"/api/payment/discounts/success?ids={finished.Id}&ids={endedEarly.Id}", JsonOptions);

        success!.Select(item => item.DiscountId).Should().BeEquivalentTo([finished.Id, endedEarly.Id]);
        success!.Single(item => item.DiscountId == finished.Id).Products
            .Single(product => product.ProductId == ProductSeed.ReviewedOffer.Id).During
            .Should().Be(SeededSales(ProductSeed.ReviewedOffer, finished.Period.FirstDay, finished.Period.LastDay));
        success!.Single(item => item.DiscountId == endedEarly.Id).Products
            .Should().ContainSingle(product => product.ProductId == ProductSeed.DiscountOffer.Id)
            .Which.During.Should().Be(SeededSales(ProductSeed.DiscountOffer, endedEarly.Period.FirstDay, endedOn));
    }

    [Fact]
    public async Task Another_owner_cannot_see_the_success_of_a_discount()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync(
            $"/api/payment/discounts/success?ids={DiscountSeed.ExplorerFinishedWithSales.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_signed_in_explorers_can_see_the_success_of_a_discount(bool administrator)
    {
        var client = administrator
            ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator")
            : Factory.CreateClient();

        var response = await client.GetAsync(
            $"/api/payment/discounts/success?ids={DiscountSeed.ExplorerFinishedWithSales.Id}");

        response.StatusCode.Should().Be(administrator ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }

    private static PeriodSalesDto SeededSales(Product product, DateOnly firstDay, DateOnly lastDay)
    {
        var saleCount = PurchaseSeed.All.Count(purchase => purchase.Items.Any(item => item.ProductId == product.Id)
            && DateOnly.FromDateTime(purchase.PurchasedAt) >= firstDay
            && DateOnly.FromDateTime(purchase.PurchasedAt) <= lastDay);
        var dayCount = lastDay.DayNumber - firstDay.DayNumber + 1;
        return new PeriodSalesDto(saleCount, dayCount, (decimal)saleCount / dayCount);
    }
}
