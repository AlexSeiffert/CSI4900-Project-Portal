using API.DTOs;
using API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using API.DTOs.Request;

namespace API.Controllers;

/// <summary>
/// Provides authenticated endpoints for supervisor profiles and availability.
/// </summary>
/// <param name="service">The application service that handles these endpoints.</param>
[ApiController]
[Route("api/v1/supervisors")]
public class SupervisorsController(ISupervisorService service) : ControllerBase
{
    private readonly ISupervisorService _service = service;

    /// <summary>
    /// Lists supervisor profile summaries.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible supervisor profiles, ordered by display name.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Supervisor>>> GetSupervisors(CancellationToken cancellationToken)
    {
        return Ok(await _service.GetSupervisors(cancellationToken));
    }

    /// <summary>
    /// Retrieves a supervisor profile with interests, projects, and visible inquiries.
    /// </summary>
    /// <param name="userId">The supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The supervisor profile and its related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The supervisor profile does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    [HttpGet("{userId:guid}")]
    [ProducesResponseType<Supervisor>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Supervisor>> GetSupervisorById(Guid userId, CancellationToken cancellationToken)
    {
        return await _service.GetSupervisorById(userId, cancellationToken);
    }

    /// <summary>
    /// Updates a supervisor's profile, inquiry availability, and topic interests.
    /// </summary>
    /// <param name="userId">The supervisor account ID.</param>
    /// <param name="request">The profile fields, availability, and complete replacement topic-interest selection.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated supervisor profile and its related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The supervisor profile does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpPut("{userId:guid}")]
    [ProducesResponseType<Supervisor>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Supervisor>> UpdateSupervisor(Guid userId, UpdateSupervisor request, CancellationToken cancellationToken)
    {
        return await _service.UpdateSupervisor(userId, request, cancellationToken);
    }
}
