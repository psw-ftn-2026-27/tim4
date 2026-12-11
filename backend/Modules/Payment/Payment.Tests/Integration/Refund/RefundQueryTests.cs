using Payment.Application.Refunds;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.Refund;
using Payment.Application.Wallets;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.Refund;

public sealed class RefundQueryTests : BaseIntegrationTest
{
    public RefundQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task The_form_shows_the_paid_item_and_explicitly_unavailable_execution_check()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.Buyer, "explorer");
        var purchase = PurchaseSeed.Completed;
        var item = purchase.Items[0];

        var form = await client.GetFromJsonAsync<RefundFormDto>(
            $"/api/payment/refunds/form/{purchase.Id}/{item.Id}", JsonOptions);

        form!.Name.Should().Be(item.Name);
        form.PaidAmount.Should().Be(item.Price);
        form.CanRequest.Should().BeTrue();
        form.RequestDeadline.Should().Be(purchase.PurchasedAt.AddDays(7));
        form.PersonalCircumstancesAvailable.Should().BeFalse();
        form.PersonalCircumstancesUnavailableReason.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Another_buyers_purchase_does_not_have_a_refund_form()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/payment/refunds/form/{PurchaseSeed.Completed.Id}/{PurchaseSeed.Completed.Items[0].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_list_contains_only_the_buyers_requests()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.CouponBuyer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<RefundSummaryDto>>("/api/payment/refunds", JsonOptions);

        page!.Items.Select(item => item.Id).Should().BeEquivalentTo(RefundRequestSeed.All
            .Where(request => request.BuyerId == PurchaseSeed.CouponBuyer).Select(request => request.Id));
        page.TotalCount.Should().Be(RefundRequestSeed.All.Count(request => request.BuyerId == PurchaseSeed.CouponBuyer));
    }

    [Fact]
    public async Task Request_details_show_the_decision_and_conversation()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.CouponBuyer, "explorer");

        var detail = await client.GetFromJsonAsync<RefundRequestDto>(
            $"/api/payment/refunds/{RefundRequestSeed.Pending.Id}", JsonOptions);

        detail!.Name.Should().Be(PurchaseSeed.CompletedWithCoupon.Items[0].Name);
        detail.Messages.Select(message => message.Id).Should().BeEquivalentTo(
            RefundRequestSeed.Pending.Messages.Select(message => message.Id));
        detail.Messages.Single().SenderId.Should().Be(WellKnownUsers.Administrator);
        detail.ResponseDeadline.Should().Be(RefundRequestSeed.Pending.ResponseDeadline);
    }

    [Fact]
    public async Task Another_buyers_request_is_not_visible()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.Buyer, "explorer");

        var response = await client.GetAsync($"/api/payment/refunds/{RefundRequestSeed.Pending.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Purchase_transactions_show_the_item_name_and_refund_link()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.Buyer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<WalletTransactionDto>>(
            "/api/payment/wallet/transactions", JsonOptions);

        var transaction = page!.Items.Single(item => item.PurchaseId == PurchaseSeed.Completed.Id);
        transaction.PurchaseItemName.Should().Be(PurchaseSeed.Completed.Items[0].Name);
        transaction.PurchaseItemId.Should().Be(PurchaseSeed.Completed.Items[0].Id);
        transaction.RefundUnavailableReason.Should().BeNull();
        var free = page.Items.Single(item => item.PurchaseId == PurchaseSeed.CompletedFree.Id);
        free.RefundUnavailableReason.Should().NotBeNullOrWhiteSpace();
    }
}
