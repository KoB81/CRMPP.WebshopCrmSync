using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class CrmCustomerConfiguration : IEntityTypeConfiguration<CrmCustomer>
{
    public void Configure(EntityTypeBuilder<CrmCustomer> builder)
    {
        builder.ToTable("crm_customers");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.CrmCustomerId).HasMaxLength(100).IsRequired();
        builder.Property(c => c.CrmLifecycleStage).HasMaxLength(50);
        builder.Property(c => c.SyncStatus).HasMaxLength(50).IsRequired();
        builder.Property(c => c.LastSyncError).HasMaxLength(2000);

        builder.HasIndex(c => c.CustomerId).HasDatabaseName("idx_crm_customers_customer_id");
    }
}
