using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.CustomerRefunds;
using Payment.Domain.Refunds;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.Refund;

public sealed class RefundCommandTests : BaseIntegrationTest
{
    public RefundCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task A_buyer_requests_a_refund_without_changing_the_wallet_or_access()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.Buyer, "explorer");
        var dto = Request();
        int count;
        long balance;
        int transactionCount;
        using (var context = Factory.CreateContext<PaymentDbContext>())
        {
            count = await context.RefundRequests.CountAsync();
            var wallet = await context.Wallets.Include(wallet => wallet.Transactions)
                .SingleAsync(wallet => wallet.UserId == PurchaseSeed.Buyer);
            balance = wallet.Balance;
            transactionCount = wallet.Transactions.Count;
        }

        var response = await client.PostAsJsonAsync("/api/payment/refunds", dto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var id = await response.Content.ReadFromJsonAsync<Guid>();
        using var stored = Factory.CreateContext<PaymentDbContext>();
        (await stored.RefundRequests.CountAsync()).Should().Be(count + 1);
        var request = await stored.RefundRequests.SingleAsync(request => request.Id == id);
        request.PurchaseItemId.Should().Be(dto.PurchaseItemId);
        request.BuyerId.Should().Be(PurchaseSeed.Buyer);
        request.Status.Should().Be(RefundStatus.Pending);
        request.Reason.Should().Be(dto.Reason);
        request.Description.Should().Be(dto.Description);
        request.SubmittedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        var walletAfter = await stored.Wallets.Include(wallet => wallet.Transactions)
            .SingleAsync(wallet => wallet.UserId == PurchaseSeed.Buyer);
        walletAfter.Balance.Should().Be(balance);
        walletAfter.Transactions.Should().HaveCount(transactionCount);
        (await stored.Purchases.Include(purchase => purchase.Items)
            .SingleAsync(purchase => purchase.Id == dto.PurchaseId)).Items
            .Should().Contain(item => item.Id == dto.PurchaseItemId && item.EntityId == PurchaseSeed.Completed.Items[0].EntityId);
    }

    [Fact]
    public async Task A_request_without_a_description_is_not_saved()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.Buyer, "explorer");
        var dto = Request() with { Description = " " };
        int before;
        using (var context = Factory.CreateContext<PaymentDbContext>())
            before = await context.RefundRequests.CountAsync();

        var response = await client.PostAsJsonAsync("/api/payment/refunds", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var stored = Factory.CreateContext<PaymentDbContext>();
        (await stored.RefundRequests.CountAsync()).Should().Be(before);
    }

    [Fact]
    public async Task A_missing_purchase_is_not_used_to_create_a_request()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.Buyer, "explorer");
        var dto = Request() with { PurchaseId = Guid.NewGuid() };
        int before;
        using (var context = Factory.CreateContext<PaymentDbContext>())
            before = await context.RefundRequests.CountAsync();

        var response = await client.PostAsJsonAsync("/api/payment/refunds", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var stored = Factory.CreateContext<PaymentDbContext>();
        (await stored.RefundRequests.CountAsync()).Should().Be(before);
    }

    [Fact]
    public async Task Another_buyers_purchase_is_not_used_to_create_a_request()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        int before;
        using (var context = Factory.CreateContext<PaymentDbContext>())
            before = await context.RefundRequests.CountAsync();

        var response = await client.PostAsJsonAsync("/api/payment/refunds", Request());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var stored = Factory.CreateContext<PaymentDbContext>();
        (await stored.RefundRequests.CountAsync()).Should().Be(before);
    }

    [Fact]
    public async Task A_buyer_can_request_a_personal_refund_for_an_unstarted_tour()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.Buyer, "explorer");

        var response = await client.PostAsJsonAsync("/api/payment/refunds",
            Request() with { Reason = RefundReason.PersonalCircumstances });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var id = await response.Content.ReadFromJsonAsync<Guid>();
        using var stored = Factory.CreateContext<PaymentDbContext>();
        var request = await stored.RefundRequests.SingleAsync(value => value.Id == id);
        request.Reason.Should().Be(RefundReason.PersonalCircumstances);
        request.Status.Should().Be(RefundStatus.Pending);
    }

    [Fact]
    public async Task Concurrent_submissions_leave_one_pending_request_for_the_item()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.Buyer, "explorer");
        var dto = Request();

        var responses = await Task.WhenAll(client.PostAsJsonAsync("/api/payment/refunds", dto),
            client.PostAsJsonAsync("/api/payment/refunds", dto));

        responses.Count(response => response.StatusCode == HttpStatusCode.OK).Should().Be(1);
        responses.Single(response => response.StatusCode != HttpStatusCode.OK).StatusCode
            .Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.Conflict);
        using var stored = Factory.CreateContext<PaymentDbContext>();
        (await stored.RefundRequests.CountAsync(request => request.PurchaseItemId == dto.PurchaseItemId
            && request.Status == RefundStatus.Pending)).Should().Be(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_signed_in_explorers_can_request_a_refund(bool administrator)
    {
        var client = administrator ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator")
            : Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/payment/refunds", Request());

        response.StatusCode.Should().Be(administrator ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_buyers_reply_is_saved_with_sender_time_and_request()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.CouponBuyer, "explorer");
        var requestId = RefundRequestSeed.Pending.Id;
        var text = "Ne otvara se prva tacka.";
        var before = RefundRequestSeed.Pending.Messages.Count;

        var response = await client.PostAsJsonAsync($"/api/payment/refunds/{requestId}/messages",
            new SendRefundMessageDto(text));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var stored = Factory.CreateContext<PaymentDbContext>();
        var request = await stored.RefundRequests.Include(request => request.Messages)
            .SingleAsync(request => request.Id == requestId);
        request.Messages.Should().HaveCount(before + 1);
        var message = request.Messages.Single(message => message.Content == text);
        message.SenderId.Should().Be(PurchaseSeed.CouponBuyer);
        message.SentAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Another_buyers_request_cannot_receive_a_reply()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.Buyer, "explorer");
        var requestId = RefundRequestSeed.Pending.Id;

        var response = await client.PostAsJsonAsync($"/api/payment/refunds/{requestId}/messages",
            new SendRefundMessageDto("Odgovor"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var stored = Factory.CreateContext<PaymentDbContext>();
        (await stored.RefundRequests.Include(request => request.Messages)
            .SingleAsync(request => request.Id == requestId)).Messages
            .Should().HaveCount(RefundRequestSeed.Pending.Messages.Count);
    }

    [Fact]
    public async Task An_empty_reply_is_not_saved()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.CouponBuyer, "explorer");
        var requestId = RefundRequestSeed.Pending.Id;

        var response = await client.PostAsJsonAsync($"/api/payment/refunds/{requestId}/messages",
            new SendRefundMessageDto(" "));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var stored = Factory.CreateContext<PaymentDbContext>();
        (await stored.RefundRequests.Include(request => request.Messages)
            .SingleAsync(request => request.Id == requestId)).Messages
            .Should().HaveCount(RefundRequestSeed.Pending.Messages.Count);
    }

    [Fact]
    public async Task A_missing_request_cannot_receive_a_reply()
    {
        var client = Factory.CreateClientFor(PurchaseSeed.CouponBuyer, "explorer");
        var id = Guid.NewGuid();

        var response = await client.PostAsJsonAsync($"/api/payment/refunds/{id}/messages",
            new SendRefundMessageDto("Odgovor"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var stored = Factory.CreateContext<PaymentDbContext>();
        (await stored.RefundRequests.AnyAsync(request => request.Id == id)).Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_signed_in_explorers_can_send_a_reply(bool administrator)
    {
        var client = administrator ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator")
            : Factory.CreateClient();

        var response = await client.PostAsJsonAsync($"/api/payment/refunds/{RefundRequestSeed.Pending.Id}/messages",
            new SendRefundMessageDto("Odgovor"));

        response.StatusCode.Should().Be(administrator ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }

    private static RequestRefundDto Request() => new(PurchaseSeed.Completed.Id, PurchaseSeed.Completed.Items[0].Id,
        RefundReason.ContentMismatch, "Sadrzaj nije kao opisan.");
}
