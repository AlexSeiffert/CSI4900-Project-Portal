using Microsoft.AspNetCore.Components;
using uoProjects.Admin;
using uoProjects.Auth;

namespace uoProjects.Pages;

public partial class AdminHome
{
    [Inject] private AuthSession Auth { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;
    [Parameter] public string? Tab { get; set; }
    [Parameter] public string? ItemId { get; set; }
    private string current = "insights";
    private readonly AdminActions actions = new(() => Task.CompletedTask);
    protected override void OnParametersSet() => current = AdminShell.Normalize(Tab);
    private async Task SignOutAsync()
    {
        await Auth.SignOutAsync();
        Nav.NavigateTo("/login", replace: true);
    }
}
