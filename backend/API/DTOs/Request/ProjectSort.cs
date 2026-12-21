namespace API.DTOs.Request;

/// <summary>
/// The supported ordering keys for administrator project pages.
/// </summary>
/// <remarks>
/// Used by ProjectPageQuery.Sort on GET /api/v1/projects/page and mapped to database ordering by
/// ProjectRepository.
/// </remarks>
public enum ProjectSort { Project, Supervisor, Status, Inquiries, Saves, Updated }
