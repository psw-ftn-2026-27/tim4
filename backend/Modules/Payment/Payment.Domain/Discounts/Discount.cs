using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Discounts;

public sealed class Discount : AggregateRoot
{
    private Guid[] _productIds = [];

    public Guid OwnerId { get; private set; }
    public int Percent { get; private set; }
    public DiscountPeriod Period { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public IReadOnlyList<Guid> ProductIds => Array.AsReadOnly(_productIds);

    private Discount()
    {
        Period = null!;
    }

    // Discount dates follow UTC, like the rest of the backend: "today" is the UTC date of now.
    internal Discount(Guid ownerId, IReadOnlyCollection<Guid> productIds, int percent, DiscountPeriod period,
        DateTime now)
        : base(Guid.NewGuid())
    {
        EnsureValid(productIds, percent, period, now);

        OwnerId = ownerId;
        _productIds = [.. productIds.Distinct()];
        Percent = percent;
        Period = period;
    }

    public DiscountStatus StatusAt(DateTime now) => StatusAt(Period.FirstDay, Period.LastDay, EndedAt, now);

    public static DiscountStatus StatusAt(DateOnly firstDay, DateOnly lastDay, DateTime? endedAt, DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        return endedAt is not null || today > lastDay ? DiscountStatus.Finished
            : today < firstDay ? DiscountStatus.Scheduled
            : DiscountStatus.Active;
    }

    // The discount amount is rounded down to a whole EC.
    public long CalculateDiscountedPrice(long regularPrice) =>
        regularPrice - (long)((decimal)regularPrice * Percent / 100);

    // A discount that ended early keeps its products taken through the day it ended.
    public DiscountPeriod GetOccupiedPeriod() => EndedAt is null
        ? Period
        : new DiscountPeriod(Period.FirstDay, DateOnly.FromDateTime(EndedAt.Value));

    internal void Change(Guid ownerId, IReadOnlyCollection<Guid> productIds, int percent, DiscountPeriod period,
        DateTime now)
    {
        EnsureCanBeChanged(ownerId, now);
        EnsureValid(productIds, percent, period, now);

        _productIds = [.. productIds.Distinct()];
        Percent = percent;
        Period = period;
    }

    internal void EnsureCanBeChanged(Guid ownerId, DateTime now)
    {
        EnsureOwnedBy(ownerId);
        if (StatusAt(now) != DiscountStatus.Scheduled)
            throw new DomainException("Popust je već počeo, pa ne može da se izmeni.");
    }

    public void EnsureCanBeDeleted(Guid ownerId, DateTime now)
    {
        EnsureOwnedBy(ownerId);
        if (StatusAt(now) != DiscountStatus.Scheduled)
            throw new DomainException("Popust je već počeo, pa ne može da se obriše.");
    }

    public void EndEarly(Guid ownerId, DateTime now)
    {
        EnsureOwnedBy(ownerId);
        if (StatusAt(now) != DiscountStatus.Active)
            throw new DomainException("Samo aktivan popust može ranije da se završi.");

        EndedAt = now;
    }

    public void EnsureCanBeReviewed(Guid ownerId, DateTime now)
    {
        EnsureOwnedBy(ownerId);
        if (StatusAt(now) != DiscountStatus.Finished)
            throw new DomainException("Uspeh može da se vidi samo za završen popust.");
    }

    private void EnsureOwnedBy(Guid ownerId)
    {
        if (ownerId != OwnerId)
            throw new DomainException("Samo vlasnik popusta može da upravlja njime.");
    }

    private static void EnsureValid(IReadOnlyCollection<Guid> productIds, int percent, DiscountPeriod period,
        DateTime now)
    {
        if (productIds.Count == 0)
            throw new DomainException("Popust mora da sadrži bar jedan proizvod.");
        if (percent < 1 || percent > 99)
            throw new DomainException("Procenat popusta mora biti ceo broj od 1 do 99.");
        if (period.FirstDay < DateOnly.FromDateTime(now))
            throw new DomainException("Početak popusta ne može biti u prošlosti.");
    }
}
