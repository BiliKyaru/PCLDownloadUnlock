namespace PCLDownloadUnlock.UI.Localization;

public static class Lang
{
    public const string Chinese = "zh-CN";
    public const string English = "en-US";

    public static string Normalize(string? language) =>
        string.Equals(language, English, StringComparison.OrdinalIgnoreCase) ? English : Chinese;

    public static string Text(string key) => LocalizationBackend.TryFindResource(key) ?? key;

    public static string Format(string key, params object[] args) => string.Format(Text(key), args);
}
