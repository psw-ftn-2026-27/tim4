using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Discounts;

public sealed class DiscountPlanning
{
    public Discount Plan(Guid ownerId, IReadOnlyCollection<Product> ownerProducts,
        IReadOnlyCollection<Discount> existingDiscounts, IReadOnlyCollection<Guid> productIds, int percent,
        DiscountPeriod period, DateTime now)
    {
        var products = GetDiscountableProducts(ownerId, ownerProducts, productIds);
        EnsureNotDiscounted(products, period, existingDiscounts);

        var discount = new Discount(ownerId, productIds, percent, period, now);
        products.ForEach(product => product.MarkDiscountsChanged());
        return discount;
    }

    public void PlanChange(Discount discount, Guid ownerId, IReadOnlyCollection<Product> ownerProducts,
        IReadOnlyCollection<Discount> existingDiscounts, IReadOnlyCollection<Guid> productIds, int percent,
        DiscountPeriod period, DateTime now)
    {
        discount.EnsureCanBeChanged(ownerId, now);
        var products = GetDiscountableProducts(ownerId, ownerProducts, productIds);
        EnsureNotDiscounted(products, period, existingDiscounts.Where(existing => existing.Id != discount.Id));

        var previousProducts = ownerProducts.Where(product => discount.ProductIds.Contains(product.Id));
        var affectedProducts = products.Union(previousProducts).ToList();
        discount.Change(ownerId, productIds, percent, period, now);
        affectedProducts.ForEach(product => product.MarkDiscountsChanged());
    }

    private static List<Product> GetDiscountableProducts(Guid ownerId, IReadOnlyCollection<Product> ownerProducts,
        IReadOnlyCollection<Guid> productIds)
    {
        var products = ownerProducts
            .Where(product => product.OwnerId == ownerId && productIds.Contains(product.Id)).ToList();
        if (productIds.Any(productId => products.All(product => product.Id != productId)))
            throw new DomainException("Popust može da sadrži samo vaše proizvode.");
        var free = products.FirstOrDefault(product => product.Price == 0);
        if (free is not null)
            throw new DomainException($"Proizvod „{free.Name}“ je besplatan, pa ne može na popust.");

        return products;
    }

    private static void EnsureNotDiscounted(List<Product> products, DiscountPeriod period,
        IEnumerable<Discount> otherDiscounts)
    {
        foreach (var other in otherDiscounts)
        {
            var occupied = other.GetOccupiedPeriod();
            var product = products.FirstOrDefault(product => other.ProductIds.Contains(product.Id));
            if (product is not null && occupied.SharesDayWith(period))
                throw new DomainException($"Proizvod „{product.Name}“ je već na popustu "
                    + $"od {occupied.FirstDay:dd.MM.yyyy.} do {occupied.LastDay:dd.MM.yyyy.}");
        }
    }
}
