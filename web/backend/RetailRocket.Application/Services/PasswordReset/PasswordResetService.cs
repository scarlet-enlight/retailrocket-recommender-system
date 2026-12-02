using RetailRocket.Application.Interfaces.DatabaseTransactions;
using RetailRocket.Application.Interfaces.Services.PasswordResetTokens;
using RetailRocket.Application.Interfaces.Shop;
using RetailRocket.Application.Services.HashGen;
using RetailRocket.Domain.Entities.Services;

namespace RetailRocket.Application.Services.PasswordReset;

public class PasswordResetService
{
    private readonly IPasswordResetTokenRepository _tokenRepository;
    private readonly IDatabaseTransactionRepository _dbTransactionRepository;
    private readonly IUserRepository _userRepository;
    private readonly HashGeneratorService _hash;

    private static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);

    public PasswordResetService(
        IPasswordResetTokenRepository tokenRepository,
        IDatabaseTransactionRepository dbTransactionRepository,
        IUserRepository userRepository,
        HashGeneratorService hash)
    {
        _tokenRepository = tokenRepository;
        _dbTransactionRepository = dbTransactionRepository;
        _userRepository = userRepository;
        _hash = hash;
    }

    public async Task<string?> CreateTokenAsync(Guid userId)
    {
        var now = DateTimeOffset.UtcNow;
        var cutoff = now - Cooldown;
        
        var requestedRecently = await _tokenRepository.HasRecentTokenAsync(userId, cutoff);
        if (requestedRecently) return null;
        
        await _tokenRepository.DeleteUnusedTokensAsync(userId);

        var token = _hash.GenerateToken();
        PasswordResetToken prt = new PasswordResetToken
        {
            token_id = Guid.NewGuid(),
            user_id = userId,
            token_hash = _hash.HashData(token),
            created_at = now,
            expires_at = now + TokenLifetime
        };
        await _tokenRepository.CreateResetTokenAsync(prt);
        return token;
    }

    public async Task<bool> ResetPasswordAsync(string token, string newPassword)
    {
        var hash = _hash.HashData(token);
        var now = DateTimeOffset.UtcNow;

        await _dbTransactionRepository.BeginTransactionAsync();
        
        var claimedUserId = await _tokenRepository.ClaimUserFromTokenAsync(hash, now);
        if (claimedUserId == null) return false;
        
        var user = await _userRepository.GetByIdAsync(claimedUserId.Value);
        if (user is null) return false;
        
        await _tokenRepository.UpdatePassword(user, newPassword);
        await _tokenRepository.DeleteOtherTokensAsync(user.user_id, hash);
        await _dbTransactionRepository.FinishSuccessfullyTransactionAsync();
        return true;
    }
}