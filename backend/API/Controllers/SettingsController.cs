using API.DTOs;
using API.DTOs.Request;
using API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Exposes site settings and administrator-only settings updates.
/// </summary>
/// <param name="service">The application service that handles these endpoints.</param>
[ApiController]
[Route("api/v1/settings")]
public class SettingsController(ISettingsService service) : ControllerBase
{
    private readonly ISettingsService _service = service;

    /// <summary>
    /// Retrieves application settings, using defaults when no settings record exists.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The configured settings or application defaults.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet]
    [ProducesResponseType<AppSettings>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AppSettings>> GetSettings(CancellationToken cancellationToken)
    {
        return await _service.GetSettings(cancellationToken);
    }

    /// <summary>
    /// Persists the configured maximum inquiry group size.
    /// </summary>
    /// <param name="request">The maximum permitted inquiry group size, from 1 to 10.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated application settings.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [Authorize(Policy = "Admin")]
    [HttpPut]
    [ProducesResponseType<AppSettings>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AppSettings>> UpdateSettings(UpdateAppSettings request, CancellationToken cancellationToken)
    {
        return await _service.UpdateSettings(request, cancellationToken);
    }
}
