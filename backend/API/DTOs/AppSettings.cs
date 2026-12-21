namespace API.DTOs;

/// <summary>
/// The public application settings that control inquiry group size.
/// </summary>
/// <remarks>
/// Returned by GET and PUT /api/v1/settings and read by the frontend settings and inquiry forms.
/// </remarks>
public class AppSettings
{
    public int MaxGroupSize { get; set; }
}
