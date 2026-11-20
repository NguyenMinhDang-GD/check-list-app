using GameChecklist.Core.Services;

namespace GameChecklist.App.Services;

public sealed record BulkPasteSubmission(BulkParseResult ParseResult, bool AutoCreateCategories);

public interface IDialogService
{
    string? PromptText(string title, string message, string initialValue = "");
    bool Confirm(string title, string message);
    void ShowInfo(string title, string message);
    BulkPasteSubmission? ShowBulkPasteDialog(string currentCategoryName);
}
