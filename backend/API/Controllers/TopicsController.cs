using API.DTOs;
using API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Provides authenticated access to the shared topic catalogue.
/// </summary>
/// <param name="service">The application service that handles these endpoints.</param>
[ApiController]
[Route("api/v1/topics")]
public class TopicsController(ITopicService service) : ControllerBase
{
    private readonly ITopicService _service = service;

    /// <summary>
    /// Lists shared topics in alphabetical order.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The topic catalogue, ordered by name.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Topic>>> GetTopics(CancellationToken cancellationToken)
    {
        return Ok(await _service.GetTopics(cancellationToken));
    }
}
