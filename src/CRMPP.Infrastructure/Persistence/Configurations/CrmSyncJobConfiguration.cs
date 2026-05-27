using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class CrmSyncJobConfiguration : IEntityTypeConfiguration<CrmSyncJob>
{
    public void Configure(EntityTypeBuilder<CrmSyncJob> builder)
    {
        builder.ToTable("crm_sync_jobs");
        builder.HasKey(j => j.Id);

        builder.Property(j => j.SyncAction).HasMaxLength(50).IsRequired();
        builder.Property(j => j.SyncStatus).HasMaxLength(50).IsRequired();
        builder.Property(j => j.ErrorMessage).HasMaxLength(2000);

        builder.HasIndex(j => j.CustomerId).HasDatabaseName("idx_crm_sync_jobs_customer_id");
        builder.HasIndex(j => j.SyncStatus).HasDatabaseName("idx_crm_sync_jobs_status");
    }
}
