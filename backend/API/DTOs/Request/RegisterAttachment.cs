using System.ComponentModel.DataAnnotations;
using API.Models;

namespace API.DTOs.Request;

/// <summary>
/// The uploaded PDF path, kind, MIME type, and byte size submitted for profile registration.
/// </summary>
/// <remarks>
/// Despite its legacy name, this is the body of POST /api/v1/students/me/files. StudentFileService checks
/// ownership and PostgreSQL verifies the stored object before replacing the current profile document.
/// </remarks>
public class RegisterAttachment
{
    public const int MaxSizeBytes = 2 * 1024 * 1024;

    [Required]
    public string StoragePath { get; set; } = string.Empty;

    [Required, EnumDataType(typeof(AttachmentKind))]
    public AttachmentKind? Kind { get; set; }

    [Required]
    public string MimeType { get; set; } = "application/pdf";

    [Range(1, MaxSizeBytes)]
    public int SizeBytes { get; set; }
}
