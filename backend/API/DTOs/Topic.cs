using System.Text.Json.Serialization;

namespace API.DTOs;

/// <summary>
/// A shared topic tag used to classify projects and profile interests.
/// </summary>
/// <remarks>
/// Returned by GET /api/v1/topics and embedded in project, profile, catalogue, and administrator
/// responses. Related record lists are populated only by mappings that explicitly include them.
/// </remarks>
public class Topic : BaseDto<Guid>
{
    public string Name { get; set; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Project>? Projects { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Student>? Students { get; set; }
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Supervisor>? Supervisors { get; set; }
}
