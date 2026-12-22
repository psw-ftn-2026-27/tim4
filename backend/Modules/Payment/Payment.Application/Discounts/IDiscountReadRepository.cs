using Payment.Application.OwnerDiscounts;
using Shared.Domain;

namespace Payment.Application.Discounts;

public interface IDiscountReadRepository
{
    Task<PageResult<OwnerDiscountDto>> GetByOwnerAsync(Guid ownerId, DateTime now, int page, int pageSize);
}
