namespace GameChecklist.Core.Models;

/// <summary>
/// Root container persisted to checklists.json.
/// </summary>
public sealed class ChecklistStore
{
    public int SchemaVersion { get; set; } = 1;
    public List<GameChecklistModel> Games { get; set; } = [];
}

/// <summary>
/// Represents a single game's completion checklist.
/// </summary>
public sealed class GameChecklistModel
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<CategoryModel> Categories { get; set; } = [];
}

/// <summary>
/// Represents a region, chapter, or group inside a game.
/// </summary>
public sealed class CategoryModel
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public bool IsExpanded { get; set; } = true;
    public List<ChecklistItemModel> Items { get; set; } = [];
}

/// <summary>
/// Represents an individual goal, boss, quest, or collectible.
/// </summary>
public sealed class ChecklistItemModel
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public int CurrentCount { get; set; }
    public int TargetCount { get; set; }
    public string Note { get; set; } = string.Empty;
    public string WikiUrl { get; set; } = string.Empty;
    public bool IsMissable { get; set; }
    public List<string> Tags { get; set; } = [];
    public List<SubTaskModel> SubTasks { get; set; } = [];
}

/// <summary>
/// Represents an optional sub-step inside a checklist item.
/// </summary>
public sealed class SubTaskModel
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
}

/// <summary>
/// Persisted application preferences and window state for both Full and Mini modes.
/// </summary>
public sealed class AppSettings
{
    public string Language { get; set; } = "vi";
    public string Theme { get; set; } = "dark";
    public bool IsAlwaysOnTop { get; set; }
    public bool IsMiniMode { get; set; }
    public double Opacity { get; set; } = 1.0;

    public double? NormalLeft { get; set; }
    public double? NormalTop { get; set; }
    public double NormalWidth { get; set; } = 980;
    public double NormalHeight { get; set; } = 660;

    public double? MiniLeft { get; set; }
    public double? MiniTop { get; set; }
    public double MiniWidth { get; set; } = 340;
    public double MiniHeight { get; set; } = 480;

    public string? LastGameId { get; set; }
    public string? LastCategoryId { get; set; }
    public bool HideCompleted { get; set; }
    public bool OnlyMissable { get; set; }
}
