using API.DTOs;
using API.DTOs.Request;

namespace API.Services.Interfaces;

/// <summary>
/// Validates inquiry workflows and returns caller-appropriate inquiry details.
/// </summary>
public interface IInquiryService
{
    /// <summary>
    /// Lists inquiries visible through the configured data access rules.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries and their memberships.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<Inquiry>> GetInquiries(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists inquiries in which the specified student remains a member.
    /// </summary>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries containing the student.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<Inquiry>> GetInquiriesByStudentId(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists inquiries addressed to the specified supervisor.
    /// </summary>
    /// <param name="supervisorId">The supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries and member names available to the query.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<Inquiry>> GetInquiriesBySupervisorId(Guid supervisorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists inquiries concerning the specified project.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries linked to the project.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<IEnumerable<Inquiry>> GetInquiriesByProjectId(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves inquiry details subject to the caller's access and document permissions.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="caller">The authenticated caller whose inquiry and document permissions must be checked.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The inquiry details, permitted attachments, and member email addresses.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry does not exist or the caller cannot view it.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<Inquiry> GetInquiryById(Guid inquiryId, Caller caller, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a validated group draft or reuses a request with the same creator and idempotency key.
    /// </summary>
    /// <param name="request">The inquiry target, message, partner emails, creator account ID, and stable request key.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The new draft, or the existing inquiry associated with the request key.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The request key, target, or group is invalid, or a selected student is already committed.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<Inquiry> CreateInquiry(CreateInquiry request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces an unsent inquiry's message and group without changing its target.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="request">The replacement message and partner emails; target identifiers must remain unchanged.</param>
    /// <param name="caller">The authenticated caller whose inquiry and document permissions must be checked.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated draft and its member details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry is inaccessible, the caller is not its draft creator, or the replacement target or group is invalid.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<Inquiry> UpdateDraft(Guid inquiryId, CreateInquiry request, Caller caller, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a registered, uncommitted student to an inquiry draft.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="request">The email address of the registered student to add.</param>
    /// <param name="caller">The authenticated caller whose inquiry and document permissions must be checked.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated inquiry and its member details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry is inaccessible, the caller cannot edit it, or the requested member violates draft group rules.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<Inquiry> AddMember(Guid inquiryId, AddInquiryMember request, Caller caller, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a draft partner or lets a non-creator leave an unsettled inquiry.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="caller">The authenticated caller whose inquiry and document permissions must be checked.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task that completes when the membership is removed.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry or membership is inaccessible, the creator would be removed, or the caller cannot remove this member.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task RemoveMember(Guid inquiryId, Guid studentId, Caller caller, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records the first sending confirmation without reopening a later inquiry state.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="caller">The authenticated caller whose inquiry and document permissions must be checked.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The inquiry with its original sending confirmation preserved on retries.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry is inaccessible or the caller is not allowed to confirm sending.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<Inquiry> MarkSent(Guid inquiryId, Caller caller, CancellationToken cancellationToken = default);

    /// <summary>
    /// Offers a sent inquiry to eligible group members.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="caller">The authenticated caller whose inquiry and document permissions must be checked.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The inquiry with eligible members awaiting a response.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry is inaccessible, is not sent, or the caller cannot offer it.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<Inquiry> Offer(Guid inquiryId, Caller caller, CancellationToken cancellationToken = default);

    /// <summary>
    /// Closes an inquiry without releasing permanent student commitments.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="caller">The authenticated caller whose inquiry and document permissions must be checked.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The closed inquiry and its permitted related details.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry is inaccessible, is already closed, or the caller cannot close it.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<Inquiry> Close(Guid inquiryId, Caller caller, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies a member's response to an offer; acceptance permanently commits the student.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="accept">Whether to permanently accept the offer; false declines it and removes the membership.</param>
    /// <param name="caller">The authenticated caller whose inquiry and document permissions must be checked.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The resulting inquiry status and the IDs of other open offers affected by acceptance.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The caller has no pending response on an accessible open offer.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<RespondResult> Respond(Guid inquiryId, bool accept, Caller caller, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a short-lived view URL for an authorized legacy inquiry attachment.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="attachmentId">The legacy inquiry attachment ID.</param>
    /// <param name="caller">The authenticated caller whose inquiry and document permissions must be checked.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A signed download URL that expires after five minutes.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The attachment is inaccessible, or storage is unavailable or refuses the request.</exception>
    /// <exception cref="API.Exceptions.RepositoryException">The underlying persistence operation fails or is rejected.</exception>
    Task<SignedUrl> CreateDownloadUrl(Guid inquiryId, Guid attachmentId, Caller caller, CancellationToken cancellationToken = default);
}
