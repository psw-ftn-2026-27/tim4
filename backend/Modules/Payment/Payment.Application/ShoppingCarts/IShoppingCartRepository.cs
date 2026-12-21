using Payment.Domain.ShoppingCarts;

namespace Payment.Application.ShoppingCarts;

public interface IShoppingCartRepository
{
    Task<ShoppingCart?> GetByUserIdAsync(Guid userId);
    Task<List<ShoppingCart>> GetByProductIdsAsync(IReadOnlyCollection<Guid> productIds);
    void Add(ShoppingCart cart);
}
