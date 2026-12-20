namespace API.Services.Interfaces;

public interface ISettingsService
{
    Task<DTOs.AppSettings> GetSettings(CancellationToken cancellationToken = default);
    Task<DTOs.AppSettings> UpdateSettings(DTOs.Request.UpdateAppSettings request, CancellationToken cancellationToken = default);
}
