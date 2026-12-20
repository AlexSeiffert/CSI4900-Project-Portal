using API.DTOs;
using API.DTOs.Request;
using API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/v1/settings")]
public class SettingsController(ISettingsService service) : ControllerBase
{
    private readonly ISettingsService _service = service;

    [HttpGet]
    [ProducesResponseType<AppSettings>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AppSettings>> GetSettings(CancellationToken cancellationToken)
    {
        return await _service.GetSettings(cancellationToken);
    }

    [Authorize(Policy = "Admin")]
    [HttpPut]
    [ProducesResponseType<AppSettings>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AppSettings>> UpdateSettings(UpdateAppSettings request, CancellationToken cancellationToken)
    {
        return await _service.UpdateSettings(request, cancellationToken);
    }
}
