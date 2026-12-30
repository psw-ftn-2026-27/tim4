    [Fact]
    public void A_payment_cannot_be_reversed_when_the_credit_is_already_partly_spent()
    {
        var wallet = new Wallet(Guid.NewGuid());
        wallet.Credit(100, AdministratorId, SubmittedAt);
        wallet.Pay(Guid.NewGuid(), [new PurchasePayment(Guid.NewGuid(), 80)], SubmittedAt.AddMinutes(10));
        var payment = wallet.Transactions.Single(transaction => transaction.Kind == TransactionKind.Credit);

        var reverse = () => wallet.ReversePayment(payment.Id, AdministratorId, SubmittedAt.AddHours(1));

        reverse.Should().Throw<DomainException>().WithMessage("*negativno*");
        wallet.Balance.Should().Be(20);
        payment.CancelledAt.Should().BeNull();
    }

