using Microsoft.EntityFrameworkCore;
using Payment.Application.Discounts;
using Payment.Application.OwnerDiscounts;
using Payment.Application.Products;
using Payment.Domain.Discounts;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.Discounts;

internal sealed class DiscountReadRepository : IDiscountReadRepository
{
    private readonly PaymentDbContext _context;

    public DiscountReadRepository(PaymentDbContext context)
    {
        _context = context;
    }

    public async Task<PageResult<OwnerDiscountDto>> GetByOwnerAsync(Guid ownerId, DateTime now, int page, int pageSize)
    {
        var discounts = _context.Discounts.Where(discount => discount.OwnerId == ownerId);
        var totalCount = await discounts.CountAsync();
        var items = await discounts
            .OrderByDescending(discount => discount.Period.FirstDay).ThenBy(discount => discount.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(discount => new OwnerDiscountDto(
                discount.Id,
                _context.Products
                    .Where(product => EF.Property<Guid[]>(discount, "_productIds").Contains(product.Id))
                    .OrderBy(product => product.Name).ThenBy(product => product.Id)
                    .Select(product => new OwnerProductDto(product.Id, product.Name)).ToList(),
                discount.Percent,
                discount.Period.FirstDay,
                discount.EndedAt == null ? discount.Period.LastDay : DateOnly.FromDateTime(discount.EndedAt.Value),
                Discount.StatusAt(discount.Period.FirstDay, discount.Period.LastDay, discount.EndedAt, now)))
            .ToListAsync();

        return new PageResult<OwnerDiscountDto>(items, totalCount);
    }
}
