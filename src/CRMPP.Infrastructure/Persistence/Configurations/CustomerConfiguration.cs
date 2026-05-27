using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.PrimaryEmail).HasMaxLength(256);
        builder.Property(c => c.NormalizedEmail).HasMaxLength(256);
        builder.Property(c => c.FirstName).HasMaxLength(100);
        builder.Property(c => c.LastName).HasMaxLength(100);
        builder.Property(c => c.FullName).HasMaxLength(200);
        builder.Property(c => c.PhoneOriginal).HasMaxLength(50);
        builder.Property(c => c.PhoneNormalized).HasMaxLength(50);
        builder.Property(c => c.CountryCode).HasMaxLength(10);
        builder.Property(c => c.City).HasMaxLength(100);
        builder.Property(c => c.PostalCode).HasMaxLength(20);
        builder.Property(c => c.LifecycleStage).HasMaxLength(50).IsRequired();

        builder.Property(c => c.GrossRevenue).HasPrecision(12, 2);
        builder.Property(c => c.RefundedAmount).HasPrecision(12, 2);
        builder.Property(c => c.NetRevenue).HasPrecision(12, 2);

        builder.HasIndex(c => c.NormalizedEmail).HasDatabaseName("idx_customers_normalized_email");
        builder.HasIndex(c => c.PhoneNormalized).HasDatabaseName("idx_customers_phone_normalized");
        builder.HasIndex(c => c.LifecycleStage).HasDatabaseName("idx_customers_lifecycle_stage");

        builder.HasMany(c => c.Identities)
            .WithOne(i => i.Customer)
            .HasForeignKey(i => i.CustomerId);

        builder.HasMany(c => c.Orders)
            .WithOne(o => o.Customer)
            .HasForeignKey(o => o.CustomerId);

        builder.HasMany(c => c.CrmRecords)
            .WithOne(cr => cr.Customer)
            .HasForeignKey(cr => cr.CustomerId);

        builder.HasMany(c => c.Metrics)
            .WithOne(m => m.Customer)
            .HasForeignKey(m => m.CustomerId);
    }
}
