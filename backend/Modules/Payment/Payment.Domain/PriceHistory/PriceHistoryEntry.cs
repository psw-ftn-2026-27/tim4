using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PriceHistory;

// One point of a product's price history. Entries are only ever added, never changed.
public sealed class PriceHistoryEntry : AggregateRoot
{
    public Guid ProductId { get; private set; }
    public long RegularPrice { get; private set; }
    public long EffectivePrice { get; private set; }
    public int? DiscountPercent { get; private set; }
    // The discount whose start or end this entry records, so the job of that discount records it only once.
    public Guid? DiscountId { get; private set; }
    public DateTime RecordedAt { get; private set; }
    public PriceChangeReason Reason { get; private set; }

    private PriceHistoryEntry() { }

    public PriceHistoryEntry(Guid productId, long regularPrice, long effectivePrice, int? discountPercent,
        PriceChangeReason reason, DateTime recordedAt, Guid? discountId = null) : base(Guid.NewGuid())
    {
        if (productId == Guid.Empty) throw new DomainException("Zapis istorije cene mora da ima proizvod.");
        if (regularPrice < 0 || effectivePrice < 0 || effectivePrice > regularPrice)
            throw new DomainException("Cena u istoriji ne može biti negativna ni veća od redovne.");

        ProductId = productId;
        RegularPrice = regularPrice;
        EffectivePrice = effectivePrice;
        DiscountPercent = discountPercent;
        DiscountId = discountId;
        Reason = reason;
        RecordedAt = recordedAt;
    }
}
