namespace API.DTOs;

/// <summary>
/// An administrator project row with its supervisor name and inquiry and bookmark counts.
/// </summary>
/// <remarks>
/// Included in ProjectPage responses from GET /api/v1/projects/page; the supervisor email supports
/// optional email columns in exports.
/// </remarks>
public sealed record ProjectPageRow(Project Project, string SupervisorName, int InquiryCount, int SaveCount, string? SupervisorEmail = null);
