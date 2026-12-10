using Payment.Application.Discounts;
using Payment.Application.Products;
using Payment.Domain.Discounts;
using Shared.Domain.Exceptions;

namespace Payment.Application.OwnerDiscounts;

public sealed class OwnerDiscountsService
{
    private readonly IDiscountRepository _discounts;
    private readonly IProductRepository _products;
    private readonly DiscountPlanning _discountPlanning;
    private readonly IUnitOfWork _unitOfWork;

    public OwnerDiscountsService(IDiscountRepository discounts, IProductRepository products,
        DiscountPlanning discountPlanning, IUnitOfWork unitOfWork)
    {
        _discounts = discounts;
        _products = products;
        _discountPlanning = discountPlanning;
        _unitOfWork = unitOfWork;
    }

    public async Task CreateDiscountAsync(Guid ownerId, CreateDiscountDto dto)
    {
        var period = new DiscountPeriod(dto.FirstDay, dto.LastDay);
        // Products are loaded first: a discount saved after this point changes their version and stops this command.
        var ownerProducts = await _products.GetByOwnerAsync(ownerId);
        var existingDiscounts = await _discounts.GetByOwnerInPeriodAsync(ownerId, period);
        var discount = _discountPlanning.Plan(ownerId, ownerProducts, existingDiscounts, dto.ProductIds,
            dto.Percent, period, DateTime.UtcNow);
        _discounts.Add(discount);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChangeDiscountAsync(Guid ownerId, Guid discountId, ChangeDiscountDto dto)
    {
        var period = new DiscountPeriod(dto.FirstDay, dto.LastDay);
        // Products are loaded first: a discount saved after this point changes their version and stops this command.
        var ownerProducts = await _products.GetByOwnerAsync(ownerId);
        var discount = await GetDiscountAsync(discountId);
        var existingDiscounts = await _discounts.GetByOwnerInPeriodAsync(ownerId, period);
        _discountPlanning.PlanChange(discount, ownerId, ownerProducts, existingDiscounts, dto.ProductIds,
            dto.Percent, period, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteDiscountAsync(Guid ownerId, Guid discountId)
    {
        var discount = await GetDiscountAsync(discountId);
        discount.EnsureCanBeDeleted(ownerId, DateTime.UtcNow);
        _discounts.Remove(discount);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task EndDiscountEarlyAsync(Guid ownerId, Guid discountId)
    {
        var discount = await GetDiscountAsync(discountId);
        discount.EndEarly(ownerId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Discount> GetDiscountAsync(Guid discountId) => await _discounts.GetByIdAsync(discountId)
        ?? throw new NotFoundException("Popust ne postoji.");
}
