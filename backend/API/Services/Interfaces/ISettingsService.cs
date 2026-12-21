namespace API.Services.Interfaces;

/// <summary>
/// Reads and updates application-wide inquiry settings.
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// Retrieves application settings, using defaults when no settings record exists.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The configured settings or application defaults.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<DTOs.AppSettings> GetSettings(CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists the configured maximum inquiry group size.
    /// </summary>
    /// <param name="request">The maximum permitted inquiry group size, from 1 to 10.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated application settings.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<DTOs.AppSettings> UpdateSettings(DTOs.Request.UpdateAppSettings request, CancellationToken cancellationToken = default);
}
