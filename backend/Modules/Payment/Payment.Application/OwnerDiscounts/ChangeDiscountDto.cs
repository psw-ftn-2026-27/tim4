namespace Payment.Application.OwnerDiscounts;

public sealed record ChangeDiscountDto(List<Guid> ProductIds, int Percent, DateOnly FirstDay, DateOnly LastDay);
