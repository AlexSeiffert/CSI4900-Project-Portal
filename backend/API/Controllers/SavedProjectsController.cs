using Microsoft.AspNetCore.Authorization;
using API.DTOs;
using API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Provides authenticated endpoints for student bookmarks and administrator save counts.
/// </summary>
/// <param name="service">The application service that handles these endpoints.</param>
[ApiController]
[Route("api/v1/students/{studentId:guid}/saved-projects")]
public class SavedProjectsController(ISavedProjectService service) : ControllerBase
{
    private readonly ISavedProjectService _service = service;

    /// <summary>
    /// Lists projects saved by the specified student.
    /// </summary>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible saved projects, ordered by title.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet]
    [ProducesResponseType<IEnumerable<Project>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Project>>> GetSavedProjects(Guid studentId, CancellationToken cancellationToken)
    {
        var projects = await _service.GetSavedProjects(studentId, cancellationToken);
        return Ok(projects);
    }

    /// <summary>
    /// Counts visible student bookmarks for each saved project.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A dictionary mapping project IDs to bookmark counts.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    [Authorize(Policy = "Admin")]
    [HttpGet("/api/v1/saved-projects/counts")]
    [ProducesResponseType<Dictionary<Guid, int>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Dictionary<Guid, int>>> GetSaveCounts(CancellationToken cancellationToken)
    {
        return Ok(await _service.GetSaveCounts(cancellationToken));
    }

    /// <summary>
    /// Saves a project for a student; repeated saves leave the existing bookmark unchanged.
    /// </summary>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A no-content result when the operation succeeds.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="204">The operation completed without a response body.</response>
    [HttpPut("{projectId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SaveProject(Guid studentId, Guid projectId, CancellationToken cancellationToken)
    {
        await _service.SaveProject(studentId, projectId, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Removes a student's project bookmark; an absent bookmark is left unchanged.
    /// </summary>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A no-content result when the operation succeeds.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="204">The operation completed without a response body.</response>
    [HttpDelete("{projectId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveSavedProject(Guid studentId, Guid projectId, CancellationToken cancellationToken)
    {
        await _service.RemoveSavedProject(studentId, projectId, cancellationToken);
        return NoContent();
    }
}
