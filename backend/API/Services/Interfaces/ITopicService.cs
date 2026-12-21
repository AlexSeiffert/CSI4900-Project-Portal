namespace API.Services.Interfaces;

/// <summary>
/// Exposes the topic catalogue used by projects and profile interests.
/// </summary>
public interface ITopicService
{
    /// <summary>
    /// Lists shared topics in alphabetical order.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The topic catalogue, ordered by name.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<DTOs.Topic>> GetTopics(CancellationToken cancellationToken = default);
}
