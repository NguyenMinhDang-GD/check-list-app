using System.Collections.ObjectModel;
using GameChecklist.App.Services;
using GameChecklist.Core.Models;
using GameChecklist.Core.Services;

namespace GameChecklist.App.ViewModels;

public sealed class CategoryViewModel : ObservableObject
{
    private readonly GameViewModel _parentGame;
    private readonly AppearanceManager _appearance;
    private readonly Action _onMutated;
    private ProgressSummary _progress;
    private bool _isSelected;

    public CategoryModel Model { get; }
    public ObservableCollection<ChecklistItemViewModel> Items { get; } = [];

    public CategoryViewModel(
        CategoryModel model,
        GameViewModel parentGame,
        AppearanceManager appearance,
        Action onMutated)
    {
        Model = model;
        _parentGame = parentGame;
        _appearance = appearance;
        _onMutated = onMutated;

        foreach (var itemModel in model.Items)
        {
            Items.Add(new ChecklistItemViewModel(itemModel, this, appearance, onMutated));
        }

        _progress = ProgressCalculator.CalculateCategoryProgress(Model);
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
            OnPropertyChanged();
            _onMutated();
        }
    }

    public int CompletedCount => _progress.Completed;
    public int TotalCount => _progress.Total;
    public double ProgressPercentage => _progress.Percentage;
    public string ProgressFractionText => $"{_progress.Completed}/{_progress.Total}";
    public string ProgressDisplayText => $"{_progress.Completed} / {_progress.Total}  •  {_progress.Percentage:0.#}%";

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public ChecklistItemViewModel AddItem(ChecklistItemModel model)
    {
        Model.Items.Add(model);
        var vm = new ChecklistItemViewModel(model, this, _appearance, _onMutated);
        Items.Add(vm);
        RefreshProgress();
        _onMutated();
        return vm;
    }

    public void RemoveItem(ChecklistItemViewModel item)
    {
        Model.Items.Remove(item.Model);
        Items.Remove(item);
        RefreshProgress();
        _onMutated();
    }

    public void RefreshProgress()
    {
        _progress = ProgressCalculator.CalculateCategoryProgress(Model);
        OnPropertyChanged(nameof(CompletedCount));
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(ProgressPercentage));
        OnPropertyChanged(nameof(ProgressFractionText));
        OnPropertyChanged(nameof(ProgressDisplayText));
        _parentGame.RefreshProgress();
    }

    public void RefreshLocalizedText()
    {
        foreach (var item in Items)
        {
            item.RefreshLocalizedText();
        }
    }
}
