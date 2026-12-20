namespace uoProjects.Models;

public sealed record StudentFile(Guid Id, Guid StudentId, AttachmentKind Kind, int SizeBytes, DateTime CreatedAt);
