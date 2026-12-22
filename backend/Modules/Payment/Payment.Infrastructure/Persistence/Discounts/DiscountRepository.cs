using Microsoft.EntityFrameworkCore;
using Payment.Application.Discounts;
using Payment.Domain.Discounts;

namespace Payment.Infrastructure.Persistence.Discounts;

internal sealed class DiscountRepository : IDiscountRepository
{
    private readonly PaymentDbContext _context;

    public DiscountRepository(PaymentDbContext context)
    {
        _context = context;
    }

    public Task<Discount?> GetByIdAsync(Guid id) =>
        _context.Discounts.SingleOrDefaultAsync(discount => discount.Id == id);

    public Task<List<Discount>> GetByIdsAsync(IReadOnlyCollection<Guid> ids) =>
        _context.Discounts.Where(discount => ids.Contains(discount.Id)).ToListAsync();

    public Task<List<Discount>> GetByOwnerInPeriodAsync(Guid ownerId, DiscountPeriod period) => _context.Discounts
        .Where(discount => discount.OwnerId == ownerId
            && discount.Period.FirstDay <= period.LastDay && discount.Period.LastDay >= period.FirstDay)
        .ToListAsync();

    public Task<List<Discount>> GetByProductIdsAsync(IReadOnlyCollection<Guid> productIds) => _context.Discounts
        .Where(discount => EF.Property<Guid[]>(discount, "_productIds").Any(id => productIds.Contains(id)))
        .ToListAsync();

    public void Add(Discount discount) => _context.Discounts.Add(discount);

    public void Remove(Discount discount) => _context.Discounts.Remove(discount);
}
