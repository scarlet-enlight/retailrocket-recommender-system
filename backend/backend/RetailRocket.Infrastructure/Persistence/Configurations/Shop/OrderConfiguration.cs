using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetailRocket.Domain.Entities.Shop;

namespace RetailRocket.Infrastructure.Persistence.Configurations.Shop;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders", "shop");
        builder.HasKey(o => o.order_id);
        builder.Property(o => o.order_id).HasColumnType("uuid").ValueGeneratedOnAdd();
        builder.HasOne(o => o.user).WithMany().HasForeignKey(o => o.user_id);
        builder.Property(o => o.created_at).HasDefaultValueSql("NOW()").Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
        builder.Property(o => o.total).HasColumnType("decimal(10,2)");
        builder.Navigation(o => o.items).UsePropertyAccessMode(PropertyAccessMode.Field);

    }
}