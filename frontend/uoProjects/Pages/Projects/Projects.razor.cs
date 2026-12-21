using Microsoft.AspNetCore.Components;
using uoProjects.Auth;
using uoProjects.Models;
using uoProjects.Services;

namespace uoProjects.Pages;

public partial class Projects
{
    [Inject] private ProjectsService ProjectsService { get; set; } = default!;
    [Inject] private SupervisorsService SupervisorsService { get; set; } = default!;
    [Inject] private SavedProjectsService SavedProjects { get; set; } = default!;
    [Inject] private AuthSession Auth { get; set; } = default!;

    private List<Project>? projects;
    private Guid? studentId;
    private HashSet<Guid> saved = [];
    private Guid? saving;
    private Dictionary<Guid, Supervisor>? supervisors;
    private bool loaded;
    private string query = "";
    private string status = "";
    private IReadOnlyCollection<Guid> selectedTopics = [];
    private static readonly (string Value, string Label)[] StatusOptions =
    [
        ("", "All statuses"),
        ("Available", "Available"),
        ("Taken", "Taken"),
        ("Unavailable", "Unavailable"),
        ("Archived", "Archived")
    ];

    private IEnumerable<Topic> Topics => (projects ?? []).SelectMany(p => p.Topics ?? []).DistinctBy(t => t.Id).OrderBy(t => t.Name);
    private string TopicName(Guid id) => Topics.FirstOrDefault(t => t.Id == id)?.Name ?? "";
    private string SupervisorName(Project project) => supervisors?.GetValueOrDefault(project.SupervisorId)?.DisplayName ?? "Supervisor unavailable";
    private static string StatusOf(Project project) => project.Taken && project.Status == ProjectStatus.Available ? "Taken" : project.Status.ToString();
    private void ClearTopics() => selectedTopics = [];
    private IEnumerable<Project> Filtered => (projects ?? []).Where(p =>
        (status.Length == 0 || StatusOf(p) == status) &&
        (selectedTopics.Count == 0 || (p.Topics ?? []).Any(t => selectedTopics.Contains(t.Id))) &&
        (p.Title.Contains(query, StringComparison.OrdinalIgnoreCase) || p.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
         SupervisorName(p).Contains(query, StringComparison.OrdinalIgnoreCase) || (p.Topics ?? []).Any(t => t.Name.Contains(query, StringComparison.OrdinalIgnoreCase))));

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        loaded = false;
        var projectsTask = ProjectsService.GetProjectsWithTopicsAsync();
        var supervisorsTask = SupervisorsService.ListAsync();
        await Task.WhenAll(projectsTask, supervisorsTask);
        projects = await projectsTask;
        supervisors = (await supervisorsTask)?.ToDictionary(s => s.UserId);
        var user = await Auth.GetUserAsync();
        if (user?.Role == "student")
        {
            studentId = user.Id;
            saved = [.. (await SavedProjects.ListAsync(user.Id) ?? []).Select(p => p.Id)];
        }
        loaded = true;
    }

    private async Task ToggleSavedAsync(Project project)
    {
        if (studentId is not { } id || saving is not null) return;
        saving = project.Id;
        var on = !saved.Contains(project.Id);
        if (await (on ? SavedProjects.SaveAsync(id, project.Id) : SavedProjects.RemoveAsync(id, project.Id)))
        {
            if (on) saved.Add(project.Id); else saved.Remove(project.Id);
        }
        saving = null;
    }
}
