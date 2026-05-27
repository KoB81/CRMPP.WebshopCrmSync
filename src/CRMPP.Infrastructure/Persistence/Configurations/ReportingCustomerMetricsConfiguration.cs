using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class ReportingCustomerMetricsConfiguration : IEntityTypeConfiguration<ReportingCustomerMetrics>
{
    public void Configure(EntityTypeBuilder<ReportingCustomerMetrics> builder)
    {
        builder.ToTable("reporting_customer_metrics");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.TotalRevenue).HasPrecision(12, 2);
        builder.Property(m => m.RefundedAmount).HasPrecision(12, 2);
        builder.Property(m => m.NetRevenue).HasPrecision(12, 2);
        builder.Property(m => m.AverageOrderValue).HasPrecision(12, 2);
        builder.Property(m => m.CustomerSegment).HasMaxLength(50);

        builder.HasIndex(m => m.CustomerId).HasDatabaseName("idx_reporting_customer_metrics");
    }
}
