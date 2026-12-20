using MudBlazor;

namespace uoProjects.Components.Shared;

public static class DialogExtensions
{
    public static async Task<bool> ConfirmAsync(this IDialogService dialogs, string title, string message, string confirmText)
    {
        var parameters = new DialogParameters<ConfirmationDialog>
        {
            { d => d.Message, message },
            { d => d.ConfirmText, confirmText }
        };
        var dialog = await dialogs.ShowAsync<ConfirmationDialog>(title, parameters);
        return (await dialog.Result)?.Canceled == false;
    }
}
