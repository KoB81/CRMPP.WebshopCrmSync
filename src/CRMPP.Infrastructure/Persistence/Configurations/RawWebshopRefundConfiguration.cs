using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class RawWebshopRefundConfiguration : IEntityTypeConfiguration<RawWebshopRefund>
{
    public void Configure(EntityTypeBuilder<RawWebshopRefund> builder)
    {
        builder.ToTable("raw_webshop_refunds");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.WebshopRefundId).HasMaxLength(100).IsRequired();
        builder.Property(r => r.WebshopOrderId).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Payload).HasColumnType("jsonb").IsRequired();

        builder.HasIndex(r => r.WebshopRefundId).IsUnique();
        builder.HasIndex(r => r.ProcessedAt).HasDatabaseName("idx_raw_refunds_processed");
    }
}
