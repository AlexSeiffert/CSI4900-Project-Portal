using API.Models;

namespace API.Repositories.Interfaces;

/// <summary>
/// Reads and persists student profiles and their topic interests.
/// </summary>
public interface IStudentRepository
{
    /// <summary>
    /// Lists student profiles visible through the configured data access rules.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible student profile summaries, ordered by display name.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Student>> GetStudents(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a student profile with interests, inquiries, and saved projects.
    /// </summary>
    /// <param name="userId">The student account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The tracked record and its relations, or <see langword="null"/> if no visible record matches.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Student?> GetStudentById(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a student profile and replaces its topic interests.
    /// </summary>
    /// <param name="profile">The tracked profile containing the updated scalar fields.</param>
    /// <param name="topicIds">The complete replacement set of topic IDs; existing selections are not retained implicitly.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated student profile and its related details.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Student> UpdateStudent(Student profile, IReadOnlyCollection<Guid> topicIds, CancellationToken cancellationToken = default);
}
