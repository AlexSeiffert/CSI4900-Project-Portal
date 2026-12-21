namespace API.DTOs;

/// <summary>
/// The number of project listings affected by a bulk status operation.
/// </summary>
/// <remarks>
/// Returned by POST /api/v1/projects/archive-all and /api/v1/projects/unarchive-all to report the
/// operation result.
/// </remarks>
public class ProjectsChanged
{
    public int Count { get; set; }
}
