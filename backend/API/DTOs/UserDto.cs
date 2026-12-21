namespace API.DTOs;

/// <summary>
/// The account identifier, display name, and update timestamp shared by profile responses.
/// </summary>
/// <remarks>
/// Inherited by Student and Supervisor DTOs used in profile endpoints and nested related records.
/// </remarks>
public abstract class UserDto
{
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
