using API.Auth;
using API.DTOs;
using API.Services;
using API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using API.DTOs.Request;

namespace API.Controllers;

/// <summary>
/// Provides authenticated endpoints for group inquiries, offers, and private documents.
/// </summary>
/// <param name="service">The application service that handles these endpoints.</param>
[ApiController]
[Route("api/v1/inquiries")]
public class InquiriesController(IInquiryService service) : ControllerBase
{
    private readonly IInquiryService _service = service;

    private Caller Caller => new(User.GetRequiredUserId(), User.IsAdmin());

    /// <summary>
    /// Lists inquiries visible through the configured data access rules.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries and their memberships.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Inquiry>>> GetInquiries(CancellationToken cancellationToken)
    {
        return Ok(await _service.GetInquiries(cancellationToken));
    }

    /// <summary>
    /// Lists inquiries in which the specified student remains a member.
    /// </summary>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries containing the student.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet("students/{studentId:guid}")]
    public async Task<ActionResult<IEnumerable<Inquiry>>> GetInquiriesByStudentId(Guid studentId, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetInquiriesByStudentId(studentId, cancellationToken));
    }

    /// <summary>
    /// Lists inquiries addressed to the specified supervisor.
    /// </summary>
    /// <param name="supervisorId">The supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries and member names available to the query.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet("supervisors/{supervisorId:guid}")]
    public async Task<ActionResult<IEnumerable<Inquiry>>> GetInquiriesBySupervisorId(Guid supervisorId, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetInquiriesBySupervisorId(supervisorId, cancellationToken));
    }

    /// <summary>
    /// Lists inquiries concerning the specified project.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries linked to the project.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpGet("projects/{projectId:guid}")]
    public async Task<ActionResult<IEnumerable<Inquiry>>> GetInquiriesByProjectId(Guid projectId, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetInquiriesByProjectId(projectId, cancellationToken));
    }

    /// <summary>
    /// Retrieves inquiry details subject to the caller's access and document permissions.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The inquiry details, permitted attachments, and member email addresses.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry does not exist or the caller cannot view it.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    [HttpGet("{inquiryId:guid}")]
    [ProducesResponseType<Inquiry>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Inquiry>> GetInquiryById(Guid inquiryId, CancellationToken cancellationToken)
    {
        return await _service.GetInquiryById(inquiryId, Caller, cancellationToken);
    }

    /// <summary>
    /// Creates or reuses a draft for the signed-in student and validates the entire group.
    /// </summary>
    /// <param name="request">The target, message, partner emails, and request key; the creator is taken from the signed-in user.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The new draft, or the existing inquiry associated with the request key.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The request key, target, or group is invalid, or a selected student is already committed.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="201">The requested result.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpPost]
    [ProducesResponseType<Inquiry>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Inquiry>> CreateInquiry(CreateInquiry request, CancellationToken cancellationToken)
    {
        // the inquiry's creator is taken from the login token, not from anything the client types in
        if (User.FindFirst(ClaimsPrincipalExtensions.UserRoleClaim)?.Value != "student")
        {
            return Forbid();
        }

        request.StudentId = User.GetRequiredUserId();
        var result = await _service.CreateInquiry(request, cancellationToken);
        return CreatedAtAction(nameof(GetInquiryById), new { inquiryId = result.Id }, result);
    }

    /// <summary>
    /// Replaces an unsent inquiry's message and group without changing its target.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="request">The replacement message and partner emails; target identifiers must remain unchanged.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated draft and its member details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry is inaccessible, the caller is not its draft creator, or the replacement target or group is invalid.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpPut("{inquiryId:guid}")]
    public async Task<ActionResult<Inquiry>> UpdateDraft(Guid inquiryId, CreateInquiry request, CancellationToken cancellationToken)
    {
        if (User.FindFirst(ClaimsPrincipalExtensions.UserRoleClaim)?.Value != "student")
        {
            return Forbid();
        }

        return await _service.UpdateDraft(inquiryId, request, Caller, cancellationToken);
    }

    /// <summary>
    /// Adds a registered, uncommitted student to an inquiry draft.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="request">The email address of the registered student to add.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated inquiry and its member details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry is inaccessible, the caller cannot edit it, or the requested member violates draft group rules.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpPost("{inquiryId:guid}/members")]
    [ProducesResponseType<Inquiry>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Inquiry>> AddMember(Guid inquiryId, AddInquiryMember request, CancellationToken cancellationToken)
    {
        return await _service.AddMember(inquiryId, request, Caller, cancellationToken);
    }

    /// <summary>
    /// Removes a draft partner or lets a non-creator leave an unsettled inquiry.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A no-content result when the operation succeeds.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry or membership is inaccessible, the creator would be removed, or the caller cannot remove this member.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="204">The operation completed without a response body.</response>
    [HttpDelete("{inquiryId:guid}/members/{studentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveMember(Guid inquiryId, Guid studentId, CancellationToken cancellationToken)
    {
        await _service.RemoveMember(inquiryId, studentId, Caller, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Records the first sending confirmation without reopening a later inquiry state.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The inquiry with its original sending confirmation preserved on retries.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry is inaccessible or the caller is not allowed to confirm sending.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpPost("{inquiryId:guid}/send")]
    [ProducesResponseType<Inquiry>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Inquiry>> MarkSent(Guid inquiryId, CancellationToken cancellationToken)
    {
        return await _service.MarkSent(inquiryId, Caller, cancellationToken);
    }

    /// <summary>
    /// Offers a sent inquiry to eligible group members.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The inquiry with eligible members awaiting a response.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry is inaccessible, is not sent, or the caller cannot offer it.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpPost("{inquiryId:guid}/offer")]
    [ProducesResponseType<Inquiry>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Inquiry>> Offer(Guid inquiryId, CancellationToken cancellationToken)
    {
        return await _service.Offer(inquiryId, Caller, cancellationToken);
    }

    /// <summary>
    /// Closes an inquiry without releasing permanent student commitments.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The closed inquiry and its permitted related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry is inaccessible, is already closed, or the caller cannot close it.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    [HttpPost("{inquiryId:guid}/close")]
    [ProducesResponseType<Inquiry>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Inquiry>> Close(Guid inquiryId, CancellationToken cancellationToken)
    {
        return await _service.Close(inquiryId, Caller, cancellationToken);
    }

    /// <summary>
    /// Applies a member's response to an offer; acceptance permanently commits the student.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="request">Whether the caller accepts or declines the offer.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The resulting inquiry status and the IDs of other open offers affected by acceptance.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The caller has no pending response on an accessible open offer.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpPost("{inquiryId:guid}/respond")]
    [ProducesResponseType<RespondResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RespondResult>> Respond(Guid inquiryId, RespondToInquiry request, CancellationToken cancellationToken)
    {
        return await _service.Respond(inquiryId, request.Accept!.Value, Caller, cancellationToken);
    }

    /// <summary>
    /// Lists the current profile files the caller may view for an inquiry.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="files">The request-scoped service that enforces profile-file access.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>Own file metadata for a student, or eligible group file metadata for the receiving supervisor.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry is inaccessible or the caller is an administrator.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    [HttpGet("{inquiryId:guid}/files")]
    public async Task<ActionResult<List<StudentFile>>> Files(Guid inquiryId, [FromServices] StudentFileService files, CancellationToken ct) =>
        Ok(await files.ListForInquiry(inquiryId, Caller, ct));

    /// <summary>
    /// Creates a view URL for a profile PDF the caller may read through an inquiry.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="fileId">The profile file ID.</param>
    /// <param name="files">The request-scoped service that enforces profile-file access.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>A signed PDF view URL that expires after five minutes.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry or file is inaccessible, or storage is unavailable or refuses the request.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    [HttpGet("{inquiryId:guid}/files/{fileId:guid}/url")]
    public async Task<ActionResult<SignedUrl>> FileUrl(Guid inquiryId, Guid fileId, [FromServices] StudentFileService files, CancellationToken ct) =>
        await files.InquiryUrl(inquiryId, fileId, Caller, ct);

    /// <summary>
    /// Creates a short-lived view URL for an authorized legacy inquiry attachment.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="attachmentId">The legacy inquiry attachment ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A signed download URL that expires after five minutes.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The attachment is inaccessible, or storage is unavailable or refuses the request.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="404">The requested record does not exist or is not accessible.</response>
    [HttpGet("{inquiryId:guid}/attachments/{attachmentId:guid}/url")]
    [ProducesResponseType<SignedUrl>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SignedUrl>> CreateDownloadUrl(Guid inquiryId, Guid attachmentId, CancellationToken cancellationToken)
    {
        return await _service.CreateDownloadUrl(inquiryId, attachmentId, Caller, cancellationToken);
    }
}
