using API.DTOs;
using API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using API.DTOs.Request;

namespace API.Controllers;

/// <summary>
/// Provides authenticated endpoints for student profiles and interests.
/// </summary>
/// <param name="service">The application service that handles these endpoints.</param>
[ApiController]
[Route("api/v1/students")]
public class StudentsController(IStudentService service) : ControllerBase
{
    private readonly IStudentService _service = service;

    /// <summary>
    /// Lists student profiles visible through the configured data access rules.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible student profile summaries, ordered by display name.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Student>>> GetStudents(CancellationToken cancellationToken)
    {
        return Ok(await _service.GetStudents(cancellationToken));
    }

    /// <summary>
    /// Retrieves a student profile with interests, inquiries, and saved projects.
    /// </summary>
    /// <param name="userId">The student account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The student profile and its related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The student profile does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    [HttpGet("{userId:guid}")]
    [ProducesResponseType<Student>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Student>> GetStudentById(Guid userId, CancellationToken cancellationToken)
    {
        return await _service.GetStudentById(userId, cancellationToken);
    }

    /// <summary>
    /// Updates a student profile and replaces its topic interests.
    /// </summary>
    /// <param name="userId">The student account ID.</param>
    /// <param name="request">The display name and complete replacement topic-interest selection.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated student profile and its related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The student profile does not exist or is not visible to the caller.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpPut("{userId:guid}")]
    [ProducesResponseType<Student>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Student>> UpdateStudent(Guid userId, UpdateStudent request, CancellationToken cancellationToken)
    {
        return await _service.UpdateStudent(userId, request, cancellationToken);
    }
}
