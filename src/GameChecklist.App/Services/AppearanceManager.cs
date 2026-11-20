using System.Windows;

namespace GameChecklist.App.Services;

/// <summary>
/// Manages live switching of color themes (dark/light) and UI languages (vi/en)
/// via Application.Current.Resources.MergedDictionaries.
/// </summary>
public sealed class AppearanceManager
{
    private ResourceDictionary? _themeDictionary;
    private ResourceDictionary? _languageDictionary;

    public string CurrentTheme { get; private set; } = "dark";
    public string CurrentLanguage { get; private set; } = "vi";

    public event EventHandler? LanguageChanged;
    public event EventHandler? ThemeChanged;

    public void InitializeFromAppResources(string theme, string language)
    {
        ApplyTheme(theme);
        ApplyLanguage(language);
    }

    public void ApplyTheme(string theme)
    {
        var normalized = string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase)
            ? "light"
            : "dark";

        var sourceUri = new Uri(
            normalized == "light" ? "Themes/Colors.Light.xaml" : "Themes/Colors.Dark.xaml",
            UriKind.Relative);

        ReplaceDictionary(ref _themeDictionary, "Themes/Colors.", sourceUri, insertAt: 0);
        CurrentTheme = normalized;
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ApplyLanguage(string language)
    {
        var normalized = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase)
            ? "en"
            : "vi";

        var sourceUri = new Uri(
            normalized == "en" ? "Resources/Strings.en.xaml" : "Resources/Strings.vi.xaml",
            UriKind.Relative);

        ReplaceDictionary(ref _languageDictionary, "Resources/Strings.", sourceUri, insertAt: 1);
        CurrentLanguage = normalized;
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    public string GetString(string key, string fallback = "")
    {
        if (Application.Current?.TryFindResource(key) is string value)
        {
            return value;
        }
        return fallback;
    }

    public string Format(string key, params object[] args)
    {
        var template = GetString(key, string.Empty);
        return string.IsNullOrEmpty(template) ? string.Empty : string.Format(template, args);
    }

    private static void ReplaceDictionary(
        ref ResourceDictionary? tracked,
        string matchSubstring,
        Uri newSource,
        int insertAt)
    {
        var merged = Application.Current?.Resources.MergedDictionaries;
        if (merged is null)
        {
            return;
        }

        var existingIndex = -1;
        if (tracked is not null)
        {
            existingIndex = merged.IndexOf(tracked);
        }
        else
        {
            for (var i = 0; i < merged.Count; i++)
            {
                var src = merged[i].Source?.OriginalString;
                if (src is not null && src.Contains(matchSubstring, StringComparison.OrdinalIgnoreCase))
                {
                    tracked = merged[i];
                    existingIndex = i;
                    break;
                }
            }
        }

        var nextDict = new ResourceDictionary { Source = newSource };

        if (existingIndex >= 0)
        {
            merged[existingIndex] = nextDict;
        }
        else
        {
            var safeIndex = Math.Clamp(insertAt, 0, merged.Count);
            merged.Insert(safeIndex, nextDict);
        }

        tracked = nextDict;
    }
}
