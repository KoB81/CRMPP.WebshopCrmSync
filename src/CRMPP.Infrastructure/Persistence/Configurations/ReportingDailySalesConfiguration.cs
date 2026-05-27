using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class ReportingDailySalesConfiguration : IEntityTypeConfiguration<ReportingDailySales>
{
    public void Configure(EntityTypeBuilder<ReportingDailySales> builder)
    {
        builder.ToTable("reporting_daily_sales");
        builder.HasKey(r => r.Id);

        // DateOnly maps to PostgreSQL date column
        builder.Property(r => r.ReportDate).HasColumnType("date");

        builder.Property(r => r.GrossRevenue).HasPrecision(12, 2);
        builder.Property(r => r.RefundedAmount).HasPrecision(12, 2);
        builder.Property(r => r.NetRevenue).HasPrecision(12, 2);
        builder.Property(r => r.AverageOrderValue).HasPrecision(12, 2);

        builder.HasIndex(r => r.ReportDate).IsUnique();
    }
}
