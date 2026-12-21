using API.Models;

namespace API.Repositories.Interfaces;

/// <summary>
/// Reads and maintains student-to-project bookmark relationships.
/// </summary>
public interface ISavedProjectRepository
{
    /// <summary>
    /// Lists projects saved by the specified student.
    /// </summary>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible saved projects, ordered by title.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Project>> GetSavedProjects(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts visible student bookmarks for each saved project.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A dictionary mapping project IDs to bookmark counts.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Dictionary<Guid, int>> GetSaveCounts(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a project for a student; repeated saves leave the existing bookmark unchanged.
    /// </summary>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task that completes when the bookmark exists.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task SaveProject(Guid studentId, Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a student's project bookmark; an absent bookmark is left unchanged.
    /// </summary>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task that completes when the bookmark is absent.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task RemoveSavedProject(Guid studentId, Guid projectId, CancellationToken cancellationToken = default);
}
