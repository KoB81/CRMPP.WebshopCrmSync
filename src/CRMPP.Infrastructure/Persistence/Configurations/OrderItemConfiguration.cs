using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Sku).HasMaxLength(100);
        builder.Property(i => i.ProductName).HasMaxLength(300);
        builder.Property(i => i.UnitPrice).HasPrecision(12, 2);
        builder.Property(i => i.TaxRate).HasPrecision(5, 2);
        builder.Property(i => i.LineTotal).HasPrecision(12, 2);

        builder.HasIndex(i => i.OrderId).HasDatabaseName("idx_order_items_order_id");
    }
}
