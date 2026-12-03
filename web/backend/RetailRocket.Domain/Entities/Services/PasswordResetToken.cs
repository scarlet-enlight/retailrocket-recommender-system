using RetailRocket.Domain.Entities.Shop;

namespace RetailRocket.Domain.Entities.Services;

public class PasswordResetToken
{
    public Guid token_id { get; set; }
    public Guid user_id { get; set; }
    public User? user { get; set; }
    public byte[] token_hash { get; set; } = [];
    public DateTimeOffset created_at { get; set; }
    public DateTimeOffset expires_at { get; set; }
    public DateTimeOffset? used_at { get; set; }
}