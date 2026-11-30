using RetailRocket.Application.Services.ML;
using RetailRocket.Application.Services.Shop;
using RetailRocket.Domain.Entities.Shop;

namespace RetailRocket.Application.Services.Recommendation;

public class ProductRecommendationService
{
    private const double MinLift = 1.0;

    private readonly RecommendationRuleService _ruleService;
    private readonly ProductService _productService;

    public ProductRecommendationService(RecommendationRuleService ruleService, ProductService productService)
    {
        _ruleService = ruleService;
        _productService = productService;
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
}