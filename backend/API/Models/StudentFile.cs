namespace API.Models;

public class StudentFile
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public AttachmentKind Kind { get; set; }
    public string StoragePath { get; set; } = "";
    public string MimeType { get; set; } = "application/pdf";
    public int SizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }
}
