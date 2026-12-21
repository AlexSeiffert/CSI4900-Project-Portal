using Microsoft.AspNetCore.Authorization;
using API.Auth;
using API.DTOs;
using API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using API.DTOs.Request;
using API.Exceptions;

using System.ComponentModel.DataAnnotations;
using ProjectStatus = API.Models.ProjectStatus;

namespace API.Controllers;

/// <summary>
/// Provides authenticated endpoints for browsing and managing project listings.
/// </summary>
/// <param name="service">The application service that handles these endpoints.</param>
/// <param name="supervisors">The supervisor service used to validate administrator-selected project owners.</param>
[ApiController]
[Route("api/v1/projects")]
public class ProjectsController(IProjectService service, ISupervisorService supervisors) : ControllerBase
{
    private readonly IProjectService _service = service;

    /// <summary>
    /// Retrieves a paginated project management table for an administrator.
    /// </summary>
    /// <param name="query">The page, search, filter, and sort selections.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The matching project rows, filtered total, and overall status counts.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [Authorize(Policy = "Admin")]
    [HttpGet("page")]
    public async Task<ActionResult<ProjectPage>> GetPage([FromQuery] ProjectPageQuery query, CancellationToken cancellationToken)
    {
        return await _service.GetPage(query, cancellationToken);
    }

    /// <summary>
    /// Retrieves a project catalogue page using server-side search, filtering, and sorting.
    /// </summary>
    /// <param name="query">The page, search, filter, and sort selections.</param>
    /// <param name="reads">The request-scoped service that executes catalogue and administrator read queries.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>The matching project rows, total match count, and catalogue topic options.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The requested catalogue sort is unsupported.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpGet("catalogue")]
    public Task<CataloguePage> Catalogue([FromQuery] CatalogueQuery query, [FromServices] API.Services.PortalReadService reads, CancellationToken ct) => reads.Catalogue(query, ct, User.FindFirst(ClaimsPrincipalExtensions.UserRoleClaim)?.Value == "student" ? User.GetUserId() : null);

    /// <summary>
    /// Lists projects visible through the configured data access rules.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <param name="includeTopics">Whether project summaries should include their topic tags.</param>
    /// <returns>The visible project summaries, optionally including topic tags.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Project>>> GetProjects(CancellationToken cancellationToken, [FromQuery] bool includeTopics = false)
    {
        var projects = includeTopics
            ? await _service.GetProjectsWithTopics(cancellationToken)
            : await _service.GetProjects(cancellationToken);
        return Ok(projects);
    }

    /// <summary>
    /// Lists projects owned by the specified supervisor.
    /// </summary>
    /// <param name="supervisorId">The supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible projects belonging to the supervisor.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet("supervisors/{supervisorId:guid}")]
    public async Task<ActionResult<IEnumerable<Project>>> GetProjectsBySupervisorId(Guid supervisorId, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetProjectsBySupervisorId(supervisorId, cancellationToken));
    }

    /// <summary>
    /// Lists projects tagged with the specified topic.
    /// </summary>
    /// <param name="topicId">The topic ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible projects associated with the topic.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet("topics/{topicId:guid}")]
    public async Task<ActionResult<IEnumerable<Project>>> GetProjectsByTopicId(Guid topicId, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetProjectsByTopicId(topicId, cancellationToken));
    }

    /// <summary>
    /// Lists projects with the requested availability status.
    /// </summary>
    /// <param name="status">The required project availability status.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible projects with the selected status.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet("statuses/{status}")]
    public async Task<ActionResult<IEnumerable<Project>>> GetProjectsByStatus(
        [EnumDataType(typeof(ProjectStatus))] ProjectStatus status, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetProjectsByStatus(status, cancellationToken));
    }

    /// <summary>
    /// Retrieves a project with its supervisor, topics, and visible inquiries.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The project details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The project does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    [HttpGet("{projectId:guid}")]
    [ProducesResponseType<Project>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Project>> GetProjectById(Guid projectId, CancellationToken cancellationToken)
    {
        return await _service.GetProjectById(projectId, cancellationToken);
    }

    /// <summary>
    /// Creates a project using the caller as owner, unless an administrator selects a supervisor.
    /// </summary>
    /// <param name="request">The project fields, topic IDs, and server-selected supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The created project and its related details.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="201">The requested result.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpPost]
    [ProducesResponseType<Project>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Project>> CreateProject(CreateProject request, CancellationToken cancellationToken)
    {
        if (!User.IsAdmin())
        {
            request.SupervisorId = User.GetRequiredUserId();
        }
        else if (!await ValidateSupervisorAsync(request.SupervisorId, cancellationToken))
        {
            return ValidationProblem(ModelState);
        }
        var result = await _service.CreateProject(request, cancellationToken);
        return CreatedAtAction(nameof(GetProjectById), new { projectId = result.Id }, result);
    }

    /// <summary>
    /// Updates a project and replaces its topic selection.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="request">The replacement project fields and topic IDs; supervisor reassignment is administrator-only.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated project and its related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The project does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpPut("{projectId:guid}")]
    [ProducesResponseType<Project>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Project>> UpdateProject(Guid projectId, UpdateProject request, CancellationToken cancellationToken)
    {
        if (!User.IsAdmin())
        {
            await RequireOwnerAsync(projectId, cancellationToken);
            request.SupervisorId = null;
        }
        else if (request.SupervisorId.HasValue && !await ValidateSupervisorAsync(request.SupervisorId, cancellationToken))
        {
            return ValidationProblem(ModelState);
        }

        return await _service.UpdateProject(projectId, request, cancellationToken);
    }

    /// <summary>
    /// Archives all non-archived projects for an administrator.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A response containing the number of projects archived.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    [Authorize(Policy = "Admin")]
    [HttpPost("archive-all")]
    [ProducesResponseType<ProjectsChanged>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ProjectsChanged>> ArchiveAll(CancellationToken cancellationToken)
    {
        return new ProjectsChanged { Count = await _service.SetArchivedForAll(true, cancellationToken) };
    }

    /// <summary>
    /// Restores all archived projects to available status for an administrator.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A response containing the number of projects restored.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    [Authorize(Policy = "Admin")]
    [HttpPost("unarchive-all")]
    [ProducesResponseType<ProjectsChanged>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ProjectsChanged>> UnarchiveAll(CancellationToken cancellationToken)
    {
        return new ProjectsChanged { Count = await _service.SetArchivedForAll(false, cancellationToken) };
    }

    /// <summary>
    /// Deletes a project together with its inquiries and their commitments.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A no-content result when the operation succeeds.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The project does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="204">The operation completed without a response body.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    [HttpDelete("{projectId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProject(Guid projectId, CancellationToken cancellationToken)
    {
        if (!User.IsAdmin())
        {
            await RequireOwnerAsync(projectId, cancellationToken);
        }
        await _service.DeleteProject(projectId, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Ensures that a non-administrator caller owns the project being changed.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the lookup.</param>
    /// <returns>A task that completes when project ownership has been verified.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The project is inaccessible or belongs to another supervisor.</exception>
    private async Task RequireOwnerAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var project = await _service.GetProjectById(projectId, cancellationToken);
        if (project.SupervisorId != User.GetRequiredUserId())
        {
            throw ServiceException.Forbidden("ProjectOwnership", "You can only change your own projects.");
        }
    }

    /// <summary>
    /// Checks that a proposed supervisor exists and records a validation error when it does not.
    /// </summary>
    /// <param name="id">The proposed supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns><see langword="true"/> if the supervisor exists; otherwise, <see langword="false"/> with an error in model state.</returns>
    private async Task<bool> ValidateSupervisorAsync(Guid? id, CancellationToken cancellationToken)
    {
        if (id is { } supervisorId && supervisorId != Guid.Empty)
        {
            try
            {
                await supervisors.GetSupervisorById(supervisorId, cancellationToken);
                return true;
            }
            catch (API.Exceptions.ServiceException exception) when (exception.Type == API.Exceptions.ErrorType.NotFound)
            {
            }
        }

        ModelState.AddModelError(nameof(API.DTOs.Request.UpdateProject.SupervisorId), "Choose an existing supervisor for the project.");
        return false;
    }
}
