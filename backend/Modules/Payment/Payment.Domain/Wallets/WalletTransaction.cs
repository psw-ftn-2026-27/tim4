using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Wallets;

public sealed class WalletTransaction : Entity
{
    public long Amount { get; private set; }
    public TransactionKind Kind { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public Guid? AdministratorId { get; private set; }
    public Guid? PurchaseId { get; private set; }
    public Guid? EntityId { get; private set; }
    public Guid? GiftCardId { get; private set; }
    public Guid? RefundRequestId { get; private set; }
    public Guid? PurchaseItemId { get; private set; }
    public Guid? CancelledByAdministratorId { get; private set; }
    public DateTime? CancelledAt { get; private set; }

    private WalletTransaction() { }

    internal WalletTransaction(int amount, Guid administratorId, DateTime submittedAt)
        : base(Guid.NewGuid())
    {
        if (amount <= 0 || administratorId == Guid.Empty)
        {
            throw new DomainException("Uplata mora da sadrži pozitivan broj EC i identifikator administratora.");
        }

        Amount = amount;
        Kind = TransactionKind.Credit;
        AdministratorId = administratorId;
        SubmittedAt = submittedAt;
    }

    internal WalletTransaction(Guid purchaseId, Guid entityId, long amount, DateTime submittedAt)
        : base(Guid.NewGuid())
    {
        if (purchaseId == Guid.Empty || entityId == Guid.Empty || amount < 0)
            throw new DomainException("Plaćanje mora da sadrži identifikatore kupovine i sadržaja, kao i iznos koji nije negativan.");
        Kind = TransactionKind.Purchase;
        PurchaseId = purchaseId;
        EntityId = entityId;
        Amount = amount;
        SubmittedAt = submittedAt;
    }

    internal WalletTransaction(Guid giftCardId, long amount, DateTime submittedAt)
        : base(Guid.NewGuid())
    {
        if (giftCardId == Guid.Empty || amount <= 0)
            throw new DomainException("Plaćanje poklon kartice mora da sadrži identifikator kartice i pozitivan iznos.");
        Kind = TransactionKind.GiftCard;
        GiftCardId = giftCardId;
        Amount = amount;
        SubmittedAt = submittedAt;
    }

    public TransactionStatus GetStatus() => GetStatus(CancelledAt);

    internal WalletTransaction(Guid requestId, Guid purchaseId, Guid itemId, Guid entityId, long amount,
        Guid administratorId, DateTime now) : base(Guid.NewGuid())
    {
        if (requestId == Guid.Empty || purchaseId == Guid.Empty || itemId == Guid.Empty || entityId == Guid.Empty
            || amount <= 0 || administratorId == Guid.Empty)
            throw new DomainException("Povracaj mora da ima zahtev, kupljenu stavku, administratora i pozitivan iznos.");
        RefundRequestId = requestId;
        PurchaseId = purchaseId;
        PurchaseItemId = itemId;
        EntityId = entityId;
        Amount = amount;
        AdministratorId = administratorId;
        SubmittedAt = now;
        Kind = TransactionKind.Refund;
    }

    public static TransactionStatus GetStatus(DateTime? cancelledAt) => cancelledAt is null
        ? TransactionStatus.Available : TransactionStatus.Cancelled;

    internal void Reverse(Guid administratorId, DateTime now)
    {
        if (Kind != TransactionKind.Credit || now < SubmittedAt || now >= SubmittedAt.AddHours(24) || CancelledAt is not null)
        {
            throw new DomainException("Može da se stornira samo uplata koja nije već stornirana i od koje je prošlo manje od 24 sata.");
        }

        CancelledByAdministratorId = administratorId;
        CancelledAt = now;
    }
}
