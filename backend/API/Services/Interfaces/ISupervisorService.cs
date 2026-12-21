using API.DTOs.Request;

namespace API.Services.Interfaces;

/// <summary>
/// Reads and updates supervisor profiles through the API contract.
/// </summary>
public interface ISupervisorService
{
    /// <summary>
    /// Lists supervisor profile summaries.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible supervisor profiles, ordered by display name.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<DTOs.Supervisor>> GetSupervisors(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a supervisor profile with interests, projects, and visible inquiries.
    /// </summary>
    /// <param name="userId">The supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The supervisor profile and its related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The supervisor profile does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<DTOs.Supervisor> GetSupervisorById(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a supervisor's profile, inquiry availability, and topic interests.
    /// </summary>
    /// <param name="userId">The supervisor account ID.</param>
    /// <param name="request">The profile fields, availability, and complete replacement topic-interest selection.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated supervisor profile and its related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The supervisor profile does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<DTOs.Supervisor> UpdateSupervisor(Guid userId, UpdateSupervisor request, CancellationToken cancellationToken = default);
}
