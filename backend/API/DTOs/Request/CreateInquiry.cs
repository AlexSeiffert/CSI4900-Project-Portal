namespace API.DTOs.Request;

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
