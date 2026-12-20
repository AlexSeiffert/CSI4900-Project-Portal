using API.Models;

namespace API.Repositories.Interfaces;

public interface ISettingsRepository
{
    Task<AppSettings> GetSettings(CancellationToken cancellationToken = default);
    Task<AppSettings> UpdateSettings(int maxGroupSize, CancellationToken cancellationToken = default);
}
