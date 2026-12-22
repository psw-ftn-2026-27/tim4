using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.RefundAdministration;
using Payment.Domain.Refunds;
using Payment.Domain.Wallets;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.RefundAdministration;

public sealed class RefundAdministrationCommandTests : BaseIntegrationTest
{
    private const string Base = "/api/payment/refunds/administration";
    public RefundAdministrationCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Approval_saves_one_decision_refunded_item_and_wallet_refund_together()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var ready = RefundRequestSeed.Ready;
        var walletBefore = PurchaseSeed.GiftCardWallet.Balance;
        var amount = PurchaseSeed.CompletedWithGiftCard.Items[1].Price;

        var response = await client.PostAsJsonAsync($"{Base}/{ready.Id}/approve", new RefundDecisionDto("Opravdano"));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var request = await context.RefundRequests.SingleAsync(request => request.Id == ready.Id);
        request.Status.Should().Be(RefundStatus.Approved);
        request.DecidedBy.Should().Be(WellKnownUsers.Administrator);
        request.DecisionExplanation.Should().Be("Opravdano");
        var purchase = await context.Purchases.Include(purchase => purchase.Items)
            .SingleAsync(purchase => purchase.Id == ready.PurchaseId);
        purchase.Items.Single(item => item.Id == ready.PurchaseItemId).Refunded.Should().BeTrue();
        var wallet = await context.Wallets.Include(wallet => wallet.Transactions)
            .SingleAsync(wallet => wallet.UserId == ready.BuyerId);
        wallet.Balance.Should().Be(walletBefore + amount);
        wallet.Transactions.Should().ContainSingle(transaction => transaction.Kind == TransactionKind.Refund
            && transaction.RefundRequestId == ready.Id && transaction.Amount == amount);
    }

    [Fact]
    public async Task A_failed_approval_does_not_save_any_part_of_the_refund()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var ready = RefundRequestSeed.Ready;

        var response = await client.PostAsJsonAsync($"{Base}/{ready.Id}/approve", new RefundDecisionDto(" "));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.RefundRequests.SingleAsync(request => request.Id == ready.Id)).Status.Should().Be(RefundStatus.Pending);
        var purchase = await context.Purchases.Include(purchase => purchase.Items).SingleAsync(purchase => purchase.Id == ready.PurchaseId);
        purchase.Items.Single(item => item.Id == ready.PurchaseItemId).Refunded.Should().BeFalse();
        var wallet = await context.Wallets.Include(wallet => wallet.Transactions).SingleAsync(wallet => wallet.UserId == ready.BuyerId);
        wallet.Balance.Should().Be(PurchaseSeed.GiftCardWallet.Balance);
        wallet.Transactions.Should().NotContain(transaction => transaction.Kind == TransactionKind.Refund);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    public async Task An_unanswered_question_blocks_the_decision_until_its_deadline(string action)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var pending = RefundRequestSeed.Pending;

        var response = await client.PostAsJsonAsync($"{Base}/{pending.Id}/{action}", new RefundDecisionDto("Odluka"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.RefundRequests.SingleAsync(request => request.Id == pending.Id)).Status.Should().Be(RefundStatus.Pending);
    }

    [Fact]
    public async Task Rejection_records_a_decision_without_changing_the_purchase_or_wallet()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var ready = RefundRequestSeed.Ready;

        var response = await client.PostAsJsonAsync($"{Base}/{ready.Id}/reject", new RefundDecisionDto("Nema osnova"));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var request = await context.RefundRequests.SingleAsync(request => request.Id == ready.Id);
        request.Status.Should().Be(RefundStatus.Rejected);
        request.DecisionExplanation.Should().Be("Nema osnova");
        var purchase = await context.Purchases.Include(purchase => purchase.Items).SingleAsync(purchase => purchase.Id == ready.PurchaseId);
        purchase.Items.Should().OnlyContain(item => !item.Refunded);
        (await context.Wallets.SingleAsync(wallet => wallet.UserId == ready.BuyerId)).Balance.Should().Be(PurchaseSeed.GiftCardWallet.Balance);
    }

    [Fact]
    public async Task An_administrators_question_is_saved_with_sender_and_time()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var ready = RefundRequestSeed.Ready;

        var response = await client.PostAsJsonAsync($"{Base}/{ready.Id}/messages", new RefundClarificationDto("Opisite problem"));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var request = await context.RefundRequests.Include(request => request.Messages).SingleAsync(request => request.Id == ready.Id);
        request.Status.Should().Be(RefundStatus.Pending);
        var message = request.Messages.Should().ContainSingle().Subject;
        message.SenderId.Should().Be(WellKnownUsers.Administrator);
        message.Content.Should().Be("Opisite problem");
        message.SentAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    public async Task Concurrent_decisions_leave_one_final_decision_and_at_most_one_refund(string secondAction)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var ready = RefundRequestSeed.Ready;

        var responses = await Task.WhenAll(
            client.PostAsJsonAsync($"{Base}/{ready.Id}/approve", new RefundDecisionDto("Odobreno")),
            client.PostAsJsonAsync($"{Base}/{ready.Id}/{secondAction}", new RefundDecisionDto("Druga odluka")));

        responses.Count(response => response.StatusCode == HttpStatusCode.NoContent).Should().Be(1);
        responses.Single(response => response.StatusCode != HttpStatusCode.NoContent).StatusCode
            .Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.Conflict);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var request = await context.RefundRequests.SingleAsync(request => request.Id == ready.Id);
        request.Status.Should().NotBe(RefundStatus.Pending);
        var wallet = await context.Wallets.Include(wallet => wallet.Transactions).SingleAsync(wallet => wallet.UserId == ready.BuyerId);
        wallet.Transactions.Count(transaction => transaction.RefundRequestId == ready.Id)
            .Should().Be(request.Status == RefundStatus.Approved ? 1 : 0);
        var paid = PurchaseSeed.CompletedWithGiftCard.Items[1].Price;
        wallet.Balance.Should().Be(PurchaseSeed.GiftCardWallet.Balance + (request.Status == RefundStatus.Approved ? paid : 0));
        var purchase = await context.Purchases.Include(purchase => purchase.Items).SingleAsync(purchase => purchase.Id == ready.PurchaseId);
        purchase.Items.Single(item => item.Id == ready.PurchaseItemId).Refunded.Should().Be(request.Status == RefundStatus.Approved);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    [InlineData("messages")]
    public async Task A_missing_request_cannot_be_processed(string action)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var missing = Guid.NewGuid();

        var response = await client.PostAsJsonAsync($"{Base}/{missing}/{action}", new { explanation = "Odluka", content = "Pitanje" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.RefundRequests.AnyAsync(request => request.Id == missing)).Should().BeFalse();
    }

    [Theory]
    [InlineData("approve", false)]
    [InlineData("reject", false)]
    [InlineData("messages", false)]
    [InlineData("approve", true)]
    [InlineData("reject", true)]
    [InlineData("messages", true)]
    public async Task Only_administrators_can_process_refunds(string action, bool explorer)
    {
        var client = explorer ? Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer") : Factory.CreateClient();

        var response = await client.PostAsJsonAsync($"{Base}/{RefundRequestSeed.Ready.Id}/{action}", new { explanation = "Odluka", content = "Pitanje" });

        response.StatusCode.Should().Be(explorer ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }
}
