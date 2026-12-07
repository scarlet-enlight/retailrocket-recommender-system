using RetailRocket.Domain.Entities.Shop;

namespace RetailRocket.Application.Interfaces.Shop;

public interface IProductRepository : IRepository<Product, Guid>
{
    Task<IEnumerable<Product>> GetAllAsync();
    Task<Product?> GetByNameAsync(string productName);
    Task<IEnumerable<Product>> GetByItemIdsAsync(IEnumerable<int> itemIds);
    Task<IEnumerable<Product>> GetAllAvailableProductsAsync(IEnumerable<int> itemIds);
    Task UpdateAsync(Product product);
}