using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;

namespace PCLDownloadUnlock.UI.Localization;

public static class LocalizationBackend
{
    private const string ResourcePathFormat = "Localization/Languages/{0}.axaml";
    private static readonly List<IResourceProvider> Providers = [];
    private static string? _currentLanguage;

    public static string? TryFindResource(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        return Application.Current is { } app && app.TryFindResource(key, out var value)
            ? value as string
            : null;
    }

    public static void ApplyLanguage(string? languageCode)
    {
        if (Application.Current is not { } app)
        {
            return;
        }

        var normalized = Lang.Normalize(languageCode);
        if (string.Equals(_currentLanguage, normalized, StringComparison.OrdinalIgnoreCase) && Providers.Count > 0)
        {
            return;
        }

        foreach (var provider in Providers)
        {
            app.Resources.MergedDictionaries.Remove(provider);
        }

        Providers.Clear();

        // 先加载基础语言字典，再叠加当前语言，确保缺译时回退到简体中文。
        AddDictionary(app, Lang.Chinese);
        if (!string.Equals(normalized, Lang.Chinese, StringComparison.OrdinalIgnoreCase))
        {
            AddDictionary(app, normalized);
        }

        _currentLanguage = normalized;
    }

    private static void AddDictionary(Application app, string languageCode)
    {
        var baseUri = new Uri("avares://PCLDownloadUnlock/");
        var include = new ResourceInclude(baseUri)
        {
            Source = new Uri(baseUri, string.Format(ResourcePathFormat, languageCode))
        };
        app.Resources.MergedDictionaries.Add(include);
        Providers.Add(include);
    }
}
