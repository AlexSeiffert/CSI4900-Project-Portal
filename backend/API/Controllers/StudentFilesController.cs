using API.Auth;
using API.DTOs;
using API.DTOs.Request;
using API.Services;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Lets students manage their current private résumé and transcript.
/// </summary>
/// <param name="files">The service that manages private student profile documents.</param>
[ApiController]
[Route("api/v1/students/me/files")]
public class StudentFilesController(StudentFileService files) : ControllerBase
{
    private Guid StudentId => User.GetRequiredUserId();
    private bool IsStudent => User.FindFirst(ClaimsPrincipalExtensions.UserRoleClaim)?.Value == "student";

    /// <summary>
    /// Lists the signed-in student's current résumé and transcript metadata.
    /// </summary>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>The current profile files, or a forbidden response for a non-student caller.</returns>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    [HttpGet]
    public async Task<ActionResult<List<StudentFile>>> List(CancellationToken ct) => IsStudent ? Ok(await files.ListOwn(StudentId, ct)) : Forbid();

    /// <summary>
    /// Creates a signed upload URL for one of the signed-in student's profile PDFs.
    /// </summary>
    /// <param name="request">The kind of profile PDF to upload: résumé or transcript.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>The upload URL and storage path, or a forbidden response for a non-student caller.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The document kind is invalid, or storage is unavailable or refuses the request.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpPost("upload-url")]
    public async Task<ActionResult<SignedUrl>> Upload(CreateUploadUrl request, CancellationToken ct) => IsStudent ? Ok(await files.Upload(StudentId, request, ct)) : Forbid();

    /// <summary>
    /// Registers an uploaded profile PDF, replacing the current document of the same kind.
    /// </summary>
    /// <param name="request">The uploaded object path, document kind, PDF MIME type, and size in bytes.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>The registered file metadata, or a forbidden response for a non-student caller.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The supplied PDF metadata or owner path is invalid.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpPost]
    public async Task<ActionResult<StudentFile>> Register(RegisterAttachment request, CancellationToken ct) => IsStudent ? Ok(await files.Register(StudentId, request, ct)) : Forbid();

    /// <summary>
    /// Removes current profile-file metadata and revokes future access through that registration.
    /// </summary>
    /// <param name="kind">The profile document kind: résumé or transcript.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>A no-content result when the operation succeeds.</returns>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="204">The operation completed without a response body.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    [HttpDelete("{kind}")]
    public async Task<IActionResult> Remove(API.Models.AttachmentKind kind, CancellationToken ct)
    {
        if (!IsStudent)
        {
            return Forbid();
        }

        await files.Remove(StudentId, kind, ct);
        return NoContent();
    }

    /// <summary>
    /// Creates a short-lived view URL for the signed-in student's profile PDF.
    /// </summary>
    /// <param name="fileId">The profile file ID.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>A signed PDF view URL, or a forbidden response for a non-student caller.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The file is inaccessible, or storage is unavailable or refuses the request.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    [HttpGet("{fileId:guid}/url")]
    public async Task<ActionResult<SignedUrl>> DownloadUrl(Guid fileId, CancellationToken ct) => IsStudent ? Ok(await files.OwnUrl(StudentId, fileId, ct)) : Forbid();
}
