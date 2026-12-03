using RetailRocket.Domain.Entities.Services;
using RetailRocket.Domain.Entities.Shop;

namespace RetailRocket.Application.Interfaces.Services.PasswordResetTokens;

public interface IPasswordResetTokenRepository
{
    Task<bool> HasRecentTokenAsync(Guid userId, DateTimeOffset cutoff);
    Task CreateResetTokenAsync(PasswordResetToken token);
    Task DeleteUnusedTokensAsync(Guid id);
    Task<Guid?> ClaimUserFromTokenAsync(byte[] tokenHash, DateTimeOffset now);
    Task DeleteOtherTokensAsync(Guid userId, byte[] exceptHash);
    Task UpdatePassword(User user, string newPassword);
}