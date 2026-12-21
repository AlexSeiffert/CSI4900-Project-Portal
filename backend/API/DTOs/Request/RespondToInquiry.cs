using System.ComponentModel.DataAnnotations;

namespace API.DTOs.Request;

/// <summary>
/// A required accept-or-decline choice for an inquiry offer.
/// </summary>
/// <remarks>
/// Bound from POST /api/v1/inquiries/{inquiryId}/respond. Acceptance is permanent and makes other open
/// offers ineligible; declining removes the caller's membership.
/// </remarks>
public class RespondToInquiry
{
    [Required]
    public bool? Accept { get; set; }
}
