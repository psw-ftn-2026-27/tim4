using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Payment.Domain.Refunds;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class RefundApprovalTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Administrator = Guid.NewGuid();

    [Fact]
    public void Only_an_active_purchase_blocks_adding_the_same_tour_again()
    {
        var (purchase, wallet, request) = Prepare();
        new RefundApproval().Approve(request, purchase, wallet, Administrator, "Odobreno", null, Now);
        var product = new Product(purchase.Items[0].EntityId, "Tura", Guid.NewGuid(), 30);
        var cart = new ShoppingCart(purchase.UserId);
        var purchasing = new Purchasing();

        purchasing.AddToCart(cart, product, [], [purchase], Now);
        var checkout = cart.PrepareCheckout([product], [], Now);
        var active = purchasing.Complete(cart, wallet, checkout, null, null, cart.TotalToPay, [purchase], Now);
        var duplicate = () => purchasing.AddToCart(cart, product, [], [purchase, active], Now);

        active.Items.Single().Price.Should().Be(30);
        purchase.Items.Single().Price.Should().Be(20);
        duplicate.Should().Throw<DomainException>();
        cart.Items.Should().BeEmpty();
    }

    [Fact]
    public void Approval_returns_the_paid_amount_and_preserves_the_purchase_history()
    {
        var (purchase, wallet, request) = Prepare();
        var before = wallet.Balance;

        new RefundApproval().Approve(request, purchase, wallet, Administrator, "Odobreno", null, Now.AddDays(8));

        request.Status.Should().Be(RefundStatus.Approved);
        request.DecidedBy.Should().Be(Administrator);
        purchase.Items[0].Refunded.Should().BeTrue();
        purchase.Items[0].Price.Should().Be(20);
        wallet.Balance.Should().Be(before + 20);
        var transaction = wallet.Transactions.Single(transaction => transaction.Kind == TransactionKind.Refund);
        transaction.Amount.Should().Be(20);
        transaction.RefundRequestId.Should().Be(request.Id);
        transaction.PurchaseItemId.Should().Be(purchase.Items[0].Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public void Personal_circumstances_cannot_be_approved_without_confirming_the_tour_is_not_started(bool? started)
    {
        var (purchase, wallet, request) = Prepare(RefundReason.PersonalCircumstances);

        var approve = () => new RefundApproval().Approve(request, purchase, wallet, Administrator, "Odobreno", started, Now);

        approve.Should().Throw<DomainException>();
        purchase.Items[0].Refunded.Should().BeFalse();
        wallet.Transactions.Should().NotContain(transaction => transaction.Kind == TransactionKind.Refund);
    }

    [Fact]
    public void Personal_circumstances_can_be_approved_before_the_tour_is_started()
    {
        var (purchase, wallet, request) = Prepare(RefundReason.PersonalCircumstances);

        new RefundApproval().Approve(request, purchase, wallet, Administrator, "Odobreno", false, Now);

        request.Status.Should().Be(RefundStatus.Approved);
    }

    [Fact]
    public void Another_buyers_wallet_cannot_receive_the_refund()
    {
        var (purchase, _, request) = Prepare();
        var wallet = new Wallet(Guid.NewGuid());

        var approve = () => new RefundApproval().Approve(request, purchase, wallet, Administrator, "Odobreno", null, Now);

        approve.Should().Throw<DomainException>();
        wallet.Balance.Should().Be(0);
    }

    [Fact]
    public void An_approval_cannot_be_repeated()
    {
        var (purchase, wallet, request) = Prepare();
        new RefundApproval().Approve(request, purchase, wallet, Administrator, "Odobreno", null, Now);
        var before = wallet.Balance;

        var approve = () => new RefundApproval().Approve(request, purchase, wallet, Administrator, "Ponovo", null, Now);

        approve.Should().Throw<DomainException>();
        wallet.Balance.Should().Be(before);
    }

    [Theory]
    [InlineData(RefundStatus.Approved)]
    [InlineData(RefundStatus.Rejected)]
    public void An_unanswered_clarification_waits_until_the_response_deadline(RefundStatus decision)
    {
        var (_, _, request) = Prepare();
        request.AskForClarification(Administrator, "Detaljnije?", Now);

        var decide = () => request.RecordDecision(Administrator, decision, "Odluka", Now.AddHours(1));

        decide.Should().Throw<DomainException>();
        request.Status.Should().Be(RefundStatus.Pending);
    }

    [Fact]
    public void A_reply_allows_a_decision_before_the_deadline()
    {
        var (_, _, request) = Prepare();
        request.AskForClarification(Administrator, "Detaljnije?", Now);
        request.AddMessage(request.BuyerId, "Objasnjenje", Now.AddMinutes(1));

        request.RecordDecision(Administrator, RefundStatus.Rejected, "Obrazlozenje", Now.AddMinutes(2));

        request.Status.Should().Be(RefundStatus.Rejected);
    }

    [Fact]
    public void An_unanswered_request_can_be_decided_when_the_response_deadline_expires()
    {
        var (_, _, request) = Prepare();
        request.AskForClarification(Administrator, "Detaljnije?", Now.AddDays(7));

        request.RecordDecision(Administrator, RefundStatus.Rejected, "Nema odgovora", Now.AddDays(8));

        request.Status.Should().Be(RefundStatus.Rejected);
    }

    [Theory]
    [InlineData(RefundStatus.Approved)]
    [InlineData(RefundStatus.Rejected)]
    public void A_decision_requires_an_explanation(RefundStatus decision)
    {
        var (_, _, request) = Prepare();

        var decide = () => request.RecordDecision(Administrator, decision, " ", Now);

        decide.Should().Throw<DomainException>();
        request.Status.Should().Be(RefundStatus.Pending);
    }

    [Theory]
    [InlineData(RefundStatus.Approved)]
    [InlineData(RefundStatus.Rejected)]
    public void A_finished_request_cannot_be_questioned_or_decided_again(RefundStatus decision)
    {
        var (_, _, request) = Prepare();
        request.RecordDecision(Administrator, decision, "Odluka", Now);

        var question = () => request.AskForClarification(Administrator, "Pitanje", Now);

        question.Should().Throw<DomainException>();
    }

    [Fact]
    public void An_empty_administrator_message_is_not_added()
    {
        var (_, _, request) = Prepare();

        var question = () => request.AskForClarification(Administrator, " ", Now);

        question.Should().Throw<DomainException>();
        request.Messages.Should().BeEmpty();
    }

    private static (Purchase, Wallet, RefundRequest) Prepare(RefundReason reason = RefundReason.ContentMismatch)
    {
        var buyer = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "Tura", Guid.NewGuid(), 20);
        var cart = new ShoppingCart(buyer);
        cart.Add(product, [], Now);
        var checkout = cart.PrepareCheckout([product], [], Now);
        var wallet = new Wallet(buyer);
        wallet.Credit(100, Administrator, Now);
        var purchase = new Purchasing().Complete(cart, wallet, checkout, null, null, cart.TotalToPay, [], Now);
        var request = new RefundRequesting().Request(purchase, purchase.Items[0].Id, buyer, reason, "Problem", [], false, Now);
        return (purchase, wallet, request);
    }

    [Fact]
    public void A_wallet_rejects_a_refund_that_would_overflow_its_balance()
    {
        var wallet = new Wallet(Guid.NewGuid());
        wallet.Refund(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), long.MaxValue, Administrator, Now);

        var refund = () => wallet.Refund(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, Administrator, Now);

        refund.Should().Throw<DomainException>();
        wallet.Balance.Should().Be(long.MaxValue);
        wallet.Transactions.Should().ContainSingle();
    }

    [Fact]
    public void A_refund_cannot_be_reversed_as_an_administrators_credit()
    {
        var wallet = new Wallet(Guid.NewGuid());
        wallet.Refund(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 20, Administrator, Now);
        var transaction = wallet.Transactions.Single();

        var reverse = () => wallet.ReversePayment(transaction.Id, Administrator, Now);

        reverse.Should().Throw<DomainException>();
        wallet.Balance.Should().Be(20);
    }
}
