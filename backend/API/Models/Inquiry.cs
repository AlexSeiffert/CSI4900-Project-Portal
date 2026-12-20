namespace API.Models;

public class Inquiry
{
    public Guid Id { get; set; }

    public Guid StudentId { get; set; }

    public Guid SupervisorId { get; set; }

    public Guid? ProjectId { get; set; }

    public string? Message { get; set; }

    public InquiryStatus Status { get; set; } = InquiryStatus.Draft;

    public Guid? RequestKey { get; set; }

    public DateTime? SentAt { get; set; }

    public Guid? SentByStudentId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public ICollection<InquiryAttachment> Attachments { get; set; } = new List<InquiryAttachment>();

    public ICollection<InquiryMember> Members { get; set; } = new List<InquiryMember>();

    // Relationships
    public Student Student { get; set; } = null!;

    public Supervisor Supervisor { get; set; } = null!;

    public Project? Project { get; set; }
}
