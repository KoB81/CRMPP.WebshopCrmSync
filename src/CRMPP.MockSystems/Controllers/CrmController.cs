using Microsoft.AspNetCore.Mvc;

namespace CRMPP.MockSystems.Controllers;

[ApiController]
[Route("api/crm")]
public class CrmController : ControllerBase
{
    // In-memory store simulates a CRM system — intentionally simple
    private static readonly Dictionary<string, CrmContactRecord> _contacts = new();

    [HttpPost("contacts")]
    public IActionResult UpsertContact([FromBody] CrmContactRequest request)
    {
        var contactId = request.CrmContactId ?? $"crm_{Guid.NewGuid():N}";

        _contacts[contactId] = new CrmContactRecord(
            contactId, request.Email, request.FirstName, request.LastName,
            request.Phone, request.LifecycleStage, request.TotalRevenue,
            request.OrderCount, request.LastOrderDate);

        return Ok(new { contactId });
    }

    [HttpPatch("contacts/{contactId}/lifecycle")]
    public IActionResult UpdateLifecycleStage(string contactId, [FromBody] LifecycleStageRequest request)
    {
        if (!_contacts.TryGetValue(contactId, out var existing))
            return NotFound();

        _contacts[contactId] = existing with { LifecycleStage = request.Stage };
        return Ok(new { contactId, lifecycleStage = request.Stage });
    }

    [HttpGet("contacts")]
    public IActionResult GetContacts() => Ok(_contacts.Values);
}

public record CrmContactRequest(
    string? CrmContactId,
    string Email,
    string FirstName,
    string LastName,
    string? Phone,
    string LifecycleStage,
    decimal TotalRevenue,
    int OrderCount,
    DateTime? LastOrderDate
);

public record LifecycleStageRequest(string Stage);

public record CrmContactRecord(
    string ContactId,
    string Email,
    string FirstName,
    string LastName,
    string? Phone,
    string LifecycleStage,
    decimal TotalRevenue,
    int OrderCount,
    DateTime? LastOrderDate
);
