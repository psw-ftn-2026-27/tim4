using Payment.Domain.Discounts;

namespace Payment.Application.Discounts;

public interface IDiscountRepository
{
    Task<Discount?> GetByIdAsync(Guid id);
    Task<List<Discount>> GetByIdsAsync(IReadOnlyCollection<Guid> ids);
    Task<List<Discount>> GetByOwnerInPeriodAsync(Guid ownerId, DiscountPeriod period);
    Task<List<Discount>> GetByProductIdsAsync(IReadOnlyCollection<Guid> productIds);
    void Add(Discount discount);
    void Remove(Discount discount);
}
