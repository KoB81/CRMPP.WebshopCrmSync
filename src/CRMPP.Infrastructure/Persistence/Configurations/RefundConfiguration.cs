using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class RefundConfiguration : IEntityTypeConfiguration<Refund>
{
    public void Configure(EntityTypeBuilder<Refund> builder)
    {
        builder.ToTable("refunds");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.WebshopRefundId).HasMaxLength(100).IsRequired();
        builder.Property(r => r.RefundReason).HasMaxLength(200);
        builder.Property(r => r.RefundAmount).HasPrecision(12, 2);

        builder.HasIndex(r => r.WebshopRefundId).IsUnique();
        builder.HasIndex(r => r.OrderId).HasDatabaseName("idx_refunds_order_id");
    }
}
