using API.Auth;
using API.DTOs;
using API.DTOs.Request;
using API.Services;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/v1/students/me/files")]
public class StudentFilesController(StudentFileService files) : ControllerBase
{
    private Guid StudentId => User.GetRequiredUserId();
    private bool IsStudent => User.FindFirst(ClaimsPrincipalExtensions.UserRoleClaim)?.Value == "student";

    [HttpGet]
    public async Task<ActionResult<List<StudentFile>>> List(CancellationToken ct) => IsStudent ? Ok(await files.ListOwn(StudentId, ct)) : Forbid();

    [HttpPost("upload-url")]
    public async Task<ActionResult<SignedUrl>> Upload(CreateUploadUrl request, CancellationToken ct) => IsStudent ? Ok(await files.Upload(StudentId, request, ct)) : Forbid();

    [HttpPost]
    public async Task<ActionResult<StudentFile>> Register(RegisterAttachment request, CancellationToken ct) => IsStudent ? Ok(await files.Register(StudentId, request, ct)) : Forbid();

    [HttpDelete("{kind}")]
    public async Task<IActionResult> Remove(API.Models.AttachmentKind kind, CancellationToken ct)
    {
        if (!IsStudent) return Forbid();
        await files.Remove(StudentId, kind, ct);
        return NoContent();
    }

    [HttpGet("{fileId:guid}/url")]
    public async Task<ActionResult<SignedUrl>> DownloadUrl(Guid fileId, CancellationToken ct) => IsStudent ? Ok(await files.OwnUrl(StudentId, fileId, ct)) : Forbid();
}
