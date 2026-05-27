using CRMPP.Domain.Entities;
using CRMPP.Domain.Interfaces;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CRMPP.Infrastructure.Repositories;

public class CustomerRepository : IRepository<Customer>
{
    private readonly AppDbContext _dbContext;

    public CustomerRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _dbContext.Customers.FindAsync([id], cancellationToken);

    public async Task<IEnumerable<Customer>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _dbContext.Customers.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.NormalizedEmail == email.Trim().ToLowerInvariant(), cancellationToken);

    public async Task<Customer?> GetByWebshopIdAsync(string webshopCustomerId, CancellationToken cancellationToken = default)
        => await _dbContext.CustomerIdentities
            .Where(ci => ci.SourceSystem == "webshop" && ci.ExternalCustomerId == webshopCustomerId)
            .Select(ci => ci.Customer)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddAsync(Customer entity, CancellationToken cancellationToken = default)
        => await _dbContext.Customers.AddAsync(entity, cancellationToken);

    public void Update(Customer entity) => _dbContext.Customers.Update(entity);

    public void Remove(Customer entity) => _dbContext.Customers.Remove(entity);
}
