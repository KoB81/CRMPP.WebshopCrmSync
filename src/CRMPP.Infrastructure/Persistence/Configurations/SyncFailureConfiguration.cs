using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class SyncFailureConfiguration : IEntityTypeConfiguration<SyncFailure>
{
    public void Configure(EntityTypeBuilder<SyncFailure> builder)
    {
        builder.ToTable("sync_failures");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.EntityType).HasMaxLength(50).IsRequired();
        builder.Property(f => f.ExternalReference).HasMaxLength(200);
        builder.Property(f => f.FailureStage).HasMaxLength(50);
        builder.Property(f => f.ErrorMessage).HasMaxLength(2000).IsRequired();

        builder.HasIndex(f => f.Resolved).HasDatabaseName("idx_sync_failures_resolved");
        builder.HasIndex(f => f.SyncRunId).HasDatabaseName("idx_sync_failures_run");
    }
}
