using System.Text.Json.Serialization;

namespace API.DTOs;

/// <summary>
/// A group request to a project or supervisor, including its status, message, and memberships.
/// </summary>
/// <remarks>
/// Returned by /api/v1/inquiries list, detail, and workflow actions, and nested in project and profile
/// details. Detail responses add permitted related records and document metadata.
/// </remarks>
public class Inquiry : AuditableDto<Guid>
{
    public DateTime? SentAt { get; set; }
    public Guid? SentByStudentId { get; set; }
    public Guid StudentId { get; set; }
    public Guid SupervisorId { get; set; }
    public Guid? ProjectId { get; set; }
    public string? Message { get; set; }
    public Models.InquiryStatus Status { get; set; }
    public List<InquiryMember> Members { get; set; } = [];

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Student? Student { get; set; }
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Supervisor? Supervisor { get; set; }
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Project? Project { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<InquiryAttachment>? Attachments { get; set; }
}
