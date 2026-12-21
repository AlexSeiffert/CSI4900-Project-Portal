using System.ComponentModel.DataAnnotations;
using API.Models;

namespace API.DTOs.Request;

/// <summary>
/// The replacement editable fields, topic selection, and optional owner for a project listing.
/// </summary>
/// <remarks>
/// Bound from PUT /api/v1/projects/{projectId} and inherited by CreateProject. TopicIds replaces the
/// complete selection; the controller permits supervisor reassignment only for administrators.
/// </remarks>
public class UpdateProject
{
    [Required]
    public string Title { get; set; } = string.Empty;
    [Required]
    public string Description { get; set; } = string.Empty;
    [Url]
    public string? ExternalUrl { get; set; }
    [EnumDataType(typeof(ProjectStatus))]
    public ProjectStatus Status { get; set; } = ProjectStatus.Available;
    [Required]
    public List<Guid> TopicIds { get; set; } = [];
    public Guid? SupervisorId { get; set; }
}
