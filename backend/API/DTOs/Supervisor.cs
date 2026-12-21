using System.Text.Json.Serialization;

namespace API.DTOs;

/// <summary>
/// A supervisor profile containing contact details, inquiry availability, and optional related records.
/// </summary>
/// <remarks>
/// Returned by /api/v1/supervisors list, detail, and update endpoints, and nested in project, inquiry,
/// and administrator record responses.
/// </remarks>
public class Supervisor : UserDto
{
    public string ContactEmail { get; set; } = string.Empty;
    public string? AboutMe { get; set; }
    public string? ExternalUrl { get; set; }
    public bool AcceptingInquiries { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Topic>? TopicInterests { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Project>? Projects { get; set; }
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Inquiry>? Inquiries { get; set; }
}
