using MailKit.Search;
using RetailRocket.Application.Services.ML;
using RetailRocket.Application.Services.Shop;
using RetailRocket.Domain.Entities.Shop;

namespace RetailRocket.Application.Services.Recommendation;

public class ProductRecommendationService
{
    private const double MinLift = 1.0;

    private readonly RecommendationRuleService _ruleService;
    private readonly ProductService _productService;
    private readonly CartService _cartService;

    public ProductRecommendationService(RecommendationRuleService ruleService, ProductService productService, CartService cartService)
    {
        _ruleService = ruleService;
        _productService = productService;
        _cartService = cartService;
    }

    public async Task<IReadOnlyList<Product>> GetForProductAsync(Product product, int limit)
    {
        var rules = await _ruleService.GetTopRecommendationRulesAsync(product.item_id, MinLift, limit * 3);

        var rankedItemIds = rules.Select(r => r.then_item_id).Distinct().ToList();
        if (rankedItemIds.Count == 0) return Array.Empty<Product>();

        var products = await _productService.GetProductsByItemIdsAsync(rankedItemIds);
        var byItem = products
            .Where(p => p.product_id != product.product_id)
            .GroupBy(p => p.item_id)
            .ToDictionary(g => g.Key, g => g.First());

        return rankedItemIds
            .Where(byItem.ContainsKey)
            .Select(id => byItem[id])
            .Take(limit)
            .ToList();
    }

    public async Task<List<Product>> GetRecommendedForItemsAsync(IReadOnlyCollection<int> cartItemIds, double minLift, int take)
    {
        if (cartItemIds.Count == 0) return [];

        var ranked = await _ruleService.GetRankedItemsForCartAsync(cartItemIds, minLift, take);
        var itemIds = ranked.Select(x => x.ItemId).ToList();
        var products = await _productService.GetAvailableProductsAsync(itemIds);
        var rank = ranked.Select((x, i) => (x.ItemId, i)).ToDictionary(t => t.ItemId, t => t.i);
        return products.GroupBy(p => p.item_id).Select(g => g.First())
            .OrderBy(p => rank[p.item_id]).Take(take).ToList();
    }
    
    public async Task<List<Product>> GetForCartAsync(Guid userId, double minLift, int take)
    {
        var itemIds = await _cartService.GetItemIdsByUserAsync(userId);
        return await GetRecommendedForItemsAsync(itemIds, minLift, take);
    }
}