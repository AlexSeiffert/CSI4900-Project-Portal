using uoProjects.Models;

namespace uoProjects.Services;

public class SettingsService(HttpClient httpClient, NotificationService notifications) : HttpBaseService(httpClient, notifications)
{
    public Task<AppSettings?> GetAsync(CancellationToken cancellationToken = default)
    {
        return GetAsync<AppSettings>("api/v1/settings", "Could not load the settings.", cancellationToken);
    }

    public Task<AppSettings?> UpdateAsync(UpdateAppSettings request)
    {
        return SendAsync<AppSettings>(HttpMethod.Put, "api/v1/settings", request, "Could not save the settings.");
    }
}
