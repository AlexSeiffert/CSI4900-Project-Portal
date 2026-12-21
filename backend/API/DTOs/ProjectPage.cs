using API.Models;

namespace API.DTOs;

/// <summary>
/// A page of administrator project rows with a filtered total and overall status counts.
/// </summary>
/// <remarks>
/// Returned by GET /api/v1/projects/page for the admin Projects table and its paged exports.
/// </remarks>
public sealed record ProjectPage(List<ProjectPageRow> Items, int Total, Dictionary<ProjectStatus, int> StatusCounts);
