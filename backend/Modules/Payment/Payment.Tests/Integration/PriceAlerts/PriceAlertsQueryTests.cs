using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.PriceAlerts;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration.PriceAlerts;

public sealed class PriceAlertsQueryTests : BaseIntegrationTest
{
    public PriceAlertsQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task The_list_shows_only_active_alerts_from_the_smallest_difference_with_ninety_days_of_history()
    {
        var client = Factory.CreateClientFor(PriceAlertListSeed.ListBuyer, "explorer");

        var alerts = await client.GetFromJsonAsync<List<PriceAlertDto>>("/api/payment/price-alerts", JsonOptions);

        alerts!.Select(alert => alert.Id).Should().Equal(PriceAlertListSeed.SmallestDifference.Id,
            PriceAlertListSeed.MiddleDifference.Id, PriceAlertListSeed.LargestDifference.Id);
        var history = alerts![0].History.Select(point => point.RecordedAt).ToList();
        history.Should().Contain(PriceHistoryEntrySeed.ExistingOfferRecent.RecordedAt);
        history.Should().NotContain(PriceHistoryEntrySeed.ExistingOfferOlderThanChart.RecordedAt);
    }
}
