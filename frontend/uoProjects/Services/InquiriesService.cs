using uoProjects.Models;

namespace uoProjects.Services;

public class InquiriesService(HttpClient httpClient, NotificationService notifications) : HttpBaseService(httpClient, notifications)
{
    public Task<List<Inquiry>?> ListAsync(CancellationToken cancellationToken = default)
    {
        return GetAsync<List<Inquiry>>("api/v1/inquiries", "Could not load inquiries.", cancellationToken);
    }

    public Task<List<Inquiry>?> ListForStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        return GetAsync<List<Inquiry>>($"api/v1/inquiries/students/{studentId}", "Could not load your requests.", cancellationToken);
    }

    public Task<List<Inquiry>?> ListForSupervisorAsync(Guid supervisorId, CancellationToken cancellationToken = default)
    {
        return GetAsync<List<Inquiry>>($"api/v1/inquiries/supervisors/{supervisorId}", "Could not load your inquiries.", cancellationToken);
    }

    public Task<Inquiry?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return GetAsync<Inquiry>($"api/v1/inquiries/{id}", "Could not load the request.", cancellationToken);
    }

    public Task<Inquiry?> CreateAsync(Guid requestKey, Guid? projectId, Guid? supervisorId, string? message, List<string> partnerEmails) =>
        SendAsync<Inquiry>(HttpMethod.Post, "api/v1/inquiries", new { requestKey, projectId, supervisorId, message, partnerEmails }, "Could not save the request.");

    public Task<Inquiry?> UpdateDraftAsync(Guid id, Guid? projectId, Guid? supervisorId, string? message, List<string> partnerEmails) =>
        SendAsync<Inquiry>(HttpMethod.Put, $"api/v1/inquiries/{id}", new { projectId, supervisorId, message, partnerEmails }, "Could not save the request.");

    public Task<Inquiry?> AddMemberAsync(Guid id, string email)
    {
        return SendAsync<Inquiry>(HttpMethod.Post, $"api/v1/inquiries/{id}/members", new { email }, "Could not add that student.");
    }

    public Task<bool> RemoveMemberAsync(Guid id, Guid studentId)
    {
        return SendAsync(HttpMethod.Delete, $"api/v1/inquiries/{id}/members/{studentId}", "Could not remove that student.");
    }

    public Task<Inquiry?> MarkSentAsync(Guid id)
    {
        return SendAsync<Inquiry>(HttpMethod.Post, $"api/v1/inquiries/{id}/send", null, "Could not mark the request as sent.");
    }

    public Task<Inquiry?> OfferAsync(Guid id)
    {
        return SendAsync<Inquiry>(HttpMethod.Post, $"api/v1/inquiries/{id}/offer", null, "Could not offer a match.");
    }

    public Task<Inquiry?> CloseAsync(Guid id)
    {
        return SendAsync<Inquiry>(HttpMethod.Post, $"api/v1/inquiries/{id}/close", null, "Could not close the request.");
    }

    public Task<RespondResult?> RespondAsync(Guid id, bool accept)
    {
        return SendAsync<RespondResult>(HttpMethod.Post, $"api/v1/inquiries/{id}/respond", new { accept }, "Could not save your answer.");
    }

    public Task<SignedUrl?> GetAttachmentUrlAsync(Guid id, Guid attachmentId)
    {
        return GetAsync<SignedUrl>($"api/v1/inquiries/{id}/attachments/{attachmentId}/url", "Could not open the file.");
    }

}
