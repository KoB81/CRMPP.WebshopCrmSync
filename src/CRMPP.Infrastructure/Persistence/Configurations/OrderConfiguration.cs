using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.WebshopOrderId).HasMaxLength(100).IsRequired();
        builder.Property(o => o.OrderStatus).HasMaxLength(50).IsRequired();
        builder.Property(o => o.Currency).HasMaxLength(10).IsRequired();
        builder.Property(o => o.PaymentProvider).HasMaxLength(100);
        builder.Property(o => o.PaymentReference).HasMaxLength(200);
        builder.Property(o => o.SourceSystem).HasMaxLength(50);

        builder.Property(o => o.SubtotalAmount).HasPrecision(12, 2);
        builder.Property(o => o.ShippingAmount).HasPrecision(12, 2);
        builder.Property(o => o.DiscountAmount).HasPrecision(12, 2);
        builder.Property(o => o.TaxAmount).HasPrecision(12, 2);
        builder.Property(o => o.GrossTotal).HasPrecision(12, 2);
        builder.Property(o => o.RefundedTotal).HasPrecision(12, 2);
        builder.Property(o => o.NetTotal).HasPrecision(12, 2);

        builder.HasIndex(o => o.WebshopOrderId).IsUnique();
        builder.HasIndex(o => o.CustomerId).HasDatabaseName("idx_orders_customer_id");
        builder.HasIndex(o => o.OrderedAt).HasDatabaseName("idx_orders_ordered_at");
        builder.HasIndex(o => o.OrderStatus).HasDatabaseName("idx_orders_status");
        builder.HasIndex(o => o.SyncRunId).HasDatabaseName("idx_orders_sync_run");

        builder.HasMany(o => o.Items)
            .WithOne(i => i.Order)
            .HasForeignKey(i => i.OrderId);

        builder.HasMany(o => o.Refunds)
            .WithOne(r => r.Order)
            .HasForeignKey(r => r.OrderId);
    }
}
