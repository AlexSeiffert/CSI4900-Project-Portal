using System.ComponentModel.DataAnnotations;

namespace API.DTOs.Request;

/// <summary>
/// The email address of a registered student to add to a draft inquiry.
/// </summary>
/// <remarks>
/// Bound from the body of POST /api/v1/inquiries/{inquiryId}/members; the inquiry service validates
/// membership, group-size, and commitment rules.
/// </remarks>
public class AddInquiryMember
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}
