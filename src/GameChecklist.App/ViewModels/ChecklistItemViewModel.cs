using System.Collections.ObjectModel;
using System.Windows.Input;
using GameChecklist.App.Services;
using GameChecklist.Core.Models;
using GameChecklist.Core.Services;

namespace GameChecklist.App.ViewModels;

public sealed class ChecklistItemViewModel : ObservableObject
{
    private readonly CategoryViewModel _parentCategory;
    private readonly AppearanceManager _appearance;
    private readonly Action _onMutated;
    private bool _isSubTasksExpanded;
    private string _newSubTaskText = string.Empty;

    public ChecklistItemModel Model { get; }
    public ObservableCollection<SubTaskViewModel> SubTasks { get; } = [];
    public ObservableCollection<string> Tags { get; } = [];

    public ICommand IncrementCounterCommand { get; }
    public ICommand DecrementCounterCommand { get; }
    public ICommand ToggleSubTasksExpandedCommand { get; }
    public ICommand AddSubTaskCommand { get; }
    public ICommand DeleteSubTaskCommand { get; }

    public ChecklistItemViewModel(
        ChecklistItemModel model,
        CategoryViewModel parentCategory,
        AppearanceManager appearance,
        Action onMutated)
    {
        Model = model;
        _parentCategory = parentCategory;
        _appearance = appearance;
        _onMutated = onMutated;

        foreach (var tag in model.Tags)
        {
            Tags.Add(tag);
        }

        foreach (var subTask in model.SubTasks)
        {
            SubTasks.Add(new SubTaskViewModel(subTask, OnChildSubTaskChanged));
        }

        IncrementCounterCommand = new RelayCommand(() => SetCounter(Model.CurrentCount + 1));
        DecrementCounterCommand = new RelayCommand(() => SetCounter(Model.CurrentCount - 1));
        ToggleSubTasksExpandedCommand = new RelayCommand(() => IsSubTasksExpanded = !IsSubTasksExpanded);
        AddSubTaskCommand = new RelayCommand(AddSubTask);
        DeleteSubTaskCommand = new RelayCommand<SubTaskViewModel>(DeleteSubTask);
    }

    public string Title
    {
        get => Model.Title;
        set
        {
            var next = value?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(next) || Model.Title == next)
            {
                return;
            }
            Model.Title = next;
            OnPropertyChanged();
            _onMutated();
        }
    }

    public bool IsCompleted
    {
        get => Model.IsCompleted;
        set
        {
            if (Model.IsCompleted == value)
            {
                return;
            }

            ProgressCalculator.ApplyItemCompletionToggle(Model, value);
            OnPropertyChanged();

            if (Model.TargetCount > 0)
            {
                OnPropertyChanged(nameof(CurrentCount));
                OnPropertyChanged(nameof(CurrentCountText));
                OnPropertyChanged(nameof(CounterText));
            }

            foreach (var subTask in SubTasks)
            {
                subTask.SyncCompletionFromParent(value);
            }
            OnPropertyChanged(nameof(SubTaskSummaryText));

            _parentCategory.RefreshProgress();
            _onMutated();
        }
    }

    public int CurrentCount => Model.CurrentCount;

    public int TargetCount => Model.TargetCount;

    public bool HasCounter => Model.TargetCount > 0;

    public string CounterText => HasCounter ? $"{Model.CurrentCount}/{Model.TargetCount}" : string.Empty;

    public string TargetCountText
    {
        get => Model.TargetCount.ToString();
        set
        {
            var parsed = int.TryParse(value?.Trim(), out var n) ? Math.Clamp(n, 0, 9999) : 0;
            if (Model.TargetCount == parsed)
            {
                return;
            }

            ProgressCalculator.ApplyTargetCountChange(Model, parsed);
            NotifyCounterAndCompletionChanged();
            _parentCategory.RefreshProgress();
            _onMutated();
        }
    }

    public string CurrentCountText
    {
        get => Model.CurrentCount.ToString();
        set
        {
            if (Model.TargetCount <= 0)
            {
                return;
            }
            var parsed = int.TryParse(value?.Trim(), out var n) ? n : 0;
            SetCounter(parsed);
        }
    }

    public bool IsMissable
    {
        get => Model.IsMissable;
        set
        {
            if (Model.IsMissable == value)
            {
                return;
            }
            Model.IsMissable = value;
            OnPropertyChanged();
            _onMutated();
        }
    }

    public string Note
    {
        get => Model.Note;
        set
        {
            var next = value ?? string.Empty;
            if (Model.Note == next)
            {
                return;
            }
            Model.Note = next;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasNote));
            _onMutated();
        }
    }

    public bool HasNote => !string.IsNullOrWhiteSpace(Model.Note);

    public string WikiUrl
    {
        get => Model.WikiUrl;
        set
        {
            var next = value?.Trim() ?? string.Empty;
            if (Model.WikiUrl == next)
            {
                return;
            }
            Model.WikiUrl = next;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasWikiUrl));
            _onMutated();
        }
    }

    public bool HasWikiUrl => UrlValidator.IsSafeHttpUrl(Model.WikiUrl);

    public string TagsText
    {
        get => string.Join(", ", Model.Tags);
        set
        {
            var parts = (value ?? string.Empty)
                .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(t => t.TrimStart('#').Trim())
                .Where(t => !string.IsNullOrEmpty(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            Model.Tags = parts;
            Tags.Clear();
            foreach (var tag in parts)
            {
                Tags.Add(tag);
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(HasTags));
            _onMutated();
        }
    }

    public bool HasTags => Tags.Count > 0;

    public bool HasSubTasks => SubTasks.Count > 0;

    public bool IsSubTasksExpanded
    {
        get => _isSubTasksExpanded;
        set => SetProperty(ref _isSubTasksExpanded, value);
    }

    public string SubTaskSummaryText
    {
        get
        {
            if (SubTasks.Count == 0)
            {
                return string.Empty;
            }
            var summary = ProgressCalculator.CalculateItemSubTaskProgress(Model);
            return _appearance.Format("Str_SubTasksCountFmt", summary.Completed, summary.Total);
        }
    }

    public string NewSubTaskText
    {
        get => _newSubTaskText;
        set => SetProperty(ref _newSubTaskText, value);
    }

    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(SubTaskSummaryText));
    }

    private void SetCounter(int newCount)
    {
        if (Model.TargetCount <= 0)
        {
            return;
        }

        ProgressCalculator.ApplyCounterChange(Model, newCount);
        NotifyCounterAndCompletionChanged();
        _parentCategory.RefreshProgress();
        _onMutated();
    }

    private void NotifyCounterAndCompletionChanged()
    {
        OnPropertyChanged(nameof(CurrentCount));
        OnPropertyChanged(nameof(TargetCount));
        OnPropertyChanged(nameof(HasCounter));
        OnPropertyChanged(nameof(CounterText));
        OnPropertyChanged(nameof(CurrentCountText));
        OnPropertyChanged(nameof(TargetCountText));
        OnPropertyChanged(nameof(IsCompleted));
    }

    private void AddSubTask()
    {
        var title = NewSubTaskText?.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            return;
        }

        var subTaskModel = new SubTaskModel { Title = title };
        Model.SubTasks.Add(subTaskModel);
        SubTasks.Add(new SubTaskViewModel(subTaskModel, OnChildSubTaskChanged));
        NewSubTaskText = string.Empty;

        ProgressCalculator.SyncItemFromSubTasks(Model);
        OnPropertyChanged(nameof(HasSubTasks));
        OnPropertyChanged(nameof(SubTaskSummaryText));
        OnPropertyChanged(nameof(IsCompleted));

        _parentCategory.RefreshProgress();
        _onMutated();
    }

    private void DeleteSubTask(SubTaskViewModel? subTask)
    {
        if (subTask is null)
        {
            return;
        }

        Model.SubTasks.Remove(subTask.Model);
        SubTasks.Remove(subTask);

        ProgressCalculator.SyncItemFromSubTasks(Model);
        OnPropertyChanged(nameof(HasSubTasks));
        OnPropertyChanged(nameof(SubTaskSummaryText));
        OnPropertyChanged(nameof(IsCompleted));

        _parentCategory.RefreshProgress();
        _onMutated();
    }

    private void OnChildSubTaskChanged()
    {
        ProgressCalculator.SyncItemFromSubTasks(Model);
        OnPropertyChanged(nameof(IsCompleted));
        OnPropertyChanged(nameof(SubTaskSummaryText));
        _parentCategory.RefreshProgress();
        _onMutated();
    }
}
