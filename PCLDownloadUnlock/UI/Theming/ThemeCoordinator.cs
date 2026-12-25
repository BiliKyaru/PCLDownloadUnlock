using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;

namespace PCLDownloadUnlock.UI.Theming;

public static class ThemeCoordinator
{
    private static bool _installed;
    private static bool _applying;
    private static bool _initialized;
    private static AppThemeOption _option = AppThemeOption.System;
    private static ThemeCustomColor _lightCustom = new();
    private static ThemeCustomColor _darkCustom = new();

    public static ColorTheme CurrentTheme { get; private set; } = ColorTheme.CatBlue;

    public static AppThemeOption CurrentOption => _option;

    public static bool IsDarkMode { get; private set; }

    public static ThemeCustomColor Custom => IsDarkMode ? _darkCustom : _lightCustom;

    public static ThemeCustomColor GetCustom(bool dark) => dark ? _darkCustom : _lightCustom;

    public static event Action<bool, ColorTheme>? ColorModeChanged;

    public static void Install(Application app)
    {
        if (_installed)
        {
            return;
        }

        _installed = true;
        app.ActualThemeVariantChanged += (_, _) =>
        {
            if (_applying || _option != AppThemeOption.System)
            {
                return;
            }

            var dark = IsSystemDark(app);
            if (dark != IsDarkMode)
            {
                Refresh(dark, CurrentTheme);
            }
        };
    }

    public static void Configure(AppThemeOption option, ColorTheme theme, ThemeCustomColor lightCustom, ThemeCustomColor darkCustom)
    {
        _option = option;
        _lightCustom = lightCustom.Normalize();
        _darkCustom = darkCustom.Normalize();
        CurrentTheme = theme;
        if (Application.Current is not { } app)
        {
            return;
        }

        Install(app);
        Apply(option);
    }

    public static void Apply(AppThemeOption option)
    {
        if (Application.Current is not { } app)
        {
            return;
        }

        _option = option;
        _applying = true;
        try
        {
            app.RequestedThemeVariant = option switch
            {
                AppThemeOption.Dark => ThemeVariant.Dark,
                AppThemeOption.Light => ThemeVariant.Light,
                _ => ThemeVariant.Default
            };
        }
        finally
        {
            _applying = false;
        }

        var dark = option switch
        {
            AppThemeOption.Dark => true,
            AppThemeOption.Light => false,
            _ => IsSystemDark(app)
        };
        Refresh(dark, CurrentTheme);
    }

    public static void SetTheme(ColorTheme theme) => Refresh(IsDarkMode, theme);

    public static void SetCustom(ThemeCustomColor custom)
    {
        if (IsDarkMode)
        {
            _darkCustom = custom.Normalize();
        }
        else
        {
            _lightCustom = custom.Normalize();
        }

        Refresh(IsDarkMode, ColorTheme.Custom);
    }

    private static bool IsSystemDark(Application app) =>
        app.PlatformSettings?.GetColorValues().ThemeVariant == PlatformThemeVariant.Dark;

    private static void Refresh(bool dark, ColorTheme theme)
    {
        if (Application.Current is not { } app)
        {
            return;
        }

        var changed = !_initialized || dark != IsDarkMode || theme != CurrentTheme;
        _initialized = true;
        IsDarkMode = dark;
        CurrentTheme = theme;
        var resources = app.Resources;
        var custom = dark ? _darkCustom : _lightCustom;

        foreach (var entry in ThemeColorService.Calculate(dark, theme, custom))
        {
            var color = entry.Color.ToColor();
            if (entry.HasColorObject)
            {
                resources[$"ColorObject{entry.Key}"] = color;
            }

            if (entry.HasBrush)
            {
                resources[$"ColorBrush{entry.Key}"] = new SolidColorBrush(color);
            }
        }

        var accent = (Color)resources["ColorObject3"]!;
        var ladder4 = (Color)resources["ColorObject4"]!;
        resources["ColorBrushTextBoxSelection"] = new SolidColorBrush(Color.FromArgb(dark ? (byte)110 : (byte)85, accent.R, accent.G, accent.B));
        resources["ColorBrushSelection"] = new SolidColorBrush(Color.FromArgb(dark ? (byte)71 : (byte)115, ladder4.R, ladder4.G, ladder4.B));
        resources["ColorBrushDialogBackground"] = resources["ColorBrushBackground"];
        resources["ColorBrushWindowBackground"] = ThemeColorService.BuildWindowBackgroundBrush(dark, theme, custom);
        resources["ColorBrushTitle"] = BuildTitleBrush(dark, theme, custom);
        resources["ColorObject1"] = resources["ColorObject3"];
        resources["ColorObjectMsgBoxShadow"] = Color.Parse("#3c3c3c");
        resources["ColorBrushRedLight"] = new SolidColorBrush(Color.Parse("#ff4c4c"));
        resources["ColorBrushRedDark"] = new SolidColorBrush(Color.Parse("#ce2111"));
        resources["ColorBrushError"] = new SolidColorBrush(Color.Parse("#e74c3c"));
        resources["ColorBrushWarn"] = new SolidColorBrush(Color.Parse("#f39c12"));
        resources["ColorBrushFatal"] = new SolidColorBrush(Color.Parse("#c23616"));
        resources["ColorBrushInfo"] = new SolidColorBrush(Color.Parse("#000000"));
        resources["ColorBrushDebug"] = new SolidColorBrush(Color.Parse("#95a5a6"));

        if (changed)
        {
            ColorModeChanged?.Invoke(dark, theme);
        }
    }

    public static IBrush BuildTitleBrush(bool dark, ColorTheme theme, ThemeCustomColor custom)
    {
        var colors = ThemeColorService.GetTitleBarColors(dark, theme, custom);
        if (theme != ColorTheme.Custom || custom.Normalize().HueSpread == 0)
        {
            return new SolidColorBrush(colors[1].ToColor());
        }

        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            [
                new GradientStop(colors[0].ToColor(), 0),
                new GradientStop(colors[1].ToColor(), 0.5),
                new GradientStop(colors[2].ToColor(), 1)
            ]
        };
    }
}
