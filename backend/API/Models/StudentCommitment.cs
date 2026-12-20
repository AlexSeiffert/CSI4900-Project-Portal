namespace API.Models;

public class StudentCommitment
{
    public Guid StudentId { get; set; }
    public Guid InquiryId { get; set; }
    public DateTime? AcceptedAt { get; set; }
}
