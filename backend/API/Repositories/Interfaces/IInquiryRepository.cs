using API.Models;

namespace API.Repositories.Interfaces;

/// <summary>
/// Persists inquiries, memberships, and permanent student commitments.
/// </summary>
public interface IInquiryRepository
{
    /// <summary>
    /// Lists inquiries visible through the configured data access rules.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries and their memberships.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Inquiry>> GetInquiries(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists inquiries in which the specified student remains a member.
    /// </summary>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries containing the student.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Inquiry>> GetInquiriesByStudentId(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists inquiries addressed to the specified supervisor.
    /// </summary>
    /// <param name="supervisorId">The supervisor account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries and member names available to the query.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Inquiry>> GetInquiriesBySupervisorId(Guid supervisorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists inquiries concerning the specified project.
    /// </summary>
    /// <param name="projectId">The project ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The visible inquiries linked to the project.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<List<Inquiry>> GetInquiriesByProjectId(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a tracked inquiry with its related profiles, project, memberships, and attachments.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The inquiry and its relations, or <see langword="null"/> if no visible inquiry matches.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Inquiry?> GetInquiryById(Guid inquiryId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up a previous inquiry creation attempt for the specified student.
    /// </summary>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="requestKey">The stable creation key used to recognize retries by the same student.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The existing inquiry with its relations, or <see langword="null"/> if the key has not been used.</returns>
    /// <exception cref="System.OperationCanceledException">The operation is cancelled.</exception>
    Task<Inquiry?> FindByRequestKey(Guid studentId, Guid requestKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a student has permanently accepted an inquiry.
    /// </summary>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns><see langword="true"/> if the student has a commitment, including after inquiry closure; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="System.OperationCanceledException">The operation is cancelled.</exception>
    Task<bool> IsCommitted(Guid studentId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Identifies the students in a group who have permanently accepted an inquiry.
    /// </summary>
    /// <param name="studentIds">The student account IDs to check.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The requested student IDs that have a permanent commitment.</returns>
    /// <exception cref="System.OperationCanceledException">The operation is cancelled.</exception>
    Task<Guid[]> GetCommittedStudentIds(IReadOnlyCollection<Guid> studentIds, CancellationToken cancellationToken = default);


    /// <summary>
    /// Records the first sending confirmation without reopening a later inquiry state.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="studentId">The confirming student account ID; PostgreSQL derives the sender from the database caller.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The inquiry with its original sending confirmation preserved on retries.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Inquiry> MarkSent(Guid inquiryId, Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Offers a sent inquiry to eligible group members.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The inquiry with eligible members awaiting a response.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Inquiry> Offer(Guid inquiryId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists an inquiry and its memberships, serializing creation attempts with the same student and request key.
    /// </summary>
    /// <param name="inquiry">The tracked inquiry whose state and relationships are being persisted.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The persisted inquiry and its relations, or the existing inquiry for the same creation key.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Inquiry> CreateInquiry(Inquiry inquiry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up a registered student by normalized email without exposing user account rows.
    /// </summary>
    /// <param name="email">The student email address; matching ignores surrounding whitespace and case.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The student account ID, or <see langword="null"/> if no registered student matches.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Guid?> FindStudentIdByEmail(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the member email addresses the caller may access for an inquiry.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A dictionary mapping student account IDs to their email addresses.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<Dictionary<Guid, string>> GetMemberEmails(Guid inquiryId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically replaces a tracked draft's message and group membership.
    /// </summary>
    /// <param name="inquiry">The tracked inquiry whose state and relationships are being persisted.</param>
    /// <param name="message">The replacement message, or null to clear it.</param>
    /// <param name="memberIds">The complete replacement set of student account IDs, including the creator.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task that completes when the draft changes are committed.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The inquiry was sent before the locked draft update could proceed.</exception>
    /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateException">The draft changes violate database constraints or permissions.</exception>
    /// <exception cref="System.OperationCanceledException">The operation is cancelled.</exception>
    Task UpdateDraft(Inquiry inquiry, string? message, IReadOnlyList<Guid> memberIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists a draft membership subject to database group and commitment rules.
    /// </summary>
    /// <param name="member">The inquiry membership to add.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task that completes when the membership is saved.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task AddMember(InquiryMember member, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a membership and lets database rules enforce permitted removal.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns><see langword="true"/> if a membership was removed; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<bool> RemoveMember(Guid inquiryId, Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists pending changes to a tracked inquiry.
    /// </summary>
    /// <param name="inquiry">The tracked inquiry whose state and relationships are being persisted.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task that completes when the tracked changes are saved.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task SaveInquiry(Inquiry inquiry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies a member's response to an offer; acceptance permanently commits the student.
    /// </summary>
    /// <param name="inquiryId">The inquiry ID.</param>
    /// <param name="studentId">The student account ID.</param>
    /// <param name="accept">Whether to permanently accept the offer; false declines it and removes the membership.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The resulting inquiry status and the IDs of other open offers affected by acceptance.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<RespondOutcome> Respond(Guid inquiryId, Guid studentId, bool accept, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists metadata for a legacy inquiry attachment.
    /// </summary>
    /// <param name="attachment">The legacy attachment metadata to save.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The saved attachment metadata.</returns>
    /// <exception cref="API.Exceptions.RepositoryException">The database operation fails or a database rule rejects the change.</exception>
    Task<InquiryAttachment> AddAttachment(InquiryAttachment attachment, CancellationToken cancellationToken = default);
}
