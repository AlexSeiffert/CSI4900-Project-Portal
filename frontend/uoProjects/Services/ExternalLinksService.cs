using Microsoft.JSInterop;
using uoProjects.Auth;

namespace uoProjects.Services;

public class ExternalLinksService(HttpClient http, AuthSession auth, IJSRuntime js, NotificationService notifications)
{
    public async Task OpenPdfAsync(string path)
    {
        var user = await auth.GetUserAsync();
        if (user is null)
        {
            notifications.Error("Sign in again to open your PDF.");
            return;
        }
        var endpoint = new Uri(http.BaseAddress!, path);
        if (!http.BaseAddress!.IsBaseOf(endpoint))
        {
            throw new InvalidOperationException("File links must use the configured API.");
        }

        try
        {
            if (!await js.InvokeAsync<bool>("requestOutlook.openPdf", endpoint.AbsoluteUri, user.AccessToken))
            {
                notifications.Error("Your browser blocked the PDF tab. Allow pop-ups for this site and try again.");
            }
        }
        catch (JSException)
        {
            notifications.Error("The PDF tab could not be opened. Please try again.");
        }
    }
}
