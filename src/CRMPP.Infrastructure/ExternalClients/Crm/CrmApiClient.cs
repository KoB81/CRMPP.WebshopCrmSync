using System.Net.Http.Json;
using CRMPP.Application.Interfaces;
using CRMPP.Application.Sync.Dtos;
using Microsoft.Extensions.Logging;

namespace CRMPP.Infrastructure.ExternalClients.Crm;

public class CrmApiClient : ICrmClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CrmApiClient> _logger;

    public CrmApiClient(HttpClient httpClient, ILogger<CrmApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<string?> UpsertContactAsync(CrmContactDto contact, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/crm/contacts", new
        {
            crmContactId = contact.CrmContactId,
            email = contact.Email,
            firstName = contact.FirstName,
            lastName = contact.LastName,
            phone = contact.Phone,
            lifecycleStage = contact.LifecycleStage,
            totalRevenue = contact.TotalRevenue,
            orderCount = contact.OrderCount,
            lastOrderDate = contact.LastOrderDate
        }, cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<CrmUpsertResponse>(cancellationToken: cancellationToken);
        return result?.ContactId;
    }

    public async Task UpdateLifecycleStageAsync(string crmContactId, string stage, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PatchAsJsonAsync(
            $"/api/crm/contacts/{crmContactId}/lifecycle",
            new { stage },
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    private record CrmUpsertResponse(string ContactId);
}
