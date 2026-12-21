using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using uoProjects.Auth;
using uoProjects.Models;
using uoProjects.Services;

namespace uoProjects.Inquiries;

public partial class RequestComposer : IDisposable
{
    [Inject] private ProjectsService Projects { get; set; } = default!;
    [Inject] private SupervisorsService Supervisors { get; set; } = default!;
    [Inject] private SettingsService Settings { get; set; } = default!;
    [Inject] private InquiriesService Inquiries { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private NotificationService Notifications { get; set; } = default!;

    [Parameter] public Guid? ProjectId { get; set; }
    [Parameter] public Inquiry? Existing { get; set; }
    [Parameter, EditorRequired] public SignedInUser User { get; set; } = default!;
    private Project? project;
    private Supervisor? supervisor;
    private Inquiry? saved;
    private string message = "";
    private List<string> partners = [];
    private int maxMembers = AppSettings.DefaultGroupSize;
    private IEnumerable<string> PartnerEmails => partners.Where(e => !string.IsNullOrWhiteSpace(e)).Select(e => e.Trim());
    private bool loaded;
    private bool busy;
    private bool uploading;
    private bool IsDirty => saved is null ? !string.IsNullOrWhiteSpace(message + string.Concat(partners)) : !IsUnchanged;
    private string StorageKey => $"inquiry-request:{User.Id}:{TargetProject}:{TargetSupervisor}";
    private (Guid User, Guid? Existing, Guid? Project, Guid? Supervisor)? identity;
    private CancellationTokenSource? pending;
    private bool disposed;
    private int version;
    private Guid? TargetProject => Existing?.ProjectId ?? ProjectId;
    private Guid? TargetSupervisor => TargetProject is null ? Existing?.SupervisorId : null;
    private string BackHref => TargetProject is { } id ? $"projects/{id}" : $"supervisors/{TargetSupervisor}";
    private bool IsUnchanged => saved is not null && message.Trim() == (saved.Message ?? "") &&
        PartnerEmails.Order(StringComparer.OrdinalIgnoreCase)
            .SequenceEqual((saved.Members ?? []).Where(m => m.StudentId != saved.StudentId).Select(m => m.Email ?? "").Order(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
    private bool CanConfirm => saved?.Status == InquiryStatus.Draft && IsUnchanged;
    private string ConfirmationId => $"send-confirmation-{saved?.Id}";
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (CanConfirm)
        {
            await JS.InvokeVoidAsync("requestOutlook.watchConfirmation", ConfirmationId);
        }
    }
    private bool Eligible => supervisor?.AcceptingInquiries == true && (project is null || project is { Status: ProjectStatus.Available, Taken: false });
    protected override async Task OnParametersSetAsync()
    {
        var next = (User.Id, Existing?.Id, ProjectId, TargetSupervisor);
        if (identity == next)
        {
            return;
        }

        identity = next;
        pending?.Cancel();
        pending?.Dispose();
        pending = new CancellationTokenSource();
        var token = pending.Token;
        var current = ++version;
        loaded = false;
        saved = null;
        project = null;
        supervisor = null;
        message = "";
        partners = [];
        if (TargetProject.HasValue == TargetSupervisor.HasValue) { loaded = true; return; }
        var targetProject = TargetProject;
        var targetSupervisor = TargetSupervisor;
        var existing = Existing;
        try
        {
            var settings = Settings.GetAsync(token);
            var foundProject = existing?.Project;
            if (foundProject is null && targetProject is { } id)
            {
                foundProject = await Projects.GetProjectAsync(id, token);
            }

            var foundSupervisor = existing?.Supervisor ?? foundProject?.Supervisor;
            if (foundSupervisor is null && (foundProject?.SupervisorId ?? targetSupervisor) is { } sid)
            {
                foundSupervisor = await Supervisors.GetAsync(sid, token);
            }

            var groupSize = (await settings)?.MaxGroupSize ?? maxMembers;
            if (disposed || current != version)
            {
                return;
            }

            project = foundProject;
            supervisor = foundSupervisor;
            maxMembers = groupSize;
            saved = existing;
            message = existing?.Message ?? "";
            SetPartners(existing);
            loaded = true;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    public void Dispose()
    {
        disposed = true;
        pending?.Cancel();
        pending?.Dispose();
    }
    private void SetPartners(Inquiry? inquiry)
    {
        partners = (inquiry?.Members ?? []).Where(m => m.StudentId != inquiry?.StudentId).Select(m => m.Email ?? "").ToList();
        while (partners.Count < maxMembers - 1)
        {
            partners.Add("");
        }
    }
    private async Task ContinueAsync()
    {
        if (disposed || !loaded || busy || uploading || !Eligible)
        {
            return;
        }

        busy = true;
        var current = version;
        var targetProject = TargetProject;
        var targetSupervisor = TargetSupervisor;
        var storageKey = StorageKey;
        var draft = saved;
        var unchanged = IsUnchanged;
        var text = message;
        var emails = PartnerEmails.ToList();
        string? handle = null;
        try
        {
            handle = await JS.InvokeAsync<string?>("requestOutlook.open", "outlook");
            var requestKey = draft is null ? await JS.InvokeAsync<string>("requestOutlook.requestKey", storageKey) : null;
            if (disposed || current != version) { await JS.InvokeVoidAsync("requestOutlook.close", handle); return; }
            var result = draft is null
                ? await Inquiries.CreateAsync(Guid.Parse(requestKey!), targetProject, targetSupervisor, text, emails)
                : unchanged ? draft : await Inquiries.UpdateDraftAsync(draft.Id, targetProject, targetSupervisor, text, emails);
            if (result is null) { await JS.InvokeVoidAsync("requestOutlook.close", handle); return; }
            if (disposed || current != version) { await JS.InvokeVoidAsync("requestOutlook.close", handle); return; }
            saved = result;
            message = result.Message ?? "";
            SetPartners(result);
            if (result.Status != InquiryStatus.Draft)
            {
                await JS.InvokeVoidAsync("requestOutlook.clearRequestKey", StorageKey);
                await JS.InvokeVoidAsync("requestOutlook.close", handle);
                Nav.NavigateTo($"student-home/requests/{saved.Id}", replace: true);
                return;
            }
            var opened = await JS.InvokeAsync<bool>("requestOutlook.navigate", handle, OutlookLink.Build(saved, User.Id, Nav.BaseUri), StorageKey);
            var path = $"student-home/requests/{saved.Id}";
            if (disposed || current != version) return;
            if (opened && await Inquiries.MarkSentAsync(result.Id) is { } sent)
            {
                if (disposed || current != version) return;
                saved = sent;
                await JS.InvokeVoidAsync("requestOutlook.clearRequestKey", storageKey);
                if (!disposed && current == version) Nav.NavigateTo(path, replace: true);
                return;
            }
            if (disposed || current != version) return;
            if (Nav.ToBaseRelativePath(Nav.Uri).Split('?')[0] != path)
            {
                Nav.NavigateTo(path, replace: true);
            }

            if (!opened)
            {
                Notifications.Error("Your browser blocked the Outlook tab. Use the email fields below.");
            }
        }
        catch (JSException)
        {
            Notifications.Error("Outlook could not be opened. Your saved request can be reopened from My requests.");
        }
        finally { busy = false; }
    }
    private async Task BeforeNavigationAsync(LocationChangingContext context)
    {
        if (uploading || (IsDirty && !busy && !await JS.InvokeAsync<bool>("confirm", "Leave this page and discard your unsaved request changes?")))
        {
            context.PreventNavigation();
        }
    }
    private async Task ConfirmAsync()
    {
        if (disposed || saved is null || busy || uploading)
        {
            return;
        }

        busy = true;
        try
        {
            var id = saved.Id;
            if (await Inquiries.MarkSentAsync(id) is not null && !disposed && saved?.Id == id)
            {
                await JS.InvokeVoidAsync("requestOutlook.clearConfirmation");
                Nav.NavigateTo("student-home");
            }
        }
        finally { busy = false; }
    }
    private async Task CopyAsync()
    {
        try { await JS.InvokeVoidAsync("requestOutlook.copy", OutlookLink.Body(saved!, Nav.BaseUri)); }
        catch (JSException) { Notifications.Error("Copy is unavailable. Select the message in the Body field to copy it."); }
    }
}
