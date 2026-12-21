namespace API.DTOs;

/// <summary>
/// A shared response base containing a typed record identifier.
/// </summary>
/// <remarks>
/// Inherited by identified response DTOs such as projects, inquiries, topics, and legacy attachments.
/// </remarks>
/// <typeparam name="TId">The identifier type used by the derived response DTO.</typeparam>
public abstract class BaseDto<TId>
{
    public TId Id { get; set; } = default!;
}
