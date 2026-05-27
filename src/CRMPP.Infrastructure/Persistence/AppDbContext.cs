using CRMPP.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CRMPP.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // Raw import staging
    public DbSet<RawWebshopOrder> RawWebshopOrders => Set<RawWebshopOrder>();
    public DbSet<RawWebshopRefund> RawWebshopRefunds => Set<RawWebshopRefund>();

    // Customer identity layer
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerIdentity> CustomerIdentities => Set<CustomerIdentity>();
    public DbSet<CustomerMergeCandidate> CustomerMergeCandidates => Set<CustomerMergeCandidate>();

    // Orders
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Refund> Refunds => Set<Refund>();

    // CRM sync state
    public DbSet<CrmCustomer> CrmCustomers => Set<CrmCustomer>();
    public DbSet<CrmSyncJob> CrmSyncJobs => Set<CrmSyncJob>();

    // Sync orchestration
    public DbSet<SyncRun> SyncRuns => Set<SyncRun>();
    public DbSet<SyncFailure> SyncFailures => Set<SyncFailure>();

    // Reporting snapshots
    public DbSet<ReportingDailySales> ReportingDailySales => Set<ReportingDailySales>();
    public DbSet<ReportingCustomerMetrics> ReportingCustomerMetrics => Set<ReportingCustomerMetrics>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
