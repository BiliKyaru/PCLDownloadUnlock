using System.Text.Json;
using System.Text.Json.Serialization;
using PCLDownloadUnlock.UI.Localization;
using PCLDownloadUnlock.UI.Theming;

namespace PCLDownloadUnlock;

internal sealed class SettingsData
{
    public string? LastPath { get; set; }
    public string Language { get; set; } = Lang.Chinese;
    public AppThemeOption Theme { get; set; } = AppThemeOption.System;
    public ColorTheme ThemeColor { get; set; } = ColorTheme.CatBlue;
    public ThemeCustomColor CustomTheme { get; set; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ThemeCustomColor? LightCustom { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ThemeCustomColor? DarkCustom { get; set; }

    [JsonIgnore]
    public ColorTheme CustomThemeChoice => Enum.IsDefined(ThemeColor) ? ThemeColor : ColorTheme.CatBlue;

    [JsonIgnore]
    public AppThemeOption ThemeMode => Enum.IsDefined(Theme) ? Theme : AppThemeOption.System;

    public ThemeCustomColor GetCustomTheme(bool dark) => ((dark ? DarkCustom : LightCustom) ?? CustomTheme ?? new()).Normalize();

    public void SetCustomTheme(bool dark, ThemeCustomColor custom)
    {
        if (dark)
        {
            DarkCustom = custom.Normalize();
        }
        else
        {
            LightCustom = custom.Normalize();
        }
    }
}

internal static class AppSettings
{
    private static readonly Lock Sync = new();

    private static string Dir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PCLDownloadUnlock");

    private static string FilePath => Path.Combine(Dir, "settings.json");

    public static SettingsData Current { get; private set; } = new();

    public static void Load()
    {
        lock (Sync)
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    Current = JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(FilePath)) ?? new();
                }

                Normalize(Current);
            }
            catch (Exception)
            {
                Current = new();
            }
        }
    }

    private static void Normalize(SettingsData data)
    {
        data.Language = Lang.Normalize(data.Language);
        if (!Enum.IsDefined(data.Theme))
        {
            data.Theme = AppThemeOption.System;
        }

        if (!Enum.IsDefined(data.ThemeColor))
        {
            data.ThemeColor = ColorTheme.CatBlue;
        }

        data.CustomTheme = (data.CustomTheme ?? new()).Normalize();
        if (data.LightCustom is not null)
        {
            data.LightCustom = data.LightCustom.Normalize();
        }

        if (data.DarkCustom is not null)
        {
            data.DarkCustom = data.DarkCustom.Normalize();
        }
    }

    public static void Save()
    {
        lock (Sync)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception)
            {
            }
        }
    }
}
