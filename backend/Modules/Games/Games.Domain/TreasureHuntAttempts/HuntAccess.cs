using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHuntAttempts;

// What the Payment module answers about one hunt for one explorer. The hunt does not store its price,
// so whether it is paid comes from Payment: no price, or a price of zero, means the hunt is free.
public sealed record HuntAccess
{
    public bool IsPaid { get; }
    public bool IsPurchased { get; }

    public HuntAccess(long? price, bool isPurchased)
    {
        IsPaid = price > 0;
        IsPurchased = isPurchased;
    }

    public bool CanSeeContent() => !IsPaid || IsPurchased;

    public void EnsureCanStart()
    {
        if (!CanSeeContent())
        {
            throw new DomainException("Potragu koja se plaća možete započeti tek kada je kupite.");
        }
    }
}
