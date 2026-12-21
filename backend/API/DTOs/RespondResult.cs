namespace API.DTOs;

/// <summary>
/// The inquiry status and other offer IDs affected by a student response.
/// </summary>
/// <remarks>
/// Returned by POST /api/v1/inquiries/{inquiryId}/respond. DroppedInquiryIds retains its contract name
/// but identifies other open offers made ineligible by permanent acceptance; their memberships are
/// retained.
/// </remarks>
public record RespondResult(Models.InquiryStatus Status, List<Guid> DroppedInquiryIds);
