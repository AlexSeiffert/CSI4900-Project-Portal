using API.Models;

namespace API.Repositories.Interfaces;

/// <summary>
/// Reads and persists projects and their topic relationships.
/// </summary>
public interface IProjectRepository
{
    /// <summary>
    /// Retrieves an administrator project page with related counts.
    /// </summary>
    /// <param name="query">The page, search, filter, and sort selections.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The matching project rows, filtered total, and overall status counts.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    /// <exception cref="System.OperationCanceledException">The operation is cancelled.</exception>
    Task<API.DTOs.ProjectPage> GetPage(API.DTOs.Request.ProjectPageQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists projects visible through the configured data access rules.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible project summaries.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Project>> GetProjects(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists project summaries with their topic tags.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible projects and their topics.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    /// <exception cref="System.OperationCanceledException">The operation is cancelled.</exception>
    Task<List<Project>> GetProjectsWithTopics(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists projects owned by the specified supervisor.
    /// </summary>
    /// <param name="supervisorId">The supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible projects belonging to the supervisor.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Project>> GetProjectsBySupervisorId(Guid supervisorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists projects tagged with the specified topic.
    /// </summary>
    /// <param name="topicId">The topic ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible projects associated with the topic.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Project>> GetProjectsByTopicId(Guid topicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists projects with the requested availability status.
    /// </summary>
    /// <param name="status">The required project availability status.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible projects with the selected status.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Project>> GetProjectsByStatus(API.Models.ProjectStatus status, CancellationToken cancellationToken = default);
    /// <summary>
    /// Identifies projects with at least one accepted student membership.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The IDs of taken projects, independently of their listing status.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database lookup fails.</exception>
    Task<Guid[]> GetTakenProjectIds(CancellationToken cancellationToken = default);


    /// <summary>
    /// Retrieves the project and supervisor needed to validate an inquiry target.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The project and its supervisor, or <see langword="null"/> if the project is unavailable to the query.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Project?> GetProjectForInquiry(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a project with its supervisor, topics, and visible inquiries.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The tracked record and its relations, or <see langword="null"/> if no visible record matches.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Project?> GetProjectById(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a project with its supervisor and selected topic tags.
    /// </summary>
    /// <param name="project">The project entity to create or the tracked project containing updated fields.</param>
    /// <param name="topicIds">The complete replacement set of topic IDs; existing selections are not retained implicitly.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The created project and its related details.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Project> CreateProject(Project project, IReadOnlyCollection<Guid> topicIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a project and replaces its topic selection.
    /// </summary>
    /// <param name="project">The project entity to create or the tracked project containing updated fields.</param>
    /// <param name="topicIds">The complete replacement set of topic IDs; existing selections are not retained implicitly.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated project and its related details.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Project> UpdateProject(Project project, IReadOnlyCollection<Guid> topicIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Archives non-archived projects or restores archived projects to available status.
    /// </summary>
    /// <param name="archived">Whether to archive non-archived projects; false makes archived projects available.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The number of projects whose status changed.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<int> SetArchivedForAll(bool archived, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a project together with its inquiries and their commitments.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns><see langword="true"/> if a project was deleted; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<bool> DeleteProject(Guid projectId, CancellationToken cancellationToken = default);
}
