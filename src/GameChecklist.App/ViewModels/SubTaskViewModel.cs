using GameChecklist.Core.Models;

namespace GameChecklist.App.ViewModels;

public sealed class SubTaskViewModel : ObservableObject
{
    private readonly Action _onChanged;
    private bool _suppressNotification;

    public SubTaskModel Model { get; }

    public SubTaskViewModel(SubTaskModel model, Action onChanged)
    {
        Model = model;
        _onChanged = onChanged;
    }

    public string Title
    {
        get => Model.Title;
        set
        {
            var trimmed = value?.Trim() ?? string.Empty;
            if (Model.Title == trimmed || string.IsNullOrEmpty(trimmed))
            {
                return;
            }
            Model.Title = trimmed;
            OnPropertyChanged();
            if (!_suppressNotification)
            {
                _onChanged();
            }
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
            Model.IsCompleted = value;
            OnPropertyChanged();
            if (!_suppressNotification)
            {
                _onChanged();
            }
        }
    }

    public void SyncCompletionFromParent(bool isCompleted)
    {
        if (Model.IsCompleted == isCompleted)
        {
            return;
        }
        _suppressNotification = true;
        Model.IsCompleted = isCompleted;
        OnPropertyChanged(nameof(IsCompleted));
        _suppressNotification = false;
    }
}
