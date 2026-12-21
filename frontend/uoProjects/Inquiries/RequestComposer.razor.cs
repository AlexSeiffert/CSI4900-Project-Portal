using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using uoProjects.Auth;
using uoProjects.Models;
using uoProjects.Services;

namespace uoProjects.Inquiries;

public partial class RequestComposer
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
    private bool initialized;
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
        if (CanConfirm) await JS.InvokeVoidAsync("requestOutlook.watchConfirmation", ConfirmationId);
    }
    private bool Eligible => supervisor?.AcceptingInquiries == true && (project is null || project is { Status: ProjectStatus.Available, Taken: false });
    protected override async Task OnParametersSetAsync()
    {
        if (initialized) return;
        initialized = true;
        if (TargetProject.HasValue == TargetSupervisor.HasValue) { loaded = true; return; }
        var settings = Settings.GetAsync();
        project = Existing?.Project;
        if (project is null && TargetProject is { } id) project = await Projects.GetProjectAsync(id);
        supervisor = Existing?.Supervisor ?? project?.Supervisor;
        if (supervisor is null)
        {
            var supervisorId = project?.SupervisorId ?? TargetSupervisor;
            if (supervisorId is { } sid) supervisor = await Supervisors.GetAsync(sid);
        }
        maxMembers = (await settings)?.MaxGroupSize ?? maxMembers;
        if (Existing is { } existing)
        {
            saved = existing;
            message = existing.Message ?? "";
            SetPartners(existing);
        }
        else SetPartners(null);
        loaded = true;
    }
    private void SetPartners(Inquiry? inquiry)
    {
        partners = (inquiry?.Members ?? []).Where(m => m.StudentId != inquiry?.StudentId).Select(m => m.Email ?? "").ToList();
        while (partners.Count < maxMembers - 1) partners.Add("");
    }
    private async Task ContinueAsync()
    {
        if (busy || uploading || !Eligible) return;
        busy = true;
        string? handle = null;
        try
        {
            handle = await JS.InvokeAsync<string?>("requestOutlook.open", "outlook");
            var emails = PartnerEmails.ToList();
            var requestKey = saved is null ? await JS.InvokeAsync<string>("requestOutlook.requestKey", StorageKey) : null;
            var result = saved is null
                ? await Inquiries.CreateAsync(Guid.Parse(requestKey!), TargetProject, TargetSupervisor, message, emails)
                : IsUnchanged ? saved : await Inquiries.UpdateDraftAsync(saved.Id, TargetProject, TargetSupervisor, message, emails);
            if (result is null) { await JS.InvokeVoidAsync("requestOutlook.close", handle); return; }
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
            if (opened && await Inquiries.MarkSentAsync(saved.Id) is { } sent)
            {
                saved = sent;
                await JS.InvokeVoidAsync("requestOutlook.clearRequestKey", StorageKey);
                Nav.NavigateTo(path, replace: true);
                return;
            }
            if (Nav.ToBaseRelativePath(Nav.Uri).Split('?')[0] != path) Nav.NavigateTo(path, replace: true);
            if (!opened) Notifications.Error("Your browser blocked the Outlook tab. Use the email fields below.");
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
            context.PreventNavigation();
    }
    private async Task ConfirmAsync()
    {
        if (saved is null || busy || uploading) return;
        busy = true;
        try
        {
            if (await Inquiries.MarkSentAsync(saved.Id) is not null)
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
