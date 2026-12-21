namespace API.DTOs;

public record RespondResult(Models.InquiryStatus Status, List<Guid> DroppedInquiryIds);
