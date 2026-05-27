using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class SyncRunConfiguration : IEntityTypeConfiguration<SyncRun>
{
    public void Configure(EntityTypeBuilder<SyncRun> builder)
    {
        builder.ToTable("sync_runs");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.SyncType).HasMaxLength(50).IsRequired();
        builder.Property(s => s.SyncStatus).HasMaxLength(50).IsRequired();
        builder.Property(s => s.ErrorSummary).HasMaxLength(2000);

        builder.HasMany(s => s.Failures)
            .WithOne(f => f.SyncRun)
            .HasForeignKey(f => f.SyncRunId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
