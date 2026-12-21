using uoProjects.Models;

namespace uoProjects.Services;

public sealed record ReadRequest(int Page = 1, int PageSize = 25, string Search = "", string Filter = "all", string Sort = "Name", bool Descending = false);

public sealed class PortalReadService(HttpClient http, NotificationService notifications) : HttpBaseService(http, notifications)
{
    public Task<ReadPage<T>?> PageAsync<T>(string resource, ReadRequest q, CancellationToken ct = default,
        Guid? studentId = null, Guid? supervisorId = null, Guid? projectId = null) =>
        GetAsync<ReadPage<T>>(Query($"api/v1/admin/{resource}", new Dictionary<string, string?>
        {
            ["page"] = q.Page.ToString(), ["pageSize"] = q.PageSize.ToString(), ["search"] = q.Search,
            ["filter"] = q.Filter, ["sort"] = q.Sort, ["descending"] = q.Descending.ToString(),
            ["studentId"] = studentId?.ToString(), ["supervisorId"] = supervisorId?.ToString(), ["projectId"] = projectId?.ToString()
        }), "Could not load the table.", ct);

    private static string Query(string path, Dictionary<string, string?> values) => path + "?" + string.Join("&",
        values.Where(p => p.Value is not null).Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value!)}"));

    public Task<AdminRecord?> RecordAsync(string kind, Guid id, CancellationToken ct = default) =>
        GetAsync<AdminRecord>($"api/v1/admin/{kind}/{id}", "Could not load details.", ct);
    public Task<DashboardSummary?> SummaryAsync(CancellationToken ct) => GetAsync<DashboardSummary>("api/v1/admin/summary", "Could not load dashboard totals.", ct);
    public Task<T?> InsightAsync<T>(string area, CancellationToken ct) where T : class =>
        GetAsync<T>($"api/v1/admin/insights/{area}", "Could not load insights.", ct);
}
