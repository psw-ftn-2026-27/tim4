using Payment.Application.Refunds;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.RefundAdministration;
using Payment.Application.Refund;
using Payment.Contracts;
using Payment.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.RefundAdministration;

public sealed class RefundAdministrationQueryTests : BaseIntegrationTest
{
    public RefundAdministrationQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task The_administrator_sees_requests_from_all_buyers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var page = await client.GetFromJsonAsync<PageResult<AdminRefundSummaryDto>>("/api/payment/refunds/administration", JsonOptions);

        page!.Items.Select(item => item.Request.Id).Should().BeEquivalentTo(RefundRequestSeed.All.Select(request => request.Id));
        page.TotalCount.Should().Be(RefundRequestSeed.All.Length);
    }

    [Fact]
    public async Task Details_show_the_request_conversation_and_decision_window()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var detail = await client.GetFromJsonAsync<AdminRefundRequestDto>($"/api/payment/refunds/administration/{RefundRequestSeed.Pending.Id}", JsonOptions);

        detail!.BuyerId.Should().Be(RefundRequestSeed.Pending.BuyerId);
        detail.Request.Name.Should().Be(PurchaseSeed.CompletedWithCoupon.Items[0].Name);
        detail.Request.Messages.Select(message => message.Id).Should().BeEquivalentTo(RefundRequestSeed.Pending.Messages.Select(message => message.Id));
        detail.CanDecide.Should().BeFalse();
    }

    [Fact]
    public async Task The_administrator_can_approve_a_personal_request_for_an_unstarted_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var detail = await client.GetFromJsonAsync<AdminRefundRequestDto>(
            $"/api/payment/refunds/administration/{RefundRequestSeed.Ready.Id}", JsonOptions);

        detail!.TourStarted.Should().BeFalse();
        detail.ApprovalUnavailableReason.Should().BeNull();
        detail.CanDecide.Should().BeTrue();
    }

    [Fact]
    public async Task An_explorer_cannot_read_administrators_requests()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync("/api/payment/refunds/administration");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_refunded_purchase_no_longer_grants_access_to_its_content()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var purchased = await api.HasPurchasedAsync(PurchaseSeed.RefundedBuyer, PurchaseSeed.RefundedPurchase.Items[0].EntityId);

        purchased.Should().BeFalse();
    }

    [Fact]
    public async Task A_refunded_purchase_is_absent_from_the_owned_content_list()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var ids = await api.GetPurchasedEntityIdsAsync(PurchaseSeed.RefundedBuyer);

        ids.Should().NotContain(PurchaseSeed.RefundedPurchase.Items[0].EntityId);
    }

    [Fact]
    public async Task The_buyer_can_read_the_administrators_saved_question()
    {
        var client = Factory.CreateClientFor(RefundRequestSeed.Pending.BuyerId, "explorer");

        var detail = await client.GetFromJsonAsync<RefundRequestDto>($"/api/payment/refunds/{RefundRequestSeed.Pending.Id}", JsonOptions);

        detail!.Messages.Should().Contain(message => message.Content == RefundRequestSeed.Pending.Messages[0].Content
            && message.SenderId == WellKnownUsers.Administrator);
    }
}
