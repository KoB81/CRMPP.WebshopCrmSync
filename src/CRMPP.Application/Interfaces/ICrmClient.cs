using CRMPP.Application.Sync.Dtos;

namespace CRMPP.Application.Interfaces;

public interface ICrmClient
{
    Task<string?> UpsertContactAsync(CrmContactDto contact, CancellationToken cancellationToken = default);
    Task UpdateLifecycleStageAsync(string crmContactId, string stage, CancellationToken cancellationToken = default);
}
