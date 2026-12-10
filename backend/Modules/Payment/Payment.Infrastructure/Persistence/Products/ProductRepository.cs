using Microsoft.EntityFrameworkCore;
using Payment.Application.Products;
using Payment.Domain.Products;

namespace Payment.Infrastructure.Persistence.Products;

internal sealed class ProductRepository : IProductRepository
{
    public Task<List<Product>> GetByIdsAsync(IReadOnlyCollection<Guid> productIds) =>
        _dbContext.Products.Where(product => productIds.Contains(product.Id)).ToListAsync();
    private readonly PaymentDbContext _dbContext;

    public ProductRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Product?> GetByEntityIdAsync(Guid entityId) => _dbContext.Products
        .SingleOrDefaultAsync(product => product.EntityId == entityId);

    public Task<List<Product>> GetByEntityIdsAsync(IReadOnlyCollection<Guid> entityIds) =>
        _dbContext.Products.Where(product => entityIds.Contains(product.EntityId)).ToListAsync();

    public Task<List<Product>> GetByOwnerAsync(Guid ownerId) => _dbContext.Products
        .Where(product => product.OwnerId == ownerId).ToListAsync();

    public void Add(Product product) => _dbContext.Products.Add(product);
}
