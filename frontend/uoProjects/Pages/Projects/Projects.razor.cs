using Microsoft.AspNetCore.Components;
using uoProjects.Auth;
using uoProjects.Models;
using uoProjects.Services;

namespace uoProjects.Pages;

public partial class Projects
{
    [Inject] private ProjectsService ProjectsService { get; set; } = default!;
    [Inject] private SupervisorsService SupervisorsService { get; set; } = default!;
    [Inject] private AuthSession Auth { get; set; } = default!;

    private List<Project>? projects;
    private Dictionary<Guid, Supervisor>? supervisors;
    private bool loaded;
    private bool supervisorView;
    private string query = "";
    private string status = "";
    private IReadOnlyCollection<Guid> selectedTopics = [];
    private static readonly (string Value, string Label)[] StatusOptions =
    [
        ("", "All statuses"),
        ("Available", "Available"),
        ("Unavailable", "Unavailable"),
        ("Archived", "Archived")
    ];

    private IEnumerable<Topic> Topics => (projects ?? []).SelectMany(p => p.Topics ?? []).DistinctBy(t => t.Id).OrderBy(t => t.Name);
    private string TopicName(Guid id) => Topics.FirstOrDefault(t => t.Id == id)?.Name ?? "";
    private string SupervisorName(Project project) => supervisors?.GetValueOrDefault(project.SupervisorId)?.DisplayName ?? "Supervisor unavailable";
    private void ClearTopics() => selectedTopics = [];
    private IEnumerable<Project> Filtered => (projects ?? []).Where(p =>
        (status.Length == 0 || p.Status.ToString() == status) &&
        (selectedTopics.Count == 0 || (p.Topics ?? []).Any(t => selectedTopics.Contains(t.Id))) &&
        (p.Title.Contains(query, StringComparison.OrdinalIgnoreCase) || p.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
         SupervisorName(p).Contains(query, StringComparison.OrdinalIgnoreCase) || (p.Topics ?? []).Any(t => t.Name.Contains(query, StringComparison.OrdinalIgnoreCase))));

    protected override async Task OnInitializedAsync()
    {
        var userTask = Auth.GetUserAsync();
        var loadTask = LoadAsync();
        supervisorView = (await userTask)?.Role == "supervisor";
        await loadTask;
    }

    private async Task LoadAsync()
    {
        loaded = false;
        var projectsTask = ProjectsService.GetProjectsWithTopicsAsync();
        var supervisorsTask = SupervisorsService.ListAsync();
        await Task.WhenAll(projectsTask, supervisorsTask);
        projects = await projectsTask;
        supervisors = (await supervisorsTask)?.ToDictionary(s => s.UserId);
        loaded = true;
    }
}
