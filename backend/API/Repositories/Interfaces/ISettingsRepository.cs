using API.Models;

namespace API.Repositories.Interfaces;

/// <summary>
/// Persists the singleton application settings record.
/// </summary>
public interface ISettingsRepository
{
    /// <summary>
    /// Retrieves application settings, using defaults when no settings record exists.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The configured settings or application defaults.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<AppSettings> GetSettings(CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists the configured maximum inquiry group size.
    /// </summary>
    /// <param name="maxGroupSize">The maximum number of students per inquiry, from 1 to 10.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated application settings.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<AppSettings> UpdateSettings(int maxGroupSize, CancellationToken cancellationToken = default);
}
