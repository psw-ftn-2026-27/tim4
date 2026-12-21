using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.RefundAnalytics;
using Payment.Domain.Refunds;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.RefundAnalytics;

public sealed class RefundAnalyticsQueryTests : BaseIntegrationTest
{
    public RefundAnalyticsQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task An_administrator_can_read_statistics_for_submitted_requests()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var from = RefundRequestSeed.All.Min(request => request.SubmittedAt).Date.AddDays(-1).ToString("yyyy-MM-dd");
        var to = RefundRequestSeed.All.Max(request => request.SubmittedAt).Date.AddDays(1).ToString("yyyy-MM-dd");

        var result = await client.GetFromJsonAsync<RefundStatisticsDto>(
            $"/api/payment/refunds/analytics/statistics?from={from}&to={to}", JsonOptions);

        result!.Total.Should().Be(RefundRequestSeed.All.Length);
        result.Approved.Should().Be(RefundRequestSeed.All.Count(request => request.Status == RefundStatus.Approved));
        result.ReturnedEc.Should().Be(PurchaseSeed.RefundedPurchase.Items[0].Price);
    }

    [Fact]
    public async Task A_period_without_submitted_requests_has_no_completed_processing_time()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var result = await client.GetFromJsonAsync<RefundStatisticsDto>(
            "/api/payment/refunds/analytics/statistics?from=2000-01-01&to=2000-01-01", JsonOptions);

        result!.AverageProcessingHours.Should().BeNull();
        result.ReturnedEc.Should().Be(0);
    }

    [Theory]
    [InlineData("2026-12-11", "2026-12-10")]
    [InlineData("2020-01-01", "2026-12-11")]
    public async Task Invalid_statistics_periods_are_rejected(string from, string to)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/payment/refunds/analytics/statistics?from={from}&to={to}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task An_administrator_sees_an_explained_but_insufficient_assessment_for_a_small_sample()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var result = await client.GetFromJsonAsync<RefundRiskDto>(
            $"/api/payment/refunds/analytics/buyers/{WellKnownUsers.Explorer}/risk", JsonOptions);

        result!.BuyerId.Should().Be(WellKnownUsers.Explorer);
        result.Score.Should().BeNull();
        result.Signals.Should().NotBeEmpty();
        result.Description.Should().NotBeNullOrWhiteSpace();
        result.Timeline.Sum(month => month.Requests).Should().Be(RefundRequestSeed.All.Count(request => request.BuyerId == WellKnownUsers.Explorer));
    }

    [Fact]
    public async Task An_unknown_buyer_does_not_receive_an_assessment()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/payment/refunds/analytics/buyers/{Guid.NewGuid()}/risk");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("statistics?from=2026-12-01&to=2026-12-11")]
    [InlineData("buyers/20000000-0000-0000-0000-000000000001/risk")]
    public async Task An_explorer_cannot_read_refund_analytics(string suffix)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/payment/refunds/analytics/{suffix}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_visitors_cannot_read_refund_statistics()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/payment/refunds/analytics/statistics?from=2026-12-01&to=2026-12-11");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
