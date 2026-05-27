using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class RawWebshopOrderConfiguration : IEntityTypeConfiguration<RawWebshopOrder>
{
    public void Configure(EntityTypeBuilder<RawWebshopOrder> builder)
    {
        builder.ToTable("raw_webshop_orders");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.WebshopOrderId).HasMaxLength(100).IsRequired();
        builder.Property(r => r.SourceSystem).HasMaxLength(50);

        // Store raw payload as JSONB — queryable but schema-free
        builder.Property(r => r.Payload).HasColumnType("jsonb").IsRequired();

        builder.HasIndex(r => r.WebshopOrderId).IsUnique();
        builder.HasIndex(r => r.ProcessedAt).HasDatabaseName("idx_raw_orders_processed");
    }
}
