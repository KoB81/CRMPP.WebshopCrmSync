using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class CustomerIdentityConfiguration : IEntityTypeConfiguration<CustomerIdentity>
{
    public void Configure(EntityTypeBuilder<CustomerIdentity> builder)
    {
        builder.ToTable("customer_identities");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.SourceSystem).HasMaxLength(50).IsRequired();
        builder.Property(i => i.ExternalCustomerId).HasMaxLength(100);
        builder.Property(i => i.OriginalEmail).HasMaxLength(256);
        builder.Property(i => i.NormalizedEmail).HasMaxLength(256);
        builder.Property(i => i.OriginalPhone).HasMaxLength(50);
        builder.Property(i => i.NormalizedPhone).HasMaxLength(50);
        builder.Property(i => i.IdentityConfidence).HasPrecision(5, 2);

        builder.HasIndex(i => i.CustomerId).HasDatabaseName("idx_customer_identities_customer");
        builder.HasIndex(i => i.NormalizedEmail).HasDatabaseName("idx_customer_identities_email");
    }
}
