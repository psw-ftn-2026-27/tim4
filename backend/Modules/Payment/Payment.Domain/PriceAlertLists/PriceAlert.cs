using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PriceAlertLists;

public sealed class PriceAlert : Entity
{
    public Guid ProductId { get; private set; }
    public long TargetPrice { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public PriceAlertStatus Status { get; private set; }
    // Set once the buyer got the notification of the price drop, so a repeated job does not notify twice.
    public DateTime? NotifiedAt { get; private set; }
    public bool IsActive => Status == PriceAlertStatus.Active;
    public bool AwaitsNotification => Status == PriceAlertStatus.TriggeredByPriceDrop && NotifiedAt is null;

    private PriceAlert() { }

    internal PriceAlert(Guid productId, long targetPrice, long effectivePrice, DateTime createdAt)
        : base(Guid.NewGuid())
    {
        EnsureValidTargetPrice(targetPrice, effectivePrice);
        ProductId = productId;
        TargetPrice = targetPrice;
        CreatedAt = createdAt;
        Status = PriceAlertStatus.Active;
    }

    internal void ChangeTargetPrice(long targetPrice, long effectivePrice)
    {
        EnsureValidTargetPrice(targetPrice, effectivePrice);
        TargetPrice = targetPrice;
    }

    // Only a price strictly below the target triggers the alert; the target price itself does not.
    internal bool TriggerForPriceDrop(long effectivePrice)
    {
        if (effectivePrice >= TargetPrice) return false;
        Status = PriceAlertStatus.TriggeredByPriceDrop;
        return true;
    }

    internal void EndForPurchase() => Status = PriceAlertStatus.EndedByPurchase;

    internal void MarkNotified(DateTime now) => NotifiedAt = now;

    private static void EnsureValidTargetPrice(long targetPrice, long effectivePrice)
    {
        if (targetPrice <= 0)
            throw new DomainException("Zadata cena mora biti veća od 0.");
        if (targetPrice >= effectivePrice)
            throw new DomainException("Zadata cena mora biti manja od trenutne cene.");
    }
}
