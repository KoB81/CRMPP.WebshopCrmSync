using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CRMPP.Infrastructure.Persistence.Configurations;

public class CustomerMergeCandidateConfiguration : IEntityTypeConfiguration<CustomerMergeCandidate>
{
    public void Configure(EntityTypeBuilder<CustomerMergeCandidate> builder)
    {
        builder.ToTable("customer_merge_candidates");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.MatchScore).HasPrecision(5, 2);
        builder.Property(m => m.MergeStatus).HasMaxLength(50).IsRequired();
        builder.Property(m => m.ReviewedBy).HasMaxLength(100);

        builder.HasIndex(m => m.MergeStatus).HasDatabaseName("idx_merge_candidates_status");

        // Two separate FK relationships to the same customers table
        builder.HasOne(m => m.CustomerA)
            .WithMany()
            .HasForeignKey(m => m.CustomerAId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.CustomerB)
            .WithMany()
            .HasForeignKey(m => m.CustomerBId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
