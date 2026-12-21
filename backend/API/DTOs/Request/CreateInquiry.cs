namespace API.DTOs.Request;

/// <summary>
/// The target, message, partners, and idempotency key supplied when composing an inquiry.
/// </summary>
/// <remarks>
/// Bound by POST /api/v1/inquiries and PUT /api/v1/inquiries/{inquiryId}. StudentId is populated by
/// server code rather than JSON; updates preserve the existing target and do not require a creation key.
/// </remarks>
public class CreateInquiry
{
    [System.Text.Json.Serialization.JsonIgnore]
    public Guid StudentId { get; set; }
    public Guid? RequestKey { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? SupervisorId { get; set; }
    public string? Message { get; set; }
    public List<string> PartnerEmails { get; set; } = [];
}
