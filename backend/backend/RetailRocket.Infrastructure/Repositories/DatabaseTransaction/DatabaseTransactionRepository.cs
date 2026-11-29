using RetailRocket.Application.Interfaces.DatabaseTransactions;
using RetailRocket.Infrastructure.Persistence;

namespace RetailRocket.Infrastructure.Repositories.DatabaseTransaction;

public class DatabaseTransactionRepository : IDatabaseTransactionRepository
{
    private readonly AppDbContext _dbContext;
    
    public DatabaseTransactionRepository(AppDbContext dbContext) =>
        _dbContext = dbContext;
    
    public async Task BeginTransactionAsync() =>
        await _dbContext.Database.BeginTransactionAsync();

    public async Task FinishSuccessfullyTransactionAsync() =>
        await _dbContext.Database.CommitTransactionAsync();

    public async Task RollbackTransactionAsync() =>
        await _dbContext.Database.RollbackTransactionAsync();
}