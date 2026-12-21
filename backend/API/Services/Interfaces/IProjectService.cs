using API.DTOs.Request;

namespace API.Services.Interfaces;

/// <summary>
/// Manages project listings and maps persisted projects to API responses.
/// </summary>
public interface IProjectService
{
    /// <summary>
    /// Retrieves an administrator project page with related counts.
    /// </summary>
    /// <param name="query">The page, search, filter, and sort selections.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The matching project rows, filtered total, and overall status counts.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<API.DTOs.ProjectPage> GetPage(API.DTOs.Request.ProjectPageQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists projects visible through the configured data access rules.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible project summaries.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<DTOs.Project>> GetProjects(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists project summaries with their topic tags.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible projects and their topics.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<DTOs.Project>> GetProjectsWithTopics(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists projects owned by the specified supervisor.
    /// </summary>
    /// <param name="supervisorId">The supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible projects belonging to the supervisor.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<DTOs.Project>> GetProjectsBySupervisorId(Guid supervisorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists projects tagged with the specified topic.
    /// </summary>
    /// <param name="topicId">The topic ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible projects associated with the topic.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<DTOs.Project>> GetProjectsByTopicId(Guid topicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists projects with the requested availability status.
    /// </summary>
    /// <param name="status">The required project availability status.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible projects with the selected status.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<DTOs.Project>> GetProjectsByStatus(Models.ProjectStatus status, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a project with its supervisor, topics, and visible inquiries.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The project details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The project does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<DTOs.Project> GetProjectById(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a project with its supervisor and selected topic tags.
    /// </summary>
    /// <param name="request">The project fields, topic IDs, and server-selected supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The created project and its related details.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <exception cref="System.InvalidOperationException">The request does not specify a supervisor account ID.</exception>
    Task<DTOs.Project> CreateProject(CreateProject request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a project and replaces its topic selection.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="request">The replacement project fields and topic IDs; supervisor reassignment is administrator-only.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated project and its related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The project does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<DTOs.Project> UpdateProject(Guid projectId, UpdateProject request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Archives non-archived projects or restores archived projects to available status.
    /// </summary>
    /// <param name="archived">Whether to archive non-archived projects; false makes archived projects available.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The number of projects whose status changed.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<int> SetArchivedForAll(bool archived, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a project while preserving inquiries with their project link cleared.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task that completes when the project has been deleted.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The project does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task DeleteProject(Guid projectId, CancellationToken cancellationToken = default);
}
