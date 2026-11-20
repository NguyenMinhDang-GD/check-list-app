using GameChecklist.Core.Models;
using GameChecklist.Core.Services;

namespace GameChecklist.Core.Tests;

public sealed class ProgressCalculatorTests
{
    [Fact]
    public void CalculateProgress_ComputesCategoryAndGameSummaries()
    {
        var game = new GameChecklistModel
        {
            Name = "Test RPG",
            Categories =
            [
                new CategoryModel
                {
                    Name = "Zone 1",
                    Items =
                    [
                        new ChecklistItemModel { Title = "A", IsCompleted = true },
                        new ChecklistItemModel { Title = "B", IsCompleted = false }
                    ]
                },
                new CategoryModel
                {
                    Name = "Zone 2",
                    Items =
                    [
                        new ChecklistItemModel { Title = "C", IsCompleted = true },
                        new ChecklistItemModel { Title = "D", IsCompleted = true }
                    ]
                }
            ]
        };

        var cat1 = ProgressCalculator.CalculateCategoryProgress(game.Categories[0]);
        var overall = ProgressCalculator.CalculateGameProgress(game);

        Assert.Equal(new ProgressSummary(1, 2, 50.0), cat1);
        Assert.Equal(new ProgressSummary(3, 4, 75.0), overall);
    }

    [Fact]
    public void ApplyCounterChange_ClampsAndTogglesCompletion()
    {
        var item = new ChecklistItemModel
        {
            Title = "Collectibles",
            CurrentCount = 0,
            TargetCount = 3
        };

        ProgressCalculator.ApplyCounterChange(item, 5);
        Assert.Equal(3, item.CurrentCount);
        Assert.True(item.IsCompleted);

        ProgressCalculator.ApplyCounterChange(item, 2);
        Assert.Equal(2, item.CurrentCount);
        Assert.False(item.IsCompleted);

        ProgressCalculator.ApplyCounterChange(item, -4);
        Assert.Equal(0, item.CurrentCount);
        Assert.False(item.IsCompleted);
    }

    [Fact]
    public void ApplyItemCompletionToggle_SyncsCounterAndSubTasks()
    {
        var item = new ChecklistItemModel
        {
            Title = "Quest",
            CurrentCount = 1,
            TargetCount = 4,
            SubTasks =
            [
                new SubTaskModel { Title = "S1", IsCompleted = false },
                new SubTaskModel { Title = "S2", IsCompleted = true }
            ]
        };

        ProgressCalculator.ApplyItemCompletionToggle(item, true);
        Assert.True(item.IsCompleted);
        Assert.Equal(4, item.CurrentCount);
        Assert.All(item.SubTasks, st => Assert.True(st.IsCompleted));

        ProgressCalculator.ApplyItemCompletionToggle(item, false);
        Assert.False(item.IsCompleted);
        Assert.Equal(0, item.CurrentCount);
        Assert.All(item.SubTasks, st => Assert.False(st.IsCompleted));
    }

    [Fact]
    public void SyncItemFromSubTasks_UpdatesParentOnlyWhenAllDone()
    {
        var item = new ChecklistItemModel
        {
            Title = "Quest",
            SubTasks =
            [
                new SubTaskModel { Title = "S1", IsCompleted = true },
                new SubTaskModel { Title = "S2", IsCompleted = false }
            ]
        };

        ProgressCalculator.SyncItemFromSubTasks(item);
        Assert.False(item.IsCompleted);

        item.SubTasks[1].IsCompleted = true;
        ProgressCalculator.SyncItemFromSubTasks(item);
        Assert.True(item.IsCompleted);
    }

    [Fact]
    public void ApplyTargetCountChange_ResetsOrClampsProperly()
    {
        var item = new ChecklistItemModel { Title = "Item", CurrentCount = 4, TargetCount = 5 };

        ProgressCalculator.ApplyTargetCountChange(item, 3);
        Assert.Equal(3, item.TargetCount);
        Assert.Equal(3, item.CurrentCount);
        Assert.True(item.IsCompleted);

        ProgressCalculator.ApplyTargetCountChange(item, 0);
        Assert.Equal(0, item.TargetCount);
        Assert.Equal(0, item.CurrentCount);
    }
}
