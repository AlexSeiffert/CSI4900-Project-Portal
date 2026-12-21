using Microsoft.AspNetCore.Components;
using MudBlazor;
using uoProjects.Auth;
using uoProjects.Models;

namespace uoProjects.Layout;

public partial class SiteShell
{
    [Inject] private AuthSession Auth { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;

    [Parameter, EditorRequired] public string Current { get; set; } = "";
    [Parameter] public RenderFragment? ChildContent { get; set; }

    private SignedInUser? user;

    private record NavItem(string Key, string Label, string Icon);

    private bool Supervising => user?.Role == "supervisor";

    private NavItem[] Items => Supervising
        ?
        [
            new("home", "My Inquiries", Icons.Material.Outlined.Message),
            new("projects", "My Projects", Icons.Material.Outlined.Science),
            new("user", "My Profile", Icons.Material.Outlined.Person),
        ]
        :
        [
            new("home", "My Inquiries", Icons.Material.Outlined.Message),
            new("projects", "Projects", Icons.Material.Outlined.Science),
            new("supervisors", "Supervisors", Icons.Material.Outlined.Groups),
            new("user", "My Profile", Icons.Material.Outlined.Person),
        ];

    protected override async Task OnInitializedAsync()
    {
        var current = await Auth.GetUserAsync();
        if (current is null)
        {
            Nav.NavigateTo("/login", replace: true);
        }
        else if (current.Role == "admin")
        {
            Nav.NavigateTo(AuthSession.HomeFor(current.Role), replace: true);
        }
        else
        {
            user = current;
        }
    }

    private string HrefFor(string key) => key switch
    {
        "home" => AuthSession.HomeFor(user!.Role),
        "projects" when Supervising => "supervisor-home/projects",
        _ => key,
    };

    private async Task SignOutAsync()
    {
        await Auth.SignOutAsync();
        Nav.NavigateTo("/login", replace: true);
    }
}
