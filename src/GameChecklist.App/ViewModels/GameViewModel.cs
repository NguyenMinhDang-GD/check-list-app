using System.Collections.ObjectModel;
using GameChecklist.App.Services;
using GameChecklist.Core.Models;
using GameChecklist.Core.Services;

namespace GameChecklist.App.ViewModels;

public sealed class GameViewModel : ObservableObject
{
    private readonly AppearanceManager _appearance;
    private readonly Action _onMutated;
    private ProgressSummary _progress;
    private bool _isExpanded = true;
    private bool _isSelected;

    public GameChecklistModel Model { get; }
    public ObservableCollection<CategoryViewModel> Categories { get; } = [];

    public GameViewModel(
        GameChecklistModel model,
        AppearanceManager appearance,
        Action onMutated)
    {
        Model = model;
        _appearance = appearance;
        _onMutated = onMutated;

        foreach (var category in model.Categories)
        {
            Categories.Add(new CategoryViewModel(category, this, appearance, onMutated));
        }

        _progress = ProgressCalculator.CalculateGameProgress(Model);
    }

    public string Id => Model.Id;

    public string Name
    {
        get => Model.Name;
        set
        {
            var next = value?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(next) || Model.Name == next)
            {
                return;
            }
            Model.Name = next;
            Model.UpdatedAt = DateTimeOffset.UtcNow;
            OnPropertyChanged();
            _onMutated();
        }
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public int CompletedCount => _progress.Completed;
    public int TotalCount => _progress.Total;
    public double ProgressPercentage => _progress.Percentage;
    public string ProgressBadgeText => $"{_progress.Percentage:0.#}%";
    public string ProgressFractionText => $"{_progress.Completed}/{_progress.Total}";

    public CategoryViewModel AddCategory(string name)
    {
        var model = new CategoryModel { Name = name.Trim() };
        Model.Categories.Add(model);
        var vm = new CategoryViewModel(model, this, _appearance, _onMutated);
        Categories.Add(vm);
        RefreshProgress();
        _onMutated();
        return vm;
    }

    public void RemoveCategory(CategoryViewModel category)
    {
        Model.Categories.Remove(category.Model);
        Categories.Remove(category);
        RefreshProgress();
        _onMutated();
    }

    public void RefreshProgress()
    {
        _progress = ProgressCalculator.CalculateGameProgress(Model);
        OnPropertyChanged(nameof(CompletedCount));
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(ProgressPercentage));
        OnPropertyChanged(nameof(ProgressBadgeText));
        OnPropertyChanged(nameof(ProgressFractionText));
    }

    public void RefreshLocalizedText()
    {
        foreach (var category in Categories)
        {
            category.RefreshLocalizedText();
        }
    }
}
