using API.DTOs.Request;

namespace API.Services.Interfaces;

/// <summary>
/// Reads and updates student profiles through the API contract.
/// </summary>
public interface IStudentService
{
    /// <summary>
    /// Lists student profiles visible through the configured data access rules.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible student profile summaries, ordered by display name.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<DTOs.Student>> GetStudents(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a student profile with interests, inquiries, and saved projects.
    /// </summary>
    /// <param name="userId">The student account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The student profile and its related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The student profile does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<DTOs.Student> GetStudentById(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a student profile and replaces its topic interests.
    /// </summary>
    /// <param name="userId">The student account ID.</param>
    /// <param name="request">The display name and complete replacement topic-interest selection.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated student profile and its related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The student profile does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<DTOs.Student> UpdateStudent(Guid userId, UpdateStudent request, CancellationToken cancellationToken = default);
}
