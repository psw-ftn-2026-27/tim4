using Payment.Application.Products;
using Payment.Domain.Discounts;

namespace Payment.Application.OwnerDiscounts;

public sealed record OwnerDiscountDto(Guid Id, List<OwnerProductDto> Products, int Percent, DateOnly FirstDay,
    DateOnly LastDay, DiscountStatus Status);
