using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using uoProjects.Components.Shared;
using uoProjects.Models;
using uoProjects.Services;

namespace uoProjects.Inquiries;

public partial class ProfileFiles : IDisposable
{
    [Inject] private StudentFilesService Files { get; set; } = default!;
    [Inject] private ExternalLinksService Links { get; set; } = default!;
    [Inject] private IDialogService Dialogs { get; set; } = default!;

    [Parameter] public InquiryStatus? Status { get; set; }
    [Parameter] public IReadOnlyList<InquiryAttachment> Attachments { get; set; } = [];
    private Guid? loadedInquiryId;
    private InquiryStatus? loadedStatus;
    [Parameter] public Guid? InquiryId { get; set; }
    [Parameter] public EventCallback<bool> BusyChanged { get; set; }
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public bool Editable { get; set; }
    [Parameter] public IReadOnlyList<InquiryMember> Members { get; set; } = [];
    private List<StudentFile>? files;
    private bool loaded;
    private bool initialized;
    private int loadVersion;
    private CancellationTokenSource? loadCancellation;
    private bool busy;
    private AttachmentKind? activeKind;
    private string? actionMessage;
    private readonly Dictionary<AttachmentKind, MudFileUpload<IBrowserFile>> uploaders = [];
    private static string Size(StudentFile file) => $"{Math.Max(1, (int)Math.Ceiling(file.SizeBytes / 1024d))} KB";
    private static string Label(AttachmentKind kind) => kind == AttachmentKind.Resume ? "Résumé" : "Transcript";
    private string NameOf(Guid id) => Members.FirstOrDefault(m => m.StudentId == id)?.DisplayName ?? "Student";
    protected override Task OnParametersSetAsync() => !initialized || loadedInquiryId != InquiryId || loadedStatus != Status
        ? LoadAsync() : Task.CompletedTask;
    private Task LoadAsync() => LoadAsync(showLoading: true);
    private async Task LoadAsync(bool showLoading)
    {
        loadCancellation?.Cancel();
        loadCancellation?.Dispose();
        loadCancellation = new CancellationTokenSource();
        var token = loadCancellation.Token;
        var version = ++loadVersion;
        initialized = true;
        if (showLoading)
        {
            loaded = false;
        }

        loadedInquiryId = InquiryId;
        loadedStatus = Status;
        try
        {
            var result = await Files.ListAsync(InquiryId, token);
            if (version != loadVersion)
            {
                return;
            }

            files = result;
            loaded = true;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }
    private Task ViewAsync(StudentFile file) => Links.OpenPdfAsync(InquiryId is { } id
        ? $"api/v1/inquiries/{id}/files/{file.Id}/url" : $"api/v1/students/me/files/{file.Id}/url");

    private async Task RemoveAsync(AttachmentKind kind)
    {
        if (busy || Disabled || !await Dialogs.ConfirmAsync($"Remove {Label(kind).ToLowerInvariant()}?",
            "Remove this document from your profile and existing requests? You can upload it again at any time.", "Remove"))
        {
            return;
        }

        busy = true;
        activeKind = kind;
        actionMessage = $"Removing {Label(kind).ToLowerInvariant()}…";
        await BusyChanged.InvokeAsync(true);
        try
        {
            if (await Files.RemoveAsync(kind))
            {
                await LoadAsync(showLoading: false);
                actionMessage = $"{Label(kind)} removed.";
            }
            else
            {
                actionMessage = null;
            }
        }
        finally { busy = false; await BusyChanged.InvokeAsync(false); }
    }

    private async Task UploadAsync(AttachmentKind kind, IBrowserFile? file)
    {
        if (file is null || busy || Disabled)
        {
            return;
        }

        var replacing = files?.Any(f => f.Kind == kind) == true;
        busy = true;
        activeKind = kind;
        actionMessage = $"Uploading {Label(kind).ToLowerInvariant()}…";
        await BusyChanged.InvokeAsync(true);
        try
        {
            if (await Files.UploadAsync(kind, file) is not null)
            {
                await LoadAsync(showLoading: false);
                actionMessage = $"{Label(kind)} {(replacing ? "replaced" : "uploaded")}. Your requests use this version.";
            }
            else
            {
                actionMessage = null;
            }
        }
        finally
        {
            busy = false;
            if (uploaders.TryGetValue(kind, out var picker))
            {
                await picker.ClearAsync();
            }

            await BusyChanged.InvokeAsync(false);
        }
    }
    public void Dispose()
    {
        loadVersion++;
        loadCancellation?.Cancel();
        loadCancellation?.Dispose();
    }

}
