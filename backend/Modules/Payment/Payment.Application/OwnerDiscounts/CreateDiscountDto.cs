namespace Payment.Application.OwnerDiscounts;

public sealed record CreateDiscountDto(List<Guid> ProductIds, int Percent, DateOnly FirstDay, DateOnly LastDay);
