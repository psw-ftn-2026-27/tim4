using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Payment.Domain.Refunds;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit;

public sealed class RefundRequestTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_refund_requires_a_description(string description)
    {
        var purchase = Purchase();

        var request = () => Request(purchase, description: description);

        request.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_refund_can_be_requested_at_the_last_moment_of_the_seven_day_window()
    {
        var purchase = Purchase();

        var request = Request(purchase, now: Now.AddDays(7));

        request.Status.Should().Be(RefundStatus.Pending);
    }

    [Fact]
    public void A_refund_cannot_be_requested_after_seven_days()
    {
        var purchase = Purchase();

        var request = () => Request(purchase, now: Now.AddDays(7).AddTicks(1));

        request.Should().Throw<DomainException>();
    }

    [Fact]
    public void Another_buyer_cannot_request_a_refund()
    {
        var purchase = Purchase();

        var request = () => new RefundRequesting().Request(purchase, purchase.Items[0].Id, Guid.NewGuid(),
            RefundReason.ContentMismatch, "Problem", [], null, Now);

        request.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void An_unpaid_item_cannot_be_refunded()
    {
        var purchase = Purchase(0);

        var request = () => Request(purchase);

        request.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public void Personal_circumstances_require_confirmation_that_the_tour_was_never_started(bool? started)
    {
        var purchase = Purchase();

        var request = () => Request(purchase, reason: RefundReason.PersonalCircumstances, started: started);

        request.Should().Throw<DomainException>();
    }

    [Fact]
    public void Personal_circumstances_are_allowed_for_a_tour_not_started()
    {
        var purchase = Purchase();

        var request = Request(purchase, reason: RefundReason.PersonalCircumstances, started: false);

        request.Reason.Should().Be(RefundReason.PersonalCircumstances);
    }

    [Theory]
    [InlineData(RefundStatus.Pending)]
    [InlineData(RefundStatus.Approved)]
    public void An_item_with_an_open_or_approved_refund_cannot_get_another_request(RefundStatus status)
    {
        var purchase = Purchase();
        var existing = Request(purchase);
        if (status == RefundStatus.Approved)
            existing.RecordDecision(Guid.NewGuid(), status, "Odobreno", Now);

        var request = () => Request(purchase, previous: [existing]);

        request.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_rejected_request_does_not_prevent_another_request_within_the_original_window()
    {
        var purchase = Purchase();
        var rejected = Request(purchase);
        rejected.RecordDecision(Guid.NewGuid(), RefundStatus.Rejected, "Nedovoljno podataka", Now);

        var request = Request(purchase, previous: [rejected]);

        request.Id.Should().NotBe(rejected.Id);
        request.Status.Should().Be(RefundStatus.Pending);
    }

    [Theory]
    [InlineData(RefundStatus.Approved)]
    [InlineData(RefundStatus.Rejected)]
    public void A_finished_request_does_not_accept_messages(RefundStatus status)
    {
        var request = Request(Purchase());
        request.RecordDecision(Guid.NewGuid(), status, "Obrazlozenje", Now);

        var send = () => request.AddMessage(request.BuyerId, "Odgovor", Now);

        send.Should().Throw<DomainException>();
    }

    [Fact]
    public void Another_buyer_cannot_add_a_message()
    {
        var request = Request(Purchase());

        var send = () => request.AddMessage(Guid.NewGuid(), "Odgovor", Now);

        send.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void A_clarification_near_the_deadline_allows_a_full_day_to_answer()
    {
        var request = Request(Purchase());
        var questionAt = Now.AddDays(7).AddMinutes(-1);
        request.AskForClarification(Guid.NewGuid(), "Koji problem?", questionAt);

        request.AddMessage(request.BuyerId, "Odgovor", questionAt.AddHours(24));

        request.ResponseDeadline.Should().Be(questionAt.AddHours(24));
        request.Messages.Should().HaveCount(2);
    }

    [Fact]
    public void An_early_question_does_not_shorten_the_original_response_window()
    {
        var request = Request(Purchase());
        request.AskForClarification(Guid.NewGuid(), "Koji problem?", Now.AddDays(1));

        request.AddMessage(request.BuyerId, "Odgovor", Now.AddDays(7));

        request.ResponseDeadline.Should().Be(Now.AddDays(7));
    }

    [Fact]
    public void A_message_after_the_response_deadline_is_rejected()
    {
        var request = Request(Purchase());

        var send = () => request.AddMessage(request.BuyerId, "Odgovor", Now.AddDays(7).AddTicks(1));

        send.Should().Throw<DomainException>();
    }

    [Fact]
    public void An_empty_message_is_not_added()
    {
        var request = Request(Purchase());

        var send = () => request.AddMessage(request.BuyerId, " ", Now);

        send.Should().Throw<DomainException>();
        request.Messages.Should().BeEmpty();
    }

    private static RefundRequest Request(Purchase purchase, string description = "Problem sa sadrzajem",
        RefundReason reason = RefundReason.ContentMismatch, bool? started = null,
        IReadOnlyCollection<RefundRequest>? previous = null, DateTime? now = null) =>
        new RefundRequesting().Request(purchase, purchase.Items[0].Id, purchase.UserId, reason, description,
            previous ?? [], started, now ?? Now);

    private static Purchase Purchase(long price = 10)
    {
        var buyer = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "Tura", Guid.NewGuid(), price);
        var cart = new ShoppingCart(buyer);
        cart.Add(product, [], Now);
        var checkout = cart.PrepareCheckout([product], [], Now);
        var wallet = new Wallet(buyer);
        wallet.Credit(100, Guid.NewGuid(), Now);
        return new Purchasing().Complete(cart, wallet, checkout, null, null, cart.TotalToPay, [], Now);
    }
}
