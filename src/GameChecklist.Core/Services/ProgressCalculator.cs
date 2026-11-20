using GameChecklist.Core.Models;

namespace GameChecklist.Core.Services;

/// <summary>
/// Aggregated completion statistics.
/// </summary>
public readonly record struct ProgressSummary(int Completed, int Total, double Percentage);

/// <summary>
/// Computes progress metrics and keeps completion states synchronized across counters and sub-tasks.
/// </summary>
public static class ProgressCalculator
{
    public static ProgressSummary CalculateCategoryProgress(CategoryModel? category)
    {
        if (category is null || category.Items.Count == 0)
        {
            return new ProgressSummary(0, 0, 0);
        }

        var total = category.Items.Count;
        var completed = category.Items.Count(item => item.IsCompleted);
        var percentage = Math.Round((double)completed / total * 100.0, 1);
        return new ProgressSummary(completed, total, percentage);
    }

    public static ProgressSummary CalculateGameProgress(GameChecklistModel? game)
    {
        if (game is null || game.Categories.Count == 0)
        {
            return new ProgressSummary(0, 0, 0);
        }

        var total = 0;
        var completed = 0;

        foreach (var category in game.Categories)
        {
            total += category.Items.Count;
            completed += category.Items.Count(item => item.IsCompleted);
        }

        if (total == 0)
        {
            return new ProgressSummary(0, 0, 0);
        }

        var percentage = Math.Round((double)completed / total * 100.0, 1);
        return new ProgressSummary(completed, total, percentage);
    }

    public static ProgressSummary CalculateItemSubTaskProgress(ChecklistItemModel? item)
    {
        if (item is null || item.SubTasks.Count == 0)
        {
            return new ProgressSummary(0, 0, 0);
        }

        var total = item.SubTasks.Count;
        var completed = item.SubTasks.Count(st => st.IsCompleted);
        var percentage = Math.Round((double)completed / total * 100.0, 1);
        return new ProgressSummary(completed, total, percentage);
    }

    /// <summary>
    /// Updates item completion and synchronizes any counter and child sub-tasks.
    /// </summary>
    public static void ApplyItemCompletionToggle(ChecklistItemModel item, bool isCompleted)
    {
        item.IsCompleted = isCompleted;

        if (item.TargetCount > 0)
        {
            item.CurrentCount = isCompleted ? item.TargetCount : 0;
        }

        if (item.SubTasks.Count > 0)
        {
            foreach (var subTask in item.SubTasks)
            {
                subTask.IsCompleted = isCompleted;
            }
        }
    }

    /// <summary>
    /// Clamps the counter value and updates IsCompleted when reaching TargetCount.
    /// </summary>
    public static void ApplyCounterChange(ChecklistItemModel item, int newCount)
    {
        if (item.TargetCount <= 0)
        {
            item.CurrentCount = 0;
            return;
        }

        var clamped = Math.Clamp(newCount, 0, item.TargetCount);
        item.CurrentCount = clamped;
        item.IsCompleted = clamped >= item.TargetCount;
    }

    /// <summary>
    /// Sets TargetCount on an item and clamps CurrentCount accordingly.
    /// </summary>
    public static void ApplyTargetCountChange(ChecklistItemModel item, int newTargetCount)
    {
        if (newTargetCount <= 0)
        {
            item.TargetCount = 0;
            item.CurrentCount = 0;
            return;
        }

        item.TargetCount = newTargetCount;
        item.CurrentCount = Math.Clamp(item.CurrentCount, 0, newTargetCount);
        item.IsCompleted = item.CurrentCount >= item.TargetCount;
    }

    /// <summary>
    /// Synchronizes parent completion from its sub-tasks (all completed => parent completed).
    /// </summary>
    public static void SyncItemFromSubTasks(ChecklistItemModel item)
    {
        if (item.SubTasks.Count == 0)
        {
            return;
        }

        item.IsCompleted = item.SubTasks.All(st => st.IsCompleted);
    }
}
