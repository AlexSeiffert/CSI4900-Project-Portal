using System.ComponentModel.DataAnnotations;
using API.Models;

namespace API.DTOs.Request;

/// <summary>
/// Pagination, search, topic, status, and ordering selections for the administrator Projects table.
/// </summary>
/// <remarks>
/// Bound from the query string of GET /api/v1/projects/page and passed through the project service to its
/// paginated repository query.
/// </remarks>
public sealed class ProjectPageQuery
{
    [Range(1, int.MaxValue / 100)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 25;

    public string? Search { get; set; }
    public Guid? TopicId { get; set; }

    [EnumDataType(typeof(ProjectStatus))]
    public ProjectStatus? Status { get; set; }

    [EnumDataType(typeof(ProjectSort))]
    public ProjectSort Sort { get; set; }

    public bool Descending { get; set; }
}
