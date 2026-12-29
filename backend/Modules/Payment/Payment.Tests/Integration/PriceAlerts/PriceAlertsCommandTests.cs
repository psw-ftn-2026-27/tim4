using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.PriceAlerts;
using Payment.Domain.PriceAlertLists;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.PriceAlerts;

public sealed class PriceAlertsCommandTests : BaseIntegrationTest
{
    public PriceAlertsCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task A_buyer_sets_a_price_alert_that_is_saved_as_active()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsJsonAsync("/api/payment/price-alerts",
            new SetPriceAlertDto(ProductSeed.ExpensiveOffer.EntityId, 800));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var list = await context.PriceAlertLists.Include(list => list.Alerts)
            .SingleAsync(list => list.BuyerId == WellKnownUsers.SecondExplorer);
        var alert = list.Alerts.Should().ContainSingle().Subject;
        alert.ProductId.Should().Be(ProductSeed.ExpensiveOffer.Id);
        alert.TargetPrice.Should().Be(800);
        alert.Status.Should().Be(PriceAlertStatus.Active);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_signed_in_explorers_can_set_price_alerts(bool administrator)
    {
        var client = CreateClientWithoutAccess(administrator);

        var response = await client.PostAsJsonAsync("/api/payment/price-alerts",
            new SetPriceAlertDto(ProductSeed.ExpensiveOffer.EntityId, 800));

        response.StatusCode.Should().Be(administrator ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_signed_in_explorers_can_change_a_target_price(bool administrator)
    {
        var client = CreateClientWithoutAccess(administrator);

        var response = await client.PutAsJsonAsync(
            $"/api/payment/price-alerts/{PriceAlertListSeed.SmallestDifference.Id}", new ChangeTargetPriceDto(15));

        response.StatusCode.Should().Be(administrator ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_signed_in_explorers_can_delete_a_price_alert(bool administrator)
    {
        var client = CreateClientWithoutAccess(administrator);

        var response = await client.DeleteAsync(
            $"/api/payment/price-alerts/{PriceAlertListSeed.SmallestDifference.Id}");

        response.StatusCode.Should().Be(administrator ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }

    private HttpClient CreateClientWithoutAccess(bool administrator) => administrator
        ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator")
        : Factory.CreateClient();
}
