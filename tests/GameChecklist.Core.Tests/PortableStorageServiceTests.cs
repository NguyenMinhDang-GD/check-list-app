using GameChecklist.Core.Models;
using GameChecklist.Core.Services;

namespace GameChecklist.Core.Tests;

public sealed class PortableStorageServiceTests : IDisposable
{
    private readonly string _tempRoot;

    public PortableStorageServiceTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"GameChecklistTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot))
            {
                Directory.Delete(_tempRoot, recursive: true);
            }
        }
        catch
        {
            // Ignore cleanup lock in temp dir
        }
    }

    [Fact]
    public void SaveAndLoadChecklists_PreservesVietnameseUnicodeAndCreatesBackup()
    {
        var storage = new PortableStorageService(_tempRoot);
        Assert.False(storage.IsUsingFallbackLocation);

        var store1 = new ChecklistStore
        {
            Games =
            [
                new GameChecklistModel
                {
                    Name = "Hành trình Khởi đầu",
                    Categories =
                    [
                        new CategoryModel
                        {
                            Name = "Nhiệm vụ Dễ bỏ lỡ",
                            Items =
                            [
                                new ChecklistItemModel { Title = "Đánh boss đầu tiên", IsMissable = true }
                            ]
                        }
                    ]
                }
            ]
        };

        storage.SaveChecklists(store1);
        Assert.True(File.Exists(storage.ChecklistsPath));
        Assert.False(File.Exists(storage.ChecklistsBackupPath));

        var rawJson = File.ReadAllText(storage.ChecklistsPath);
        Assert.Contains("Hành trình Khởi đầu", rawJson);
        Assert.DoesNotContain("\\u1EC7", rawJson);

        // Second save creates .bak
        store1.Games[0].Name = "Hành trình Cập nhật";
        storage.SaveChecklists(store1);
        Assert.True(File.Exists(storage.ChecklistsBackupPath));

        var loaded = storage.LoadChecklists();
        Assert.False(loaded.RecoveredFromBackup);
        Assert.Equal("Hành trình Cập nhật", loaded.Data.Games[0].Name);
    }

    [Fact]
    public void LoadChecklists_WhenPrimaryCorrupted_RecoversFromBackup()
    {
        var storage = new PortableStorageService(_tempRoot);

        var initial = new ChecklistStore
        {
            Games = [new GameChecklistModel { Name = "Elden Ring" }]
        };
        storage.SaveChecklists(initial);

        initial.Games[0].Name = "Elden Ring Updated";
        storage.SaveChecklists(initial);

        // Corrupt primary JSON
        File.WriteAllText(storage.ChecklistsPath, "{ corrupt json !!!");

        var recovered = storage.LoadChecklists();
        Assert.True(recovered.RecoveredFromBackup);
        Assert.Single(recovered.Data.Games);
        Assert.Equal("Elden Ring", recovered.Data.Games[0].Name);
    }

    [Fact]
    public void SaveAndLoadSettings_PersistsThemeLanguageOpacityAndBounds()
    {
        var storage = new PortableStorageService(_tempRoot);

        var settings = new AppSettings
        {
            Language = "en",
            Theme = "light",
            IsAlwaysOnTop = true,
            IsMiniMode = true,
            Opacity = 0.65,
            MiniLeft = 100,
            MiniTop = 120,
            MiniWidth = 360,
            MiniHeight = 500
        };

        storage.SaveSettings(settings);
        var loaded = storage.LoadSettings();

        Assert.False(loaded.RecoveredFromBackup);
        Assert.Equal("en", loaded.Data.Language);
        Assert.Equal("light", loaded.Data.Theme);
        Assert.True(loaded.Data.IsAlwaysOnTop);
        Assert.True(loaded.Data.IsMiniMode);
        Assert.Equal(0.65, loaded.Data.Opacity, 3);
        Assert.Equal(360, loaded.Data.MiniWidth);
    }
}
