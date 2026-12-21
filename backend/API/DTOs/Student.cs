using System.Text.Json.Serialization;

namespace API.DTOs;

/// <summary>
/// A student profile with optional topic interests, inquiries, and saved projects.
/// </summary>
/// <remarks>
/// Returned by /api/v1/students list, detail, and update endpoints, and embedded in inquiry details and
/// administrator record responses. Related collections are populated only for views that load them.
/// </remarks>
public class Student : UserDto
{

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Topic>? TopicInterests { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Inquiry>? Inquiries { get; set; }
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Project>? SavedProjects { get; set; }
}
