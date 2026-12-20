namespace API.DTOs;

public record StudentFile(Guid Id, Guid StudentId, Models.AttachmentKind Kind, int SizeBytes, DateTime CreatedAt);
