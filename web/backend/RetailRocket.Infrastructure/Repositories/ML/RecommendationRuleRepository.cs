using Microsoft.EntityFrameworkCore;
using RetailRocket.Application.Interfaces.ML;
using RetailRocket.Domain.Entities.ML;
using RetailRocket.Domain.Entities.Services;
using RetailRocket.Infrastructure.Persistence;

namespace RetailRocket.Infrastructure.Repositories.ML;

public class RecommendationRuleRepository : IRecommendationRuleRepository
{
    private readonly AppDbContext _dbContext;
    
    public RecommendationRuleRepository(AppDbContext context)
    {
        _dbContext = context;
    }

    public async Task<RecommendationRule?> GetByIdAsync(Guid id) =>
        await _dbContext.RecommendationRules
            .Include(rr => rr.if_item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .Include(rr => rr.then_item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .FirstOrDefaultAsync(rr => rr.rule_id == id);

    public async Task<IEnumerable<RecommendationRule>> GetAllAsync() =>
        await _dbContext.RecommendationRules
            .Include(rr => rr.if_item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .Include(rr => rr.then_item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .ToListAsync();
    
    public async Task<IEnumerable<RecommendationRule>> GetByIfItemIdAsync(int ifItemId) =>
        await _dbContext.RecommendationRules
            .Include(rr => rr.if_item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .Include(rr => rr.then_item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .Where(rr => rr.if_item_id == ifItemId)
            .ToListAsync();
    
    public async Task<IEnumerable<RecommendationRule>> GetByThenItemIdAsync(int thenItemId) =>
        await _dbContext.RecommendationRules
            .Include(rr => rr.if_item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .Include(rr => rr.then_item).ThenInclude(i => i.category).ThenInclude(c => c.parent_category)
            .Where(rr => rr.then_item_id == thenItemId)
            .ToListAsync();
    
    public async Task<IEnumerable<RecommendationRule>> GetTopByIfItemIdAsync(int ifItemId, double minLift, int take) =>
        await _dbContext.RecommendationRules
            .AsNoTracking()
            .Where(rr => rr.if_item_id == ifItemId && rr.then_item_id != ifItemId && rr.lift > minLift)
            .OrderByDescending(rr => rr.lift)
            .ThenByDescending(rr => rr.confidence)
            .Take(take)
            .ToListAsync();

    public async Task<List<RecommendedItemScore>> GetRankedItemsForCartAsync(
        IReadOnlyCollection<int> cartItemIds, double minLift, int take)
    {
        if (cartItemIds.Count == 0) return [];

        return await _dbContext.RecommendationRules
            .Where(r => cartItemIds.Contains(r.if_item_id)
                        && !cartItemIds.Contains(r.then_item_id)
                        && r.lift >= minLift)
            .GroupBy(r => r.then_item_id)
            .OrderByDescending(g => g.Max(r => r.lift))
            .ThenByDescending(g => g.Select(r => r.if_item_id).Distinct().Count())
            .Take(take * 4)
            .Select(g => new RecommendedItemScore(
                g.Key,
                g.Max(r => r.lift),
                g.Select(r => r.if_item_id).Distinct().Count()))
            .ToListAsync();
    }

    public async Task AddAsync(RecommendationRule recommendationRule)
    {
        await _dbContext.RecommendationRules.AddAsync(recommendationRule);
        await _dbContext.SaveChangesAsync();
    }

    public Task UpdateAsync(RecommendationRule recommendationRule)
    {
        _dbContext.RecommendationRules.Update(recommendationRule);
        return _dbContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var recommendationRule = await GetByIdAsync(id);
        if (recommendationRule is null) return;
        _dbContext.RecommendationRules.Remove(recommendationRule);
        await _dbContext.SaveChangesAsync();
    }
}