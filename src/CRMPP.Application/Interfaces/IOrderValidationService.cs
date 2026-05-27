using CRMPP.Application.Sync.Dtos;
using CRMPP.Application.Validation;

namespace CRMPP.Application.Interfaces;

public interface IOrderValidationService
{
    /// <summary>
    /// Validates a <see cref="WebshopOrderDto"/> before it enters the sync pipeline.
    /// <para>
    /// Returns <c>IsValid = false</c> for critical errors that should create a <c>SyncFailure</c>
    /// and skip the record. Non-critical warnings are included in <c>Errors</c> but do not fail validation.
    /// </para>
    /// Pure — no database access.
    /// </summary>
    OrderValidationResult Validate(WebshopOrderDto order);
}
