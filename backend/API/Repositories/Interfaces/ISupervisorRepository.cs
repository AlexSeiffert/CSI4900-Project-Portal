using API.Models;

namespace API.Repositories.Interfaces;

/// <summary>
/// Reads and persists supervisor profiles and their topic interests.
/// </summary>
public interface ISupervisorRepository
{
    /// <summary>
    /// Lists supervisor profile summaries.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible supervisor profiles, ordered by display name.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Supervisor>> GetSupervisors(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the supervisor fields needed to validate an inquiry target.
    /// </summary>
    /// <param name="userId">The supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The supervisor profile, or <see langword="null"/> if no visible profile matches.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Supervisor?> GetSupervisorForInquiry(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a supervisor profile with interests, projects, and visible inquiries.
    /// </summary>
    /// <param name="userId">The supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The tracked record and its relations, or <see langword="null"/> if no visible record matches.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Supervisor?> GetSupervisorById(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a supervisor's profile, inquiry availability, and topic interests.
    /// </summary>
    /// <param name="profile">The tracked profile containing the updated scalar fields.</param>
    /// <param name="topicIds">The complete replacement set of topic IDs; existing selections are not retained implicitly.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated supervisor profile and its related details.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Supervisor> UpdateSupervisor(Supervisor profile, IReadOnlyCollection<Guid> topicIds, CancellationToken cancellationToken = default);
}
