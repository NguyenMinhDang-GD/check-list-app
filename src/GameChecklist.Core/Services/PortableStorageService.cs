using System.Text.Encodings.Web;
using System.Text.Json;
using GameChecklist.Core.Models;

namespace GameChecklist.Core.Services;

public sealed record LoadResult<T>(T Data, bool RecoveredFromBackup, string? ErrorDetail);

/// <summary>
/// Persists checklist data and settings inside a portable ./data/ folder next to the executable,
/// using atomic writes (.tmp -> .bak -> .json) and automatic backup recovery.
/// </summary>
public sealed class PortableStorageService
{
    private const string ChecklistsFileName = "checklists.json";
    private const string SettingsFileName = "settings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly object _syncLock = new();

    public string DataDirectory { get; }
    public bool IsUsingFallbackLocation { get; }

    public string ChecklistsPath => Path.Combine(DataDirectory, ChecklistsFileName);
    public string ChecklistsBackupPath => ChecklistsPath + ".bak";
    public string SettingsPath => Path.Combine(DataDirectory, SettingsFileName);
    public string SettingsBackupPath => SettingsPath + ".bak";

    public PortableStorageService(string? baseDirectoryOverride = null)
    {
        var baseDir = string.IsNullOrWhiteSpace(baseDirectoryOverride)
            ? AppContext.BaseDirectory
            : baseDirectoryOverride;

        var preferredDir = Path.Combine(baseDir, "data");
        if (TryEnsureWritableDirectory(preferredDir))
        {
            DataDirectory = preferredDir;
            IsUsingFallbackLocation = false;
        }
        else
        {
            var fallbackDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GameChecklist",
                "data");
            Directory.CreateDirectory(fallbackDir);
            DataDirectory = fallbackDir;
            IsUsingFallbackLocation = true;
        }
    }

    public LoadResult<ChecklistStore> LoadChecklists()
    {
        lock (_syncLock)
        {
            return LoadWithBackupFallback(ChecklistsPath, () => new ChecklistStore());
        }
    }

    public void SaveChecklists(ChecklistStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        lock (_syncLock)
        {
            AtomicWriteJson(ChecklistsPath, store);
        }
    }

    public LoadResult<AppSettings> LoadSettings()
    {
        lock (_syncLock)
        {
            var result = LoadWithBackupFallback(SettingsPath, () => new AppSettings());
            result.Data.Opacity = Math.Clamp(result.Data.Opacity, 0.4, 1.0);
            if (result.Data.Language is not ("vi" or "en"))
            {
                result.Data.Language = "vi";
            }
            if (result.Data.Theme is not ("dark" or "light"))
            {
                result.Data.Theme = "dark";
            }
            return result;
        }
    }

    public void SaveSettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        lock (_syncLock)
        {
            settings.Opacity = Math.Clamp(settings.Opacity, 0.4, 1.0);
            AtomicWriteJson(SettingsPath, settings);
        }
    }

    private LoadResult<T> LoadWithBackupFallback<T>(string path, Func<T> defaultFactory) where T : class
    {
        var backupPath = path + ".bak";

        if (!File.Exists(path))
        {
            if (File.Exists(backupPath) && TryDeserialize<T>(backupPath, out var onlyBackup, out _))
            {
                return new LoadResult<T>(onlyBackup!, true, null);
            }

            return new LoadResult<T>(defaultFactory(), false, null);
        }

        if (TryDeserialize<T>(path, out var primaryData, out var primaryError))
        {
            return new LoadResult<T>(primaryData!, false, null);
        }

        if (File.Exists(backupPath) && TryDeserialize<T>(backupPath, out var backupData, out _))
        {
            return new LoadResult<T>(backupData!, true, primaryError);
        }

        return new LoadResult<T>(defaultFactory(), false, primaryError);
    }

    private static bool TryDeserialize<T>(string filePath, out T? data, out string? error) where T : class
    {
        try
        {
            var json = File.ReadAllText(filePath);
            data = JsonSerializer.Deserialize<T>(json, JsonOptions);
            if (data is null)
            {
                error = "Deserialized null content.";
                return false;
            }

            error = null;
            return true;
        }
        catch (Exception ex)
        {
            data = null;
            error = ex.Message;
            return false;
        }
    }

    private void AtomicWriteJson<T>(string targetPath, T payload)
    {
        Directory.CreateDirectory(DataDirectory);
        var tempPath = targetPath + ".tmp";
        var backupPath = targetPath + ".bak";

        using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, payload, JsonOptions);
            stream.Flush(flushToDisk: true);
        }

        if (File.Exists(targetPath))
        {
            File.Copy(targetPath, backupPath, overwrite: true);
        }

        File.Move(tempPath, targetPath, overwrite: true);
    }

    private static bool TryEnsureWritableDirectory(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var probePath = Path.Combine(directory, $".write_probe_{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probePath, "ok");
            File.Delete(probePath);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
