using System.ComponentModel.DataAnnotations;

namespace API.DTOs.Request;

/// <summary>
/// A student's editable display name and complete topic-interest selection.
/// </summary>
/// <remarks>
/// Bound from PUT /api/v1/students/{userId} and mapped by StudentService onto the existing profile and
/// its interests.
/// </remarks>
public class UpdateStudent
{
    [Required]
    public string DisplayName { get; set; } = string.Empty;
    [Required]
    public List<Guid> TopicIds { get; set; } = [];
}
