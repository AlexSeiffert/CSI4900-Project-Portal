using Microsoft.AspNetCore.Components;
using uoProjects.Auth;
using uoProjects.Models;
using uoProjects.Services;

namespace uoProjects.Pages;

public partial class Projects : IDisposable
{
    [Inject] private ProjectsService ProjectsService { get; set; } = default!;
    [Inject] private AuthSession Auth { get; set; } = default!;
    [Inject] private SavedProjectsService SavedProjects { get; set; } = default!;
    private CataloguePage? result;
    private Guid? studentId;
    private Guid? saving;
    private bool Saved(Guid id) => result?.Items.FirstOrDefault(row => row.Project.Id == id)?.Saved == true;
    private bool loaded;
    private string query = "";
    private string status = "";
    private IReadOnlyCollection<Guid> selectedTopics = [];
    private ReadRequest request = new(PageSize: 10, Sort: "Project");
    private CancellationTokenSource? pending;
    private readonly CancellationTokenSource lifetime = new();
    private static readonly (string Value, string Label)[] StatusOptions =
        [("", "All statuses"), ("Available", "Available"), ("Taken", "Taken"), ("Unavailable", "Unavailable"), ("Archived", "Archived")];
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
        var user = await Auth.GetUserAsync();
        studentId = user?.Role == "student" ? user.Id : null;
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
                status == "Taken" ? ProjectStatus.Available : Enum.TryParse<ProjectStatus>(status, out var value) ? value : null,
                ct: token, taken: status == "Taken" ? true : status == "Available" ? false : null);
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
    private async Task ToggleSavedAsync(Project project)
    {
        if (studentId is not { } id || saving is not null) return;
        saving = project.Id;
        try
        {
            if (await (Saved(project.Id) ? SavedProjects.RemoveAsync(id, project.Id) : SavedProjects.SaveAsync(id, project.Id))
                && !lifetime.IsCancellationRequested)
                await RefreshAsync();
        }
        finally { saving = null; }
    }
    public void Dispose() { lifetime.Cancel(); pending?.Cancel(); lifetime.Dispose(); }
}
