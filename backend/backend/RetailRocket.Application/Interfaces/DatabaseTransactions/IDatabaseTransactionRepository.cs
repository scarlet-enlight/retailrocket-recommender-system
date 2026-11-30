namespace RetailRocket.Application.Interfaces.DatabaseTransactions;

public interface IDatabaseTransactionRepository
{
    public Task BeginTransactionAsync();
    public Task FinishSuccessfullyTransactionAsync();
    public Task RollbackTransactionAsync();
}