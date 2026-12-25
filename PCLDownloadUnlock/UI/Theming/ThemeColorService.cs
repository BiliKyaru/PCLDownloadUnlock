using Avalonia;
using Avalonia.Media;

namespace PCLDownloadUnlock.UI.Theming;

public static class ThemeColorService
{
    private static readonly string[] LadderKeys = ["1", "2", "3", "4", "5", "6", "7", "8"];

    internal static double AdjustLinear(double value, double adjustment)
    {
        if (adjustment == 0d)
        {
            return value;
        }

        value = Math.Clamp(value, 0d, 1d);
        adjustment = Math.Clamp(adjustment, -1d, 1d);
        return adjustment > 0d
            ? value + (1d - value) * adjustment
            : value + value * adjustment;
    }

    internal static double InverseAdjustLinear(double value, double adjusted)
    {
        if (value is <= 0d or >= 1d)
        {
            return 0d;
        }

        adjusted = Math.Clamp(adjusted, 0d, 1d);
        var result = adjusted >= value
            ? (adjusted - value) / (1d - value)
            : adjusted / value - 1d;
        return Math.Clamp(result, -1d, 1d);
    }

    public static IReadOnlyList<ThemeColorEntry> Calculate(bool dark, ColorTheme theme, ThemeCustomColor custom)
    {
        var tone = dark ? ToneProfile.Dark : ToneProfile.Light;
        var args = GetThemeArgs(theme, custom);
        var list = new List<ThemeColorEntry>(32);

        list.AddRange(CalculateGrays(tone));
        list.AddRange(CalculateColors(tone, args));
        return list;
    }

    public static IReadOnlyList<IBrush> GetLadder(bool dark, ColorTheme theme, ThemeCustomColor custom)
    {
        var entries = Calculate(dark, theme, custom);
        var map = entries.ToDictionary(e => e.Key, e => e.Color.ToColor(), StringComparer.Ordinal);
        return LadderKeys.Select(IBrush (key) => new SolidColorBrush(map[key])).ToList();
    }

    public static OklchColor[] GetTitleBarColors(bool dark, ColorTheme theme, ThemeCustomColor custom)
    {
        var tone = dark ? ToneProfile.Dark : ToneProfile.Light;
        if (theme == ColorTheme.Custom)
        {
            return custom.ToTitleBarColors(tone);
        }

        var (hue, lightAdj, chromaAdj, _) = GetThemeArgs(theme, custom);
        var color = OklchColor.FromLch(
            AdjustLinear(tone.L3, lightAdj),
            AdjustLinear(tone.C3, chromaAdj),
            hue);
        return [color, color, color];
    }

    public static IBrush BuildWindowBackgroundBrush(bool dark, ColorTheme theme, ThemeCustomColor custom)
    {
        var tone = dark ? ToneProfile.Dark : ToneProfile.Light;
        var (hue, _, _, _) = GetThemeArgs(theme, custom);
        var darkLight = dark ? 0.2d : 1d;
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.9d, 0d, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.1d, 1d, RelativeUnit.Relative),
            GradientStops =
            [
                new GradientStop(OklchColor.FromLch(0.84d * darkLight, tone.C5, hue - 15d).ToColor(), -0.1d),
                new GradientStop(OklchColor.FromLch(0.96d * darkLight, tone.C7, hue).ToColor(), 0.4d),
                new GradientStop(OklchColor.FromLch(0.84d * darkLight, tone.C5, hue + 15d).ToColor(), 1.1d)
            ]
        };
    }

    private static (int Hue, double LightAdjust, double ChromaAdjust, int HueSpread) GetThemeArgs(
        ColorTheme theme,
        ThemeCustomColor custom)
    {
        return theme switch
        {
            ColorTheme.SkyBlue => (235, 0.36d, 0.2d, 0),
            ColorTheme.CatBlue => (255, 0d, -0.2d, 0),
            ColorTheme.DeathBlue => (268, -0.05d, -0.1d, 0),
            ColorTheme.HmclBlue => (275, -0.03d, -0.35d, 0),
            ColorTheme.Custom => NormalizeCustomArgs(custom),
            _ => (255, 0d, -0.2d, 0)
        };
    }

    private static (int Hue, double LightAdjust, double ChromaAdjust, int HueSpread) NormalizeCustomArgs(
        ThemeCustomColor custom)
    {
        var n = custom.Normalize();
        return (n.Hue, n.LightnessBias, n.ChromaScale, n.HueSpread);
    }

    private static IEnumerable<ThemeColorEntry> CalculateGrays(ToneProfile tone)
    {
        return
        [
            new("Gray1", OklchColor.FromLch(tone.L1)),
            new("Gray2", OklchColor.FromLch(tone.L2)),
            new("Gray3", OklchColor.FromLch(tone.L3)),
            new("Gray4", OklchColor.FromLch(tone.L4)),
            new("Gray5", OklchColor.FromLch(tone.L5)),
            new("Gray6", OklchColor.FromLch(tone.L6)),
            new("Gray7", OklchColor.FromLch(tone.L7)),
            new("Gray8", OklchColor.FromLch(tone.L8)),
            new("HalfWhite", OklchColor.FromLch(tone.LWhite, alpha: tone.AHalfWhite), HasColorObject: false),
            new("SemiWhite", OklchColor.FromLch(tone.LWhite, alpha: tone.ASemiWhite), HasColorObject: false),
            new("White", OklchColor.FromLch(tone.LWhite), HasColorObject: false),
            new("Transparent", OklchColor.FromLch(tone.LWhite, alpha: tone.ATransparent), HasColorObject: false),
            new("TransparentBackground", OklchColor.FromLch(tone.LBackground, alpha: tone.ABackground), HasColorObject: false),
            new("Background", OklchColor.FromLch(tone.LBackground), HasColorObject: false),
            new("ToolTip", OklchColor.FromLch(tone.LBackground, alpha: tone.AToolTip), HasColorObject: false),
            new("RedBack", OklchColor.FromLch(tone.L7, 0.25d, 30d, tone.AHalfTransparent), HasColorObject: false),
            new("Memory", OklchColor.FromLch(tone.LForeground), HasColorObject: false)
        ];
    }

    private static IEnumerable<ThemeColorEntry> CalculateColors(
        ToneProfile tone,
        (int Hue, double LightAdj, double ChromaAdj, int HueSpread) args)
    {
        return
        [
            new("1", OklchColor.FromLch(AdjustLinear(tone.L1, args.LightAdj * 0.1d), AdjustLinear(tone.C1, args.ChromaAdj * 0.25d), args.Hue)),
            new("2", OklchColor.FromLch(AdjustLinear(tone.L2, args.LightAdj), AdjustLinear(tone.C2, args.ChromaAdj), args.Hue)),
            new("3", OklchColor.FromLch(AdjustLinear(tone.L3, args.LightAdj), AdjustLinear(tone.C3, args.ChromaAdj), args.Hue)),
            new("4", OklchColor.FromLch(AdjustLinear(tone.L4, args.LightAdj), AdjustLinear(tone.C4, args.ChromaAdj), args.Hue)),
            new("5", OklchColor.FromLch(AdjustLinear(tone.L5, args.LightAdj), AdjustLinear(tone.C5, args.ChromaAdj), args.Hue)),
            new("6", OklchColor.FromLch(AdjustLinear(tone.L6, args.LightAdj), AdjustLinear(tone.C6, args.ChromaAdj), args.Hue)),
            new("7", OklchColor.FromLch(AdjustLinear(tone.L7, args.LightAdj), AdjustLinear(tone.C7, args.ChromaAdj), args.Hue)),
            new("8", OklchColor.FromLch(AdjustLinear(tone.L8, args.LightAdj), AdjustLinear(tone.C8, args.ChromaAdj), args.Hue)),
            new("SemiTransparent", OklchColor.FromLch(AdjustLinear(tone.L8, args.LightAdj), AdjustLinear(tone.C8, args.ChromaAdj), args.Hue, tone.ASemiTransparent), HasColorObject: false),
            new("Bg0", OklchColor.FromLch(AdjustLinear(tone.L5, args.LightAdj), AdjustLinear(tone.C5, args.ChromaAdj), args.Hue), HasColorObject: false),
            new("Bg1", OklchColor.FromLch(AdjustLinear(tone.L7, args.LightAdj), AdjustLinear(tone.C7, args.ChromaAdj), args.Hue, tone.ASemiWhite), HasColorObject: false)
        ];
    }
}
