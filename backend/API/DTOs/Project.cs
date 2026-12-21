using System.Text.Json.Serialization;

namespace API.DTOs;

/// <summary>
/// A project listing with its owner, description, availability, and optional related records.
/// </summary>
/// <remarks>
/// Returned by /api/v1/projects and saved-project endpoints, embedded in catalogue and administrator
/// rows, and nested in inquiry details. Related records depend on the requested view.
/// </remarks>
public class Project : AuditableDto<Guid>
{
    public Guid SupervisorId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ExternalUrl { get; set; }
    public Models.ProjectStatus Status { get; set; }
    public bool Taken { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Supervisor? Supervisor { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Topic>? Topics { get; set; }
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Inquiry>? Inquiries { get; set; }
}
