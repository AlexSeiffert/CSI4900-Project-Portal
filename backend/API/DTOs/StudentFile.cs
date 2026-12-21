namespace API.DTOs;

/// <summary>
/// Metadata identifying a student's current résumé or transcript without exposing its storage path.
/// </summary>
/// <remarks>
/// Returned by /api/v1/students/me/files and authorized /api/v1/inquiries/{inquiryId}/files requests. Its
/// ID is exchanged for a separate private view URL.
/// </remarks>
public record StudentFile(Guid Id, Guid StudentId, Models.AttachmentKind Kind, int SizeBytes, DateTime CreatedAt);
