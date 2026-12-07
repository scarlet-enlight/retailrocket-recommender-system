using Microsoft.EntityFrameworkCore;
using RetailRocket.Application.Interfaces.Shop;
using RetailRocket.Domain.Entities.Shop;
using RetailRocket.Infrastructure.Persistence;

namespace RetailRocket.Infrastructure.Repositories.Shop;

public class CartRepository : ICartRepository
{
    private readonly AppDbContext _dbContext;
    
    public CartRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Cart?> GetByIdAsync(Guid id) => 
        await  _dbContext.Carts
            .Include(c => c.user)
            .Include(c => c.product).ThenInclude(p => p.item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .FirstOrDefaultAsync(c => c.cart_id == id);
    
    public async Task<IEnumerable<Cart>> GetByUserIdAsync(Guid id) =>
        await  _dbContext.Carts
            .Include(c => c.user)
            .Include(c => c.product).ThenInclude(p => p.item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .Where(c => c.user_id == id)
            .ToListAsync();
    
    public async Task<List<int>> GetItemIdsByUserAsync(Guid userId) =>
        await (from c in _dbContext.Carts
                join p in _dbContext.Products on c.product_id equals p.product_id
                where c.user_id == userId
                select p.item_id)
            .Distinct()
            .ToListAsync();

    public async Task AddAsync(Cart cart)
    {
        await _dbContext.Carts.AddAsync(cart);
        await _dbContext.SaveChangesAsync();
    }

    public async Task UpdateAsync(Cart cart)
    {
        _dbContext.Carts.Update(cart);
        await _dbContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var cart = await GetByIdAsync(id);
        if (cart is null) return;
        _dbContext.Carts.Remove(cart);
        await _dbContext.SaveChangesAsync();
    }
}