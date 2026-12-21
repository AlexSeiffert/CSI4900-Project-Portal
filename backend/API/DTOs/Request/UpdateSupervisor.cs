using System.ComponentModel.DataAnnotations;

namespace API.DTOs.Request;

/// <summary>
/// A supervisor's editable contact and profile fields, availability, and topic-interest selection.
/// </summary>
/// <remarks>
/// Bound from PUT /api/v1/supervisors/{userId} and mapped by SupervisorService onto the existing profile
/// and its interests.
/// </remarks>
public class UpdateSupervisor
{
    [Required]
    public string DisplayName { get; set; } = string.Empty;
    [Required, EmailAddress]
    public string ContactEmail { get; set; } = string.Empty;
    public string? AboutMe { get; set; }
    [Url]
    public string? ExternalUrl { get; set; }
    public bool AcceptingInquiries { get; set; } = true;
    [Required]
    public List<Guid> TopicIds { get; set; } = [];
}
