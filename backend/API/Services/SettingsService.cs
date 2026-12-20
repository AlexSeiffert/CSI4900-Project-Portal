using API.Repositories.Interfaces;
using API.Services.Interfaces;

namespace API.Services;

public class SettingsService(ISettingsRepository repository) : ISettingsService
{
    private readonly ISettingsRepository _repository = repository;

    public async Task<DTOs.AppSettings> GetSettings(CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetSettings(cancellationToken);
        return new DTOs.AppSettings { MaxGroupSize = settings.MaxGroupSize };
    }

    public async Task<DTOs.AppSettings> UpdateSettings(DTOs.Request.UpdateAppSettings request, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.UpdateSettings(request.MaxGroupSize, cancellationToken);
        return new DTOs.AppSettings { MaxGroupSize = settings.MaxGroupSize };
    }
}
