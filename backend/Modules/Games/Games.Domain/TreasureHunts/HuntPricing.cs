using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHunts;

// The administrator's decision about the price, made while publishing. It is never stored:
// the price of a paid hunt lives in the Payment module.
public sealed record HuntPricing
{
    public HuntPricingType Type { get; private init; }
    public long? Amount { get; private init; }

    public HuntPricing(HuntPricingType? type, long? amount)
    {
        if (type is null || !Enum.IsDefined(type.Value))
        {
            throw new DomainException("Pri objavi morate izabrati da li je potraga besplatna ili se plaća.");
        }
        if (type == HuntPricingType.Paid && (amount is null || amount <= 0))
        {
            throw new DomainException("Cena potrage koja se plaća mora biti veća od nule.");
        }
        if (type == HuntPricingType.Free && amount is not null)
        {
            throw new DomainException("Besplatna potraga ne može imati cenu.");
        }

        Type = type.Value;
        Amount = amount;
    }

    public bool IsPaid() => Type == HuntPricingType.Paid;
}
