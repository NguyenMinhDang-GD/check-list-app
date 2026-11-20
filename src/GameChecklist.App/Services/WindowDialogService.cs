using System.Windows;
using GameChecklist.App.Services;
using GameChecklist.App.Views.Dialogs;

namespace GameChecklist.App.Services;

public sealed class WindowDialogService : IDialogService
{
    private readonly Func<Window?> _ownerProvider;
    private readonly AppearanceManager _appearance;

    public WindowDialogService(Func<Window?> ownerProvider, AppearanceManager appearance)
    {
        _ownerProvider = ownerProvider;
        _appearance = appearance;
    }

    public string? PromptText(string title, string message, string initialValue = "")
    {
        var dialog = new InputPromptDialog(title, message, initialValue);
        AttachOwner(dialog);
        return dialog.ShowDialog() == true ? dialog.ResultText : null;
    }

    public bool Confirm(string title, string message)
    {
        var dialog = new ConfirmDialog(title, message, isInfoOnly: false);
        AttachOwner(dialog);
        return dialog.ShowDialog() == true;
    }

    public void ShowInfo(string title, string message)
    {
        var dialog = new ConfirmDialog(title, message, isInfoOnly: true);
        AttachOwner(dialog);
        dialog.ShowDialog();
    }

    public BulkPasteSubmission? ShowBulkPasteDialog(string currentCategoryName, int startNumber = 1)
    {
        var dialog = new BulkPasteDialog(_appearance, currentCategoryName, startNumber);
        AttachOwner(dialog);
        return dialog.ShowDialog() == true ? dialog.Submission : null;
    }

    private void AttachOwner(Window dialog)
    {
        var owner = _ownerProvider();
        if (owner is not null && owner.IsLoaded)
        {
            dialog.Owner = owner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
    }
}
