using Microsoft.AspNetCore.Components;
using uoProjects.Auth;
using uoProjects.Models;
using uoProjects.Services;

namespace uoProjects.Pages;

public partial class Projects : IDisposable
{
    [Inject] private ProjectsService ProjectsService { get; set; } = default!;
    [Inject] private AuthSession Auth { get; set; } = default!;
    private CataloguePage? result;
    private bool loaded;
    private bool supervisorView;
    private string query = "";
    private string status = "";
    private IReadOnlyCollection<Guid> selectedTopics = [];
    private ReadRequest request = new(PageSize: 10, Sort: "Project");
    private CancellationTokenSource? pending;
    private readonly CancellationTokenSource lifetime = new();
    private static readonly (string Value, string Label)[] StatusOptions =
        [("", "All statuses"), ("Available", "Available"), ("Unavailable", "Unavailable"), ("Archived", "Archived")];
    private IEnumerable<Topic> Topics => result?.Topics ?? [];
    private string TopicName(Guid id) => Topics.FirstOrDefault(t => t.Id == id)?.Name ?? "";
    private string SupervisorName(Project project) => result?.Items.FirstOrDefault(r => r.Project.Id == project.Id)?.SupervisorName ?? "Supervisor unavailable";
    private Task ClearTopics() => SetTopicsAsync([]);
    private Task SetTopicsAsync(IEnumerable<Guid> values) { selectedTopics = values.ToArray(); return RefreshAsync(); }
    private Task SetStatusAsync(string value) { status = value; return RefreshAsync(); }
    private Task SearchAsync(string value) { query = value; request = request with { Page = 1 }; return LoadAsync(true); }
    private Task RefreshAsync() { request = request with { Page = 1 }; return LoadAsync(); }
    private Task SortAsync((string Column, bool Descending) sort) { request = request with { Page = 1, Sort = sort.Column, Descending = sort.Descending }; return LoadAsync(); }
    private Task PreviousAsync() { request = request with { Page = request.Page - 1 }; return LoadAsync(); }
    private Task NextAsync() { request = request with { Page = request.Page + 1 }; return LoadAsync(); }
    protected override async Task OnInitializedAsync()
    {
        supervisorView = (await Auth.GetUserAsync())?.Role == "supervisor";
        await LoadAsync();
    }
    private Task LoadAsync() => LoadAsync(false);
    private async Task LoadAsync(bool debounce)
    {
        pending?.Cancel();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        pending = cancellation;
        var token = cancellation.Token;
        loaded = false;
        try
        {
            if (debounce)
            {
                await Task.Delay(150, token);
            }

            var page = await ProjectsService.CatalogueAsync(request with { Search = query }, selectedTopics,
                Enum.TryParse<ProjectStatus>(status, out var value) ? value : null, ct: token);
            token.ThrowIfCancellationRequested();
            result = page;
            loaded = true;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally { if (pending == cancellation)
            {
                pending = null;
            }
        }
    }
    public void Dispose() { lifetime.Cancel(); pending?.Cancel(); lifetime.Dispose(); }
}
