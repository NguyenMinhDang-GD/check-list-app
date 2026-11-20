using GameChecklist.App.Services;
using GameChecklist.Core.Services;

namespace GameChecklist.App.ViewModels;

public sealed class BulkPasteViewModel : ObservableObject
{
    private readonly AppearanceManager _appearance;
    private string _rawText = string.Empty;
    private bool _autoCreateCategories = true;
    private BulkParseResult _parseResult = new([], 0, 0, 0, false);

    public string CurrentCategoryName { get; }
    public string CurrentCategoryModeLabel { get; }

    public BulkPasteViewModel(AppearanceManager appearance, string currentCategoryName)
    {
        _appearance = appearance;
        CurrentCategoryName = currentCategoryName;
        CurrentCategoryModeLabel = _appearance.Format("Str_BulkModeCurrentFmt", currentCategoryName);
    }

    public string RawText
    {
        get => _rawText;
        set
        {
            if (SetProperty(ref _rawText, value))
            {
                Reparse();
            }
        }
    }

    public bool AutoCreateCategories
    {
        get => _autoCreateCategories;
        set
        {
            if (SetProperty(ref _autoCreateCategories, value))
            {
                OnPropertyChanged(nameof(PreviewText));
            }
        }
    }

    public BulkParseResult ParseResult => _parseResult;

    public bool CanImport => _parseResult.ItemCount > 0;

    public string PreviewText
    {
        get
        {
            if (_parseResult.ItemCount == 0)
            {
                return _appearance.GetString("Str_BulkPreviewEmpty");
            }

            var targetGroups = AutoCreateCategories && _parseResult.HasExplicitHeaders
                ? _parseResult.CategoryCount
                : 1;

            return _appearance.Format(
                "Str_BulkPreviewFmt",
                targetGroups,
                _parseResult.ItemCount,
                _parseResult.SubTaskCount);
        }
    }

    private void Reparse()
    {
        _parseResult = BulkInputParser.ParseBulk(_rawText);
        OnPropertyChanged(nameof(CanImport));
        OnPropertyChanged(nameof(PreviewText));
    }
}
