using System.ComponentModel.DataAnnotations;
using API.Models;

namespace API.DTOs.Request;

/// <summary>
/// Shared pagination, ordering, filtering, and related-record scope selections for administrator lists.
/// </summary>
/// <remarks>
/// Bound by the /api/v1/admin student, supervisor, inquiry, project, and saved-project endpoints. Search
/// and named filters apply to student and supervisor tables; account and project IDs scope related
/// tables.
/// </remarks>
public class ReadQuery
{
    [Range(1, int.MaxValue / 100)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 25;
    public string? Search { get; set; }
    public string Filter { get; set; } = "all";
    public string Sort { get; set; } = "Name";
    public bool Descending { get; set; }
    public Guid? StudentId { get; set; }
    public Guid? SupervisorId { get; set; }
    public Guid? ProjectId { get; set; }
}

/// <summary>
/// Search, pagination, availability, supervisor, and multi-topic selections for project browsing.
/// </summary>
/// <remarks>
/// Bound from GET /api/v1/projects/catalogue; selected topic IDs use match-any semantics and search
/// includes project descriptions, supervisor names, and topic names.
/// </remarks>
public sealed class CatalogueQuery
{
    [Range(1, int.MaxValue / 100)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 10;
    public string? Search { get; set; }
    public List<Guid> TopicIds { get; set; } = [];
    [EnumDataType(typeof(ProjectStatus))] public ProjectStatus? Status { get; set; }
    public Guid? SupervisorId { get; set; }
    public bool? Taken { get; set; }
    public string Sort { get; set; } = "Project";
    public bool Descending { get; set; }
}
