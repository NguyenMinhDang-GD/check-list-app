using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using GameChecklist.App.Services;
using GameChecklist.Core.Models;
using GameChecklist.Core.Services;

namespace GameChecklist.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly PortableStorageService _storage;
    private readonly AppearanceManager _appearance;
    private readonly IDialogService _dialogs;
    private readonly ChecklistStore _store;
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _saveTimer;

    private GameViewModel? _selectedGame;
    private CategoryViewModel? _selectedCategory;
    private ChecklistItemViewModel? _selectedItem;
    private ICollectionView? _itemsView;

    private bool _isDetailPanelOpen;
    private string _searchQuery = string.Empty;
    private string _quickAddText = string.Empty;
    private string _saveStatusText = string.Empty;
    private string _noticeMessage = string.Empty;
    private bool _isDataDirty;
    private bool _isSettingsDirty;
    private bool _suppressSaves;

    public ObservableCollection<GameViewModel> Games { get; } = [];

    public ICommand AddGameCommand { get; }
    public ICommand LoadSampleCommand { get; }
    public ICommand RenameGameCommand { get; }
    public ICommand DeleteGameCommand { get; }

    public ICommand SelectGameCommand { get; }
    public ICommand SelectCategoryCommand { get; }
    public ICommand AddCategoryCommand { get; }
    public ICommand RenameCategoryCommand { get; }
    public ICommand DeleteCategoryCommand { get; }

    public ICommand QuickAddItemCommand { get; }
    public ICommand OpenBulkPasteCommand { get; }
    public ICommand OpenItemDetailsCommand { get; }
    public ICommand CloseDetailPanelCommand { get; }
    public ICommand DeleteItemCommand { get; }
    public ICommand OpenWikiUrlCommand { get; }
    public ICommand DismissNoticeCommand { get; }

    public ICommand ToggleThemeCommand { get; }
    public ICommand ToggleLanguageCommand { get; }
    public ICommand ToggleMiniModeCommand { get; }
    public ICommand ToggleAlwaysOnTopCommand { get; }

    public MainViewModel(
        PortableStorageService storage,
        AppearanceManager appearance,
        IDialogService dialogs,
        ChecklistStore store,
        AppSettings settings,
        bool recoveredBackup)
    {
        _storage = storage;
        _appearance = appearance;
        _dialogs = dialogs;
        _store = store;
        _settings = settings;

        _saveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(400)
        };
        _saveTimer.Tick += OnSaveTimerTick;

        AddGameCommand = new RelayCommand(AddGame);
        LoadSampleCommand = new RelayCommand(LoadSampleGame);
        RenameGameCommand = new RelayCommand<GameViewModel>(RenameGame);
        DeleteGameCommand = new RelayCommand<GameViewModel>(DeleteGame);

        SelectGameCommand = new RelayCommand<GameViewModel>(SelectGame);
        SelectCategoryCommand = new RelayCommand<CategoryViewModel>(SelectCategory);
        AddCategoryCommand = new RelayCommand<GameViewModel>(AddCategory);
        RenameCategoryCommand = new RelayCommand<CategoryViewModel>(RenameCategory);
        DeleteCategoryCommand = new RelayCommand<CategoryViewModel>(DeleteCategory);

        QuickAddItemCommand = new RelayCommand(QuickAddItem);
        OpenBulkPasteCommand = new RelayCommand(OpenBulkPaste, () => SelectedGame is not null);
        OpenItemDetailsCommand = new RelayCommand<ChecklistItemViewModel>(OpenItemDetails);
        CloseDetailPanelCommand = new RelayCommand(() => IsDetailPanelOpen = false);
        DeleteItemCommand = new RelayCommand<ChecklistItemViewModel>(DeleteItem);
        OpenWikiUrlCommand = new RelayCommand<string>(OpenWikiUrl);
        DismissNoticeCommand = new RelayCommand(() => NoticeMessage = string.Empty);

        ToggleThemeCommand = new RelayCommand(ToggleTheme);
        ToggleLanguageCommand = new RelayCommand(ToggleLanguage);
        ToggleMiniModeCommand = new RelayCommand(() => IsMiniMode = !IsMiniMode);
        ToggleAlwaysOnTopCommand = new RelayCommand(() => IsAlwaysOnTop = !IsAlwaysOnTop);

        _appearance.LanguageChanged += OnLanguageChanged;

        _suppressSaves = true;
        foreach (var gameModel in _store.Games)
        {
            Games.Add(new GameViewModel(gameModel, _appearance, OnChecklistMutated));
        }

        RestoreLastSelection();
        _suppressSaves = false;

        SaveStatusText = _appearance.GetString("Str_Saved", "Saved");
        BuildStartupNotice(recoveredBackup);
    }

    public AppSettings Settings => _settings;

    public bool HasGames => Games.Count > 0;

    public GameViewModel? SelectedGame
    {
        get => _selectedGame;
        set
        {
            if (ReferenceEquals(_selectedGame, value))
            {
                return;
            }

            if (_selectedGame is not null)
            {
                _selectedGame.IsSelected = false;
            }

            _selectedGame = value;
            if (_selectedGame is not null)
            {
                _selectedGame.IsSelected = true;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelectedGame));
            ((RelayCommand)OpenBulkPasteCommand).RaiseCanExecuteChanged();

            if (!_suppressSaves)
            {
                _settings.LastGameId = value?.Id;
                MarkSettingsDirty();
            }

            if (value is null)
            {
                SelectedCategory = null;
            }
            else if (SelectedCategory is null || !value.Categories.Contains(SelectedCategory))
            {
                SelectedCategory = value.Categories.FirstOrDefault();
            }
        }
    }

    public bool HasSelectedGame => SelectedGame is not null;

    public CategoryViewModel? SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (ReferenceEquals(_selectedCategory, value))
            {
                return;
            }

            if (_selectedCategory is not null)
            {
                _selectedCategory.IsSelected = false;
            }

            _selectedCategory = value;
            if (_selectedCategory is not null)
            {
                _selectedCategory.IsSelected = true;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelectedCategory));

            if (!_suppressSaves)
            {
                _settings.LastCategoryId = value?.Id;
                MarkSettingsDirty();
            }

            if (SelectedItem is not null && (value is null || !value.Items.Contains(SelectedItem)))
            {
                SelectedItem = null;
                IsDetailPanelOpen = false;
            }

            BindItemsView();
        }
    }

    public bool HasSelectedCategory => SelectedCategory is not null;

    public ChecklistItemViewModel? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (SetProperty(ref _selectedItem, value) && value is null)
            {
                IsDetailPanelOpen = false;
            }
        }
    }

    public ICollectionView? ItemsView
    {
        get => _itemsView;
        private set => SetProperty(ref _itemsView, value);
    }

    public bool IsDetailPanelOpen
    {
        get => _isDetailPanelOpen;
        set => SetProperty(ref _isDetailPanelOpen, value);
    }

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (SetProperty(ref _searchQuery, value))
            {
                RefreshFilter();
            }
        }
    }

    public bool HideCompleted
    {
        get => _settings.HideCompleted;
        set
        {
            if (_settings.HideCompleted == value)
            {
                return;
            }
            _settings.HideCompleted = value;
            OnPropertyChanged();
            RefreshFilter();
            MarkSettingsDirty();
        }
    }

    public bool OnlyMissable
    {
        get => _settings.OnlyMissable;
        set
        {
            if (_settings.OnlyMissable == value)
            {
                return;
            }
            _settings.OnlyMissable = value;
            OnPropertyChanged();
            RefreshFilter();
            MarkSettingsDirty();
        }
    }

    public string QuickAddText
    {
        get => _quickAddText;
        set => SetProperty(ref _quickAddText, value);
    }

    public bool IsAlwaysOnTop
    {
        get => _settings.IsAlwaysOnTop;
        set
        {
            if (_settings.IsAlwaysOnTop == value)
            {
                return;
            }
            _settings.IsAlwaysOnTop = value;
            OnPropertyChanged();
            MarkSettingsDirty();
        }
    }

    public bool IsMiniMode
    {
        get => _settings.IsMiniMode;
        set
        {
            if (_settings.IsMiniMode == value)
            {
                return;
            }
            _settings.IsMiniMode = value;
            if (value)
            {
                IsDetailPanelOpen = false;
            }
            OnPropertyChanged();
            MarkSettingsDirty();
        }
    }

    public double WindowOpacity
    {
        get => _settings.Opacity;
        set
        {
            var clamped = Math.Clamp(value, 0.4, 1.0);
            if (Math.Abs(_settings.Opacity - clamped) < 0.005)
            {
                return;
            }
            _settings.Opacity = clamped;
            OnPropertyChanged();
            MarkSettingsDirty();
        }
    }

    public bool IsLightTheme => _appearance.CurrentTheme == "light";

    public string ThemeToggleText => IsLightTheme
        ? _appearance.GetString("Str_ThemeLightLabel", "Light")
        : _appearance.GetString("Str_ThemeDarkLabel", "Dark");

    public string LanguageToggleText => _appearance.GetString(
        "Str_LanguageLabel",
        _appearance.CurrentLanguage.ToUpperInvariant());

    public string SaveStatusText
    {
        get => _saveStatusText;
        private set => SetProperty(ref _saveStatusText, value);
    }

    public string NoticeMessage
    {
        get => _noticeMessage;
        private set
        {
            if (SetProperty(ref _noticeMessage, value))
            {
                OnPropertyChanged(nameof(HasNotice));
            }
        }
    }

    public bool HasNotice => !string.IsNullOrWhiteSpace(_noticeMessage);

    public bool ShowEmptyCategoryHint =>
        HasSelectedCategory && (_itemsView is null || _itemsView.IsEmpty);

    public void UpdateWindowBounds(bool isMiniMode, double left, double top, double width, double height)
    {
        if (double.IsNaN(left) || double.IsNaN(top) || width <= 0 || height <= 0)
        {
            return;
        }

        if (isMiniMode)
        {
            _settings.MiniLeft = left;
            _settings.MiniTop = top;
            _settings.MiniWidth = width;
            _settings.MiniHeight = height;
        }
        else
        {
            _settings.NormalLeft = left;
            _settings.NormalTop = top;
            _settings.NormalWidth = width;
            _settings.NormalHeight = height;
        }

        MarkSettingsDirty();
    }

    public void FlushSaveNow()
    {
        _saveTimer.Stop();
        PersistPendingChanges();
    }

    private void RestoreLastSelection()
    {
        var lastGame = !string.IsNullOrEmpty(_settings.LastGameId)
            ? Games.FirstOrDefault(g => g.Id == _settings.LastGameId)
            : null;
        SelectedGame = lastGame ?? Games.FirstOrDefault();

        if (SelectedGame is not null && !string.IsNullOrEmpty(_settings.LastCategoryId))
        {
            var lastCat = SelectedGame.Categories.FirstOrDefault(c => c.Id == _settings.LastCategoryId);
            if (lastCat is not null)
            {
                SelectedCategory = lastCat;
            }
        }
    }

    private void BindItemsView()
    {
        if (SelectedCategory is null)
        {
            ItemsView = null;
        }
        else
        {
            var view = CollectionViewSource.GetDefaultView(SelectedCategory.Items);
            view.Filter = FilterChecklistItem;
            ItemsView = view;
        }

        OnPropertyChanged(nameof(ShowEmptyCategoryHint));
    }

    private void RefreshFilter()
    {
        ItemsView?.Refresh();
        OnPropertyChanged(nameof(ShowEmptyCategoryHint));
    }

    private bool FilterChecklistItem(object obj)
    {
        if (obj is not ChecklistItemViewModel item)
        {
            return false;
        }

        if (HideCompleted && item.IsCompleted)
        {
            return false;
        }

        if (OnlyMissable && !item.IsMissable)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(SearchQuery))
        {
            var q = SearchQuery.Trim();
            var matchTitle = item.Title.Contains(q, StringComparison.OrdinalIgnoreCase);
            var matchNote = item.Note.Contains(q, StringComparison.OrdinalIgnoreCase);
            var matchTag = item.Tags.Any(t => t.Contains(q, StringComparison.OrdinalIgnoreCase));
            var matchSub = item.SubTasks.Any(st => st.Title.Contains(q, StringComparison.OrdinalIgnoreCase));
            if (!matchTitle && !matchNote && !matchTag && !matchSub)
            {
                return false;
            }
        }

        return true;
    }

    private void AddGame()
    {
        var name = _dialogs.PromptText(
            _appearance.GetString("Str_NewGameTitle"),
            _appearance.GetString("Str_NewGamePrompt"));

        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        var defaultCategory = new CategoryModel
        {
            Name = _appearance.GetString("Str_DefaultCategoryName", "General")
        };

        var gameModel = new GameChecklistModel
        {
            Name = name.Trim(),
            Categories = [defaultCategory]
        };

        _store.Games.Add(gameModel);
        var gameVm = new GameViewModel(gameModel, _appearance, OnChecklistMutated);
        Games.Add(gameVm);
        OnPropertyChanged(nameof(HasGames));

        SelectedGame = gameVm;
        SelectedCategory = gameVm.Categories.FirstOrDefault();
        MarkDataDirty();
    }

    private void LoadSampleGame()
    {
        var sampleModel = SampleDataFactory.CreateSampleGame(_appearance.CurrentLanguage);
        _store.Games.Add(sampleModel);
        var gameVm = new GameViewModel(sampleModel, _appearance, OnChecklistMutated);
        Games.Add(gameVm);
        OnPropertyChanged(nameof(HasGames));

        SelectedGame = gameVm;
        SelectedCategory = gameVm.Categories.FirstOrDefault();
        MarkDataDirty();
    }

    private void RenameGame(GameViewModel? game)
    {
        if (game is null)
        {
            return;
        }

        var nextName = _dialogs.PromptText(
            _appearance.GetString("Str_RenameGameTitle"),
            _appearance.GetString("Str_RenameGamePrompt"),
            game.Name);

        if (!string.IsNullOrWhiteSpace(nextName))
        {
            game.Name = nextName.Trim();
        }
    }

    private void DeleteGame(GameViewModel? game)
    {
        if (game is null)
        {
            return;
        }

        var confirmed = _dialogs.Confirm(
            _appearance.GetString("Str_ConfirmDeleteTitle"),
            _appearance.Format("Str_ConfirmDeleteGameFmt", game.Name));

        if (!confirmed)
        {
            return;
        }

        var wasSelected = ReferenceEquals(SelectedGame, game);
        _store.Games.Remove(game.Model);
        Games.Remove(game);
        OnPropertyChanged(nameof(HasGames));

        if (wasSelected)
        {
            SelectedGame = Games.FirstOrDefault();
        }

        MarkDataDirty();
    }

    private void SelectGame(GameViewModel? game)
    {
        if (game is not null)
        {
            SelectedGame = game;
        }
    }

    private void SelectCategory(CategoryViewModel? category)
    {
        if (category is null)
        {
            return;
        }

        var owner = Games.FirstOrDefault(g => g.Categories.Contains(category));
        if (owner is not null && !ReferenceEquals(SelectedGame, owner))
        {
            _suppressSaves = true;
            SelectedGame = owner;
            _suppressSaves = false;
            _settings.LastGameId = owner.Id;
        }

        SelectedCategory = category;
    }

    private void AddCategory(GameViewModel? targetGame)
    {
        var game = targetGame ?? SelectedGame;
        if (game is null)
        {
            return;
        }

        var name = _dialogs.PromptText(
            _appearance.GetString("Str_NewCategoryTitle"),
            _appearance.GetString("Str_NewCategoryPrompt"));

        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        var catVm = game.AddCategory(name.Trim());
        game.IsExpanded = true;
        SelectedGame = game;
        SelectedCategory = catVm;
    }

    private void RenameCategory(CategoryViewModel? category)
    {
        if (category is null)
        {
            return;
        }

        var nextName = _dialogs.PromptText(
            _appearance.GetString("Str_RenameCategoryTitle"),
            _appearance.GetString("Str_RenameCategoryPrompt"),
            category.Name);

        if (!string.IsNullOrWhiteSpace(nextName))
        {
            category.Name = nextName.Trim();
        }
    }

    private void DeleteCategory(CategoryViewModel? category)
    {
        if (category is null)
        {
            return;
        }

        var owner = Games.FirstOrDefault(g => g.Categories.Contains(category));
        if (owner is null)
        {
            return;
        }

        var confirmed = _dialogs.Confirm(
            _appearance.GetString("Str_ConfirmDeleteTitle"),
            _appearance.Format("Str_ConfirmDeleteCategoryFmt", category.Name, category.TotalCount));

        if (!confirmed)
        {
            return;
        }

        var wasSelected = ReferenceEquals(SelectedCategory, category);
        owner.RemoveCategory(category);

        if (wasSelected)
        {
            SelectedCategory = owner.Categories.FirstOrDefault();
        }
    }

    private void QuickAddItem()
    {
        if (SelectedGame is null || string.IsNullOrWhiteSpace(QuickAddText))
        {
            return;
        }

        var targetCategory = SelectedCategory;
        if (targetCategory is null)
        {
            targetCategory = SelectedGame.AddCategory(_appearance.GetString("Str_DefaultCategoryName", "General"));
            SelectedCategory = targetCategory;
        }

        var parsed = BulkInputParser.ParseSingleLine(QuickAddText);
        if (parsed is null)
        {
            return;
        }

        targetCategory.AddItem(parsed);
        QuickAddText = string.Empty;
        OnPropertyChanged(nameof(ShowEmptyCategoryHint));
    }

    private void OpenBulkPaste()
    {
        if (SelectedGame is null)
        {
            return;
        }

        var fallbackCategoryName = SelectedCategory?.Name
            ?? _appearance.GetString("Str_DefaultCategoryName", "General");

        var submission = _dialogs.ShowBulkPasteDialog(fallbackCategoryName);
        if (submission is null || submission.ParseResult.ItemCount == 0)
        {
            return;
        }

        var result = submission.ParseResult;
        CategoryViewModel? lastTouchedCategory = SelectedCategory;

        if (submission.AutoCreateCategories && result.HasExplicitHeaders)
        {
            foreach (var group in result.Groups)
            {
                if (group.Items.Count == 0)
                {
                    continue;
                }

                CategoryViewModel destination;
                if (!string.IsNullOrWhiteSpace(group.CategoryName))
                {
                    destination = SelectedGame.Categories.FirstOrDefault(c =>
                        c.Name.Equals(group.CategoryName, StringComparison.OrdinalIgnoreCase))
                        ?? SelectedGame.AddCategory(group.CategoryName);
                }
                else
                {
                    destination = SelectedCategory
                        ?? SelectedGame.Categories.FirstOrDefault()
                        ?? SelectedGame.AddCategory(_appearance.GetString("Str_DefaultCategoryName", "General"));
                }

                foreach (var itemModel in group.Items)
                {
                    destination.AddItem(itemModel);
                }
                lastTouchedCategory = destination;
            }
        }
        else
        {
            var destination = SelectedCategory
                ?? SelectedGame.Categories.FirstOrDefault()
                ?? SelectedGame.AddCategory(_appearance.GetString("Str_DefaultCategoryName", "General"));

            foreach (var group in result.Groups)
            {
                foreach (var itemModel in group.Items)
                {
                    destination.AddItem(itemModel);
                }
            }
            lastTouchedCategory = destination;
        }

        if (lastTouchedCategory is not null)
        {
            SelectedGame.IsExpanded = true;
            SelectedCategory = lastTouchedCategory;
        }

        OnPropertyChanged(nameof(ShowEmptyCategoryHint));
    }

    private void OpenItemDetails(ChecklistItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedItem = item;
        if (!IsMiniMode)
        {
            IsDetailPanelOpen = true;
        }
    }

    private void DeleteItem(ChecklistItemViewModel? item)
    {
        if (item is null || SelectedCategory is null)
        {
            return;
        }

        var confirmed = _dialogs.Confirm(
            _appearance.GetString("Str_ConfirmDeleteTitle"),
            _appearance.Format("Str_ConfirmDeleteItemFmt", item.Title));

        if (!confirmed)
        {
            return;
        }

        if (ReferenceEquals(SelectedItem, item))
        {
            SelectedItem = null;
            IsDetailPanelOpen = false;
        }

        SelectedCategory.RemoveItem(item);
        OnPropertyChanged(nameof(ShowEmptyCategoryHint));
    }

    private void OpenWikiUrl(string? url)
    {
        if (!UrlValidator.IsSafeHttpUrl(url))
        {
            _dialogs.ShowInfo(
                _appearance.GetString("Str_InvalidUrlTitle"),
                _appearance.GetString("Str_InvalidUrlMessage"));
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(url!.Trim())
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _dialogs.ShowInfo(_appearance.GetString("Str_InvalidUrlTitle"), ex.Message);
        }
    }

    private void ToggleTheme()
    {
        var next = _appearance.CurrentTheme == "dark" ? "light" : "dark";
        _appearance.ApplyTheme(next);
        _settings.Theme = next;
        OnPropertyChanged(nameof(IsLightTheme));
        OnPropertyChanged(nameof(ThemeToggleText));
        MarkSettingsDirty();
    }

    private void ToggleLanguage()
    {
        var next = _appearance.CurrentLanguage == "vi" ? "en" : "vi";
        _appearance.ApplyLanguage(next);
        _settings.Language = next;
        MarkSettingsDirty();
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(ThemeToggleText));
        OnPropertyChanged(nameof(LanguageToggleText));
        SaveStatusText = _isDataDirty || _isSettingsDirty
            ? _appearance.GetString("Str_Saving", "Saving...")
            : _appearance.GetString("Str_Saved", "Saved");

        foreach (var game in Games)
        {
            game.RefreshLocalizedText();
        }
    }

    private void OnChecklistMutated()
    {
        if (SelectedGame is not null)
        {
            SelectedGame.Model.UpdatedAt = DateTimeOffset.UtcNow;
        }

        if (HideCompleted || OnlyMissable || !string.IsNullOrWhiteSpace(SearchQuery))
        {
            RefreshFilter();
        }

        MarkDataDirty();
    }

    private void MarkDataDirty()
    {
        if (_suppressSaves)
        {
            return;
        }

        _isDataDirty = true;
        SaveStatusText = _appearance.GetString("Str_Saving", "Saving...");
        RestartSaveTimer();
    }

    private void MarkSettingsDirty()
    {
        if (_suppressSaves)
        {
            return;
        }

        _isSettingsDirty = true;
        RestartSaveTimer();
    }

    private void RestartSaveTimer()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void OnSaveTimerTick(object? sender, EventArgs e)
    {
        _saveTimer.Stop();
        PersistPendingChanges();
    }

    private void PersistPendingChanges()
    {
        try
        {
            if (_isDataDirty)
            {
                _storage.SaveChecklists(_store);
                _isDataDirty = false;
            }

            if (_isSettingsDirty)
            {
                _storage.SaveSettings(_settings);
                _isSettingsDirty = false;
            }

            SaveStatusText = _appearance.GetString("Str_Saved", "Saved");
        }
        catch
        {
            SaveStatusText = _appearance.GetString("Str_SaveFailed", "Save error");
        }
    }

    private void BuildStartupNotice(bool recoveredBackup)
    {
        var parts = new List<string>();
        if (recoveredBackup)
        {
            parts.Add(_appearance.GetString("Str_BackupRecoveredNotice"));
        }
        if (_storage.IsUsingFallbackLocation)
        {
            parts.Add(_appearance.GetString("Str_FallbackStorageNotice"));
        }
        NoticeMessage = string.Join(" ", parts);
    }
}
