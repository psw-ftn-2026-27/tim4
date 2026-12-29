using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PriceAlertLists;

// All the price alerts of one buyer, so the limit and the one-alert-per-product rule hold inside one aggregate.
public sealed class PriceAlertList : AggregateRoot
{
    public const int MaxActiveAlerts = 10;

    private readonly List<PriceAlert> _alerts = [];
    public Guid BuyerId { get; private set; }
    public Guid Version { get; private set; }
    public IReadOnlyList<PriceAlert> Alerts => _alerts.AsReadOnly();

    private PriceAlertList() { }

    public PriceAlertList(Guid buyerId) : base(Guid.NewGuid())
    {
        if (buyerId == Guid.Empty) throw new DomainException("Lista obaveštenja mora da ima kupca.");
        BuyerId = buyerId;
        Version = Guid.NewGuid();
    }

    public PriceAlert SetAlert(Guid productId, long targetPrice, long effectivePrice, DateTime now)
    {
        if (_alerts.Any(alert => alert.IsActive && alert.ProductId == productId))
            throw new DomainException("Već imate aktivno obaveštenje za ovaj proizvod.");
        if (_alerts.Count(alert => alert.IsActive) >= MaxActiveAlerts)
            throw new DomainException($"Možete imati najviše {MaxActiveAlerts} aktivnih obaveštenja o ceni.");

        var alert = new PriceAlert(productId, targetPrice, effectivePrice, now);
        _alerts.Add(alert);
        Version = Guid.NewGuid();
        return alert;
    }

    public PriceAlert GetActiveAlert(Guid alertId)
    {
        var alert = _alerts.SingleOrDefault(alert => alert.Id == alertId)
            ?? throw new NotFoundException("Obaveštenje ne postoji.");
        if (!alert.IsActive) throw new DomainException("Obaveštenje više nije aktivno.");
        return alert;
    }

    public void ChangeTargetPrice(Guid alertId, long targetPrice, long effectivePrice)
    {
        GetActiveAlert(alertId).ChangeTargetPrice(targetPrice, effectivePrice);
        Version = Guid.NewGuid();
    }

    public void RemoveAlert(Guid alertId)
    {
        _alerts.Remove(GetActiveAlert(alertId));
        Version = Guid.NewGuid();
    }

    // Tells whether the buyer's alert for the product was triggered, so the caller knows whom to notify.
    public bool DeactivateForPriceDrop(Guid productId, long effectivePrice)
    {
        var alert = FindActiveAlert(productId);
        if (alert is null || !alert.TriggerForPriceDrop(effectivePrice)) return false;
        Version = Guid.NewGuid();
        return true;
    }

    public void DeactivateForPurchase(Guid productId)
    {
        var alert = FindActiveAlert(productId);
        if (alert is null) return;
        alert.EndForPurchase();
        Version = Guid.NewGuid();
    }

    private PriceAlert? FindActiveAlert(Guid productId) =>
        _alerts.SingleOrDefault(alert => alert.IsActive && alert.ProductId == productId);
}
