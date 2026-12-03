using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetailRocket.Domain.Entities.Services;

namespace RetailRocket.Infrastructure.Persistence.Configurations.Services;

public class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.ToTable("password_reset_tokens", "service");
        builder.HasKey(t => t.token_id);
        builder.Property(t => t.token_id).ValueGeneratedNever();
        builder.Property(t => t.token_hash).HasColumnType("bytea").IsRequired();
        builder.HasIndex(t => t.token_hash).IsUnique();
        builder.HasIndex(t => t.user_id);
        builder.HasOne(t => t.user).WithMany().HasForeignKey(t => t.user_id).OnDelete(DeleteBehavior.Cascade);
        builder.Property(t => t.created_at).HasColumnType("timestamptz");
        builder.Property(t => t.expires_at).HasColumnType("timestamptz");
        builder.Property(t => t.used_at).HasColumnType("timestamptz");
    }
}