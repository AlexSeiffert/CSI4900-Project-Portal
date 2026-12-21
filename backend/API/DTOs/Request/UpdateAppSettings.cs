using System.ComponentModel.DataAnnotations;
namespace API.DTOs.Request;

/// <summary>
/// The administrator-selected maximum number of students allowed in an inquiry group.
/// </summary>
/// <remarks>
/// Bound from PUT /api/v1/settings; validation restricts the value to the application's supported
/// group-size range.
/// </remarks>
public class UpdateAppSettings
{
    [Range(Models.AppSettings.SmallestGroupSize, Models.AppSettings.LargestGroupSize)]
    public int MaxGroupSize { get; set; }
}
