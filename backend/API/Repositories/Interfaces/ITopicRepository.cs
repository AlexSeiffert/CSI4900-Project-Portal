using API.Models;

namespace API.Repositories.Interfaces;

/// <summary>
/// Reads the shared topic catalogue.
/// </summary>
public interface ITopicRepository
{
    /// <summary>
    /// Lists shared topics in alphabetical order.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The topic catalogue, ordered by name.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Topic>> GetTopics(CancellationToken cancellationToken = default);
}
