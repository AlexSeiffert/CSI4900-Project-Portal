namespace API.DTOs;

/// <summary>
/// A shared response base containing an identifier and creation and update timestamps.
/// </summary>
/// <remarks>
/// Inherited by project and inquiry response DTOs; not returned as a standalone endpoint response.
/// </remarks>
/// <typeparam name="TId">The identifier type used by the derived response DTO.</typeparam>
public abstract class AuditableDto<TId> : BaseDto<TId>
{
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
