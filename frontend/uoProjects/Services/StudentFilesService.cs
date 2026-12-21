using Microsoft.AspNetCore.Components.Forms;
using uoProjects.Models;

namespace uoProjects.Services;

public class StudentFilesService(HttpClient httpClient, NotificationService notifications) : HttpBaseService(httpClient, notifications)
{
    private readonly NotificationService _notifications = notifications;
    public const long MaxFileBytes = 2 * 1024 * 1024;
    private static readonly HttpClient Storage = new() { Timeout = TimeSpan.FromSeconds(60) };
    private const string Own = "api/v1/students/me/files";
    public Task<List<StudentFile>?> ListAsync(Guid? inquiryId = null, CancellationToken cancellationToken = default) => GetAsync<List<StudentFile>>(
        inquiryId is { } id ? $"api/v1/inquiries/{id}/files" : Own, "Could not load files.", cancellationToken);
    public Task<SignedUrl?> UrlAsync(Guid fileId, Guid? inquiryId = null) => GetAsync<SignedUrl>(
        inquiryId is { } id ? $"api/v1/inquiries/{id}/files/{fileId}/url" : $"{Own}/{fileId}/url", "Could not open the file.");
    public Task<bool> RemoveAsync(AttachmentKind kind) => SendAsync(HttpMethod.Delete, $"{Own}/{kind}", "Could not remove the file.");

    public async Task<StudentFile?> UploadAsync(AttachmentKind kind, IBrowserFile file)
    {
        if (file.ContentType != "application/pdf" || file.Size is 0 or > MaxFileBytes)
        {
            _notifications.Error("Choose a PDF of at most 2 MB.");
            return null;
        }
        var signed = await SendAsync<SignedUrl>(HttpMethod.Post, $"{Own}/upload-url", new { kind }, "Could not start the upload.");
        if (signed?.StoragePath is null)
        {
            return null;
        }

        try
        {
            await using var stream = file.OpenReadStream(MaxFileBytes);
            using var content = new StreamContent(stream);
            content.Headers.ContentType = new("application/pdf");
            using var response = await Storage.PutAsync(signed.Url, content);
            if (!response.IsSuccessStatusCode)
            {
                _notifications.Error("The file could not be uploaded.");
                return null;
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or TaskCanceledException)
        {
            _notifications.Error("The file could not be uploaded.");
            return null;
        }
        return await SendAsync<StudentFile>(HttpMethod.Post, Own,
            new { storagePath = signed.StoragePath, kind, mimeType = "application/pdf", sizeBytes = file.Size }, "Could not save the file.");
    }
}
