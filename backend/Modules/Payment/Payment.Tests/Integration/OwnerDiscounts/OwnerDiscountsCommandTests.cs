using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.OwnerDiscounts;
using Payment.Domain.Discounts;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.OwnerDiscounts;

public sealed class OwnerDiscountsCommandTests : BaseIntegrationTest
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    public OwnerDiscountsCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task An_owner_creates_a_discount_that_is_saved_with_its_products_percent_and_period()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new CreateDiscountDto([ProductSeed.ExpensiveOffer.Id, ProductSeed.DiscountOffer.Id], 30,
            Today.AddDays(16), Today.AddDays(29));
        int before;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            before = await arrangeContext.Discounts.CountAsync();
        }

        var response = await client.PostAsJsonAsync("/api/payment/discounts", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Discounts.CountAsync()).Should().Be(before + 1);
        var seededIds = DiscountSeed.All.Select(discount => discount.Id).ToList();
        var discount = await context.Discounts.SingleAsync(discount => !seededIds.Contains(discount.Id));
        discount.OwnerId.Should().Be(WellKnownUsers.Explorer);
        discount.ProductIds.Should().BeEquivalentTo(dto.ProductIds);
        discount.Percent.Should().Be(30);
        discount.Period.Should().Be(new DiscountPeriod(dto.FirstDay, dto.LastDay));
        discount.EndedAt.Should().BeNull();
    }

    [Fact]
    public async Task A_discount_that_overlaps_a_saved_one_is_rejected_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var lastDay = DiscountSeed.ExplorerScheduled.Period.LastDay;
        int before;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            before = await arrangeContext.Discounts.CountAsync();
        }

        var response = await client.PostAsJsonAsync("/api/payment/discounts",
            new CreateDiscountDto([ProductSeed.ExpensiveOffer.Id], 30, lastDay, lastDay.AddDays(3)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Discounts.CountAsync()).Should().Be(before);
    }

    [Fact]
    public async Task Overlapping_discounts_created_at_the_same_moment_are_saved_only_once()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new CreateDiscountDto([ProductSeed.ExpensiveOffer.Id], 30, Today.AddDays(16), Today.AddDays(20));
        int before;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            before = await arrangeContext.Discounts.CountAsync();
        }

        var responses = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => client.PostAsJsonAsync("/api/payment/discounts", dto)));

        responses.Should().ContainSingle(response => response.StatusCode == HttpStatusCode.NoContent);
        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.NoContent
            || response.StatusCode == HttpStatusCode.BadRequest || response.StatusCode == HttpStatusCode.Conflict);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Discounts.CountAsync()).Should().Be(before + 1);
    }

    [Fact]
    public async Task Different_discounts_changed_at_the_same_moment_do_not_end_up_overlapping()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var firstDay = Today.AddDays(40);
        var dto = new ChangeDiscountDto([ProductSeed.DiscountOffer.Id], 30, firstDay, firstDay.AddDays(5));
        Guid[] discountIds = [DiscountSeed.ExplorerScheduled.Id, DiscountSeed.ExplorerScheduledLater.Id];

        var responses = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(index => client.PutAsJsonAsync($"/api/payment/discounts/{discountIds[index % 2]}", dto)));

        responses.Should().Contain(response => response.StatusCode == HttpStatusCode.NoContent);
        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.NoContent
            || response.StatusCode == HttpStatusCode.BadRequest || response.StatusCode == HttpStatusCode.Conflict);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Discounts.CountAsync(discount => discount.Period.FirstDay == firstDay)).Should().Be(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_signed_in_explorers_can_create_discounts(bool administrator)
    {
        var client = CreateClientWithoutAccess(administrator);

        var response = await client.PostAsJsonAsync("/api/payment/discounts",
            new CreateDiscountDto([ProductSeed.ExpensiveOffer.Id], 30, Today.AddDays(16), Today.AddDays(20)));

        response.StatusCode.Should().Be(administrator ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task An_owner_changes_a_scheduled_discount()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var discountId = DiscountSeed.ExplorerScheduled.Id;
        var dto = new ChangeDiscountDto([ProductSeed.DiscountOffer.Id], 45, Today.AddDays(12), Today.AddDays(18));

        var response = await client.PutAsJsonAsync($"/api/payment/discounts/{discountId}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var discount = await context.Discounts.SingleAsync(discount => discount.Id == discountId);
        discount.ProductIds.Should().Equal(ProductSeed.DiscountOffer.Id);
        discount.Percent.Should().Be(45);
        discount.Period.Should().Be(new DiscountPeriod(dto.FirstDay, dto.LastDay));
    }

    [Fact]
    public async Task A_discount_that_has_started_is_not_changed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var active = DiscountSeed.ExplorerActive;

        var response = await client.PutAsJsonAsync($"/api/payment/discounts/{active.Id}",
            new ChangeDiscountDto([ProductSeed.ExpensiveOffer.Id], 45, Today.AddDays(16), Today.AddDays(20)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var discount = await context.Discounts.SingleAsync(discount => discount.Id == active.Id);
        discount.Percent.Should().Be(active.Percent);
        discount.Period.Should().Be(active.Period);
    }

    [Fact]
    public async Task A_missing_discount_cannot_be_changed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var missingId = Guid.NewGuid();

        var response = await client.PutAsJsonAsync($"/api/payment/discounts/{missingId}",
            new ChangeDiscountDto([ProductSeed.ExpensiveOffer.Id], 45, Today.AddDays(16), Today.AddDays(20)));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Discounts.AnyAsync(discount => discount.Id == missingId)).Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_signed_in_explorers_can_change_discounts(bool administrator)
    {
        var client = CreateClientWithoutAccess(administrator);

        var response = await client.PutAsJsonAsync($"/api/payment/discounts/{DiscountSeed.ExplorerScheduled.Id}",
            new ChangeDiscountDto([ProductSeed.ExpensiveOffer.Id], 45, Today.AddDays(16), Today.AddDays(20)));

        response.StatusCode.Should().Be(administrator ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task An_owner_deletes_a_scheduled_discount()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var discountId = DiscountSeed.ExplorerScheduled.Id;

        var response = await client.DeleteAsync($"/api/payment/discounts/{discountId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Discounts.AnyAsync(discount => discount.Id == discountId)).Should().BeFalse();
    }

    [Fact]
    public async Task A_discount_that_has_started_is_not_deleted()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var discountId = DiscountSeed.ExplorerActive.Id;

        var response = await client.DeleteAsync($"/api/payment/discounts/{discountId}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Discounts.AnyAsync(discount => discount.Id == discountId)).Should().BeTrue();
    }

    [Fact]
    public async Task A_missing_discount_cannot_be_deleted()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        int before;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            before = await arrangeContext.Discounts.CountAsync();
        }

        var response = await client.DeleteAsync($"/api/payment/discounts/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Discounts.CountAsync()).Should().Be(before);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_signed_in_explorers_can_delete_discounts(bool administrator)
    {
        var client = CreateClientWithoutAccess(administrator);

        var response = await client.DeleteAsync($"/api/payment/discounts/{DiscountSeed.ExplorerScheduled.Id}");

        response.StatusCode.Should().Be(administrator ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task An_owner_ends_an_active_discount_early_and_its_planned_period_stays_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var active = DiscountSeed.ExplorerActive;

        var response = await client.PostAsync($"/api/payment/discounts/{active.Id}/end", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var discount = await context.Discounts.SingleAsync(discount => discount.Id == active.Id);
        discount.EndedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        discount.Period.Should().Be(active.Period);
    }

    [Fact]
    public async Task A_scheduled_discount_is_not_ended_early()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var discountId = DiscountSeed.ExplorerScheduled.Id;

        var response = await client.PostAsync($"/api/payment/discounts/{discountId}/end", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Discounts.SingleAsync(discount => discount.Id == discountId)).EndedAt.Should().BeNull();
    }

    [Fact]
    public async Task A_missing_discount_cannot_be_ended_early()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        int before;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            before = await arrangeContext.Discounts.CountAsync(discount => discount.EndedAt != null);
        }

        var response = await client.PostAsync($"/api/payment/discounts/{Guid.NewGuid()}/end", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.Discounts.CountAsync(discount => discount.EndedAt != null)).Should().Be(before);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_signed_in_explorers_can_end_discounts_early(bool administrator)
    {
        var client = CreateClientWithoutAccess(administrator);

        var response = await client.PostAsync($"/api/payment/discounts/{DiscountSeed.ExplorerActive.Id}/end", null);

        response.StatusCode.Should().Be(administrator ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }

    private HttpClient CreateClientWithoutAccess(bool administrator) => administrator
        ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator")
        : Factory.CreateClient();
}
