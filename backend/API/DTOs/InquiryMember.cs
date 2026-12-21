using System.Text.Json.Serialization;

namespace API.DTOs;

/// <summary>
/// A student membership and offer response within a group inquiry.
/// </summary>
/// <remarks>
/// Nested in inquiry responses. Display names and email addresses are populated only by queries and
/// detail mappings that provide them; email addresses support the Outlook recipient list.
/// </remarks>
public class InquiryMember
{
    public Guid StudentId { get; set; }
    public Models.InquiryResponse Response { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DisplayName { get; set; }

    // Only on a single inquiry, for the members and its supervisor (the Outlook CC line).
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Email { get; set; }
}
