using MudBlazor;

namespace uoProjects.Admin;

internal static class BulkArchive
{
    public static async Task<bool> ConfirmAsync(IDialogService dialogs, bool archive)
    {
        var confirmed = await dialogs.ShowMessageBoxAsync(
            archive ? "Archive all projects?" : "Unarchive all projects?",
            archive ? "Every project that isn't archived will be archived and stop taking inquiries."
                : "Every archived project will become available again.",
            yesText: archive ? "Archive all" : "Unarchive all", cancelText: "Cancel");
        return confirmed == true;
    }
}
