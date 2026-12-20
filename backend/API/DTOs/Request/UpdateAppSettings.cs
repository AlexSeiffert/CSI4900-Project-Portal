using System.ComponentModel.DataAnnotations;
namespace API.DTOs.Request;

public class UpdateAppSettings
{
    [Range(Models.AppSettings.SmallestGroupSize, Models.AppSettings.LargestGroupSize)]
    public int MaxGroupSize { get; set; }
}
