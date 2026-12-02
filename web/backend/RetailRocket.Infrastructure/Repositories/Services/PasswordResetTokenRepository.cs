using Microsoft.EntityFrameworkCore;
using RetailRocket.Application.Interfaces.Services.PasswordResetTokens;
using RetailRocket.Application.Interfaces.Services.Security;
using RetailRocket.Domain.Entities.Services;
using RetailRocket.Domain.Entities.Shop;
using RetailRocket.Infrastructure.Persistence;

namespace RetailRocket.Infrastructure.Repositories.Services;

public class PasswordResetTokenRepository : IPasswordResetTokenRepository
{
    private readonly AppDbContext _dbContext;
    private readonly IPasswordHasherService _passwordHasherService;

    public PasswordResetTokenRepository(AppDbContext dbContext, IPasswordHasherService passwordHasherService)
    {
        _dbContext = dbContext;
        _passwordHasherService = passwordHasherService;
    }

    public async Task<bool> HasRecentTokenAsync(Guid userId, DateTimeOffset cutoff) =>
        await _dbContext.PasswordResetTokens.
            AnyAsync(t => t.user_id == userId && t.created_at > cutoff);

    public async Task CreateResetTokenAsync(PasswordResetToken token)
    {
        _dbContext.PasswordResetTokens.Add(token);
        await _dbContext.SaveChangesAsync();
    }

    public async Task DeleteUnusedTokensAsync(Guid userId) =>
        await _dbContext.PasswordResetTokens.Where(t => t.user_id == userId && t.used_at == null)
            .ExecuteDeleteAsync();

    public async Task<Guid?> ClaimUserFromTokenAsync(byte[] tokenHash, DateTimeOffset now)
    {
        var claimed = await _dbContext.PasswordResetTokens
            .Where(t => t.token_hash == tokenHash && t.used_at == null && t.expires_at > now)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.used_at, now));

        if (claimed != 1) return null;

        return await _dbContext.PasswordResetTokens
            .Where(t => t.token_hash == tokenHash)
            .Select(t => t.user_id)
            .SingleAsync();
    }

    public async Task DeleteOtherTokensAsync(Guid userId, byte[] exceptHash) =>
        await _dbContext.PasswordResetTokens
            .Where(t => t.user_id == userId && t.token_hash != exceptHash)
            .ExecuteDeleteAsync();

    public async Task UpdatePassword(User user, string newPassword)
    {
        user.UpdatePassword(_passwordHasherService.Hash(newPassword));
        await _dbContext.SaveChangesAsync();
    }
}