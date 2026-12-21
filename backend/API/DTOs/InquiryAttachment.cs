namespace API.DTOs;

/// <summary>
/// Metadata for a legacy PDF attached directly to an inquiry.
/// </summary>
/// <remarks>
/// Included in authorized inquiry detail responses; its ID is used to request a view URL from
/// /api/v1/inquiries/{inquiryId}/attachments/{attachmentId}/url. Current uploads use student profile
/// files instead.
/// </remarks>
public class InquiryAttachment : BaseDto<Guid>
{
    public Guid InquiryId { get; set; }
    public Guid StudentId { get; set; }
    public Models.AttachmentKind Kind { get; set; }
    public string StoragePath { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public int SizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }
}
