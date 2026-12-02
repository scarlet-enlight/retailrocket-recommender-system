using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetailRocket.Domain.Entities.Shop;

namespace RetailRocket.Infrastructure.Persistence.Configurations.Shop;

public class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.ToTable("cart", "shop");
        builder.HasKey(c => c.cart_id);
        builder.Property(c => c.cart_id).HasColumnType("uuid").ValueGeneratedOnAdd();
        builder.HasOne(c => c.user).WithMany().HasForeignKey(c => c.user_id);
        builder.HasOne(c => c.product).WithMany().HasForeignKey(c => c.product_id);
        builder.Property(c => c.quantity).HasDefaultValue(1);
        builder.Property(c => c.added_at).HasDefaultValueSql("NOW()").Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
    }
}