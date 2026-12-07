using Microsoft.EntityFrameworkCore;
using RetailRocket.Application.Interfaces.Shop;
using RetailRocket.Domain.Entities.Shop;
using RetailRocket.Infrastructure.Persistence;

namespace RetailRocket.Infrastructure.Repositories.Shop;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _dbContext;

    public ProductRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public async Task<IEnumerable<Product>> GetAllAsync() =>
        await _dbContext.Products
            .Include(p => p.item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .ToListAsync();
    
    public async Task<Product?> GetByIdAsync(Guid id) => 
        await _dbContext.Products
            .Include(p => p.item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .FirstOrDefaultAsync(p => p.product_id == id);

    public async Task<Product?> GetByNameAsync(string productName) =>
        await _dbContext.Products
            .Include(p => p.item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .FirstOrDefaultAsync(p => p.name == productName);
    
    public async Task<IEnumerable<Product>> GetByItemIdsAsync(IEnumerable<int> itemIds)
    {
        var ids = itemIds.ToList();
        return await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .Where(p => ids.Contains(p.item_id) && p.item.available)
            .ToListAsync();
    }

    public async Task<IEnumerable<Product>> GetAllAvailableProductsAsync(IEnumerable<int> itemIds) =>
        await _dbContext.Products
            .Include(p => p.item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .Where(p => itemIds.Contains(p.item_id) && p.item.available == true)
            .ToListAsync();

    public async Task AddAsync(Product product)
    {
        await _dbContext.Products.AddAsync(product);
        await _dbContext.SaveChangesAsync();
    }

    public async Task UpdateAsync(Product product)
    {
        _dbContext.Products.Update(product);
        await _dbContext.SaveChangesAsync();
    }
    
    public async Task DeleteAsync(Guid id)
    {
        var product = await GetByIdAsync(id);
        if (product is null) return;
        _dbContext.Products.Remove(product);
        await _dbContext.SaveChangesAsync();
    }
}