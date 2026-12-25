namespace PCLDownloadUnlock.UI.Theming;

public enum AppThemeOption
{
    System,
    Light,
    Dark
}

public enum ColorTheme
{
    CatBlue,
    SkyBlue,
    DeathBlue,
    HmclBlue,
    Custom
}

public sealed record ToneProfile(
    double L1 = 0.35d,
    double L2 = 0.5d,
    double L3 = 0.575d,
    double L4 = 0.65d,
    double L5 = 0.8d,
    double L6 = 0.92d,
    double L7 = 0.94d,
    double L8 = 0.96d,
    double LWhite = 1d,
    double LForeground = 0d,
    double LBackground = 0.995d,
    double C1 = 0.025d,
    double C2 = 0.188d,
    double C3 = 0.213d,
    double C4 = 0.168d,
    double C5 = 0.093d,
    double C6 = 0.036d,
    double C7 = 0.028d,
    double C8 = 0.018d,
    double ASemiWhite = 0.733d,
    double AHalfWhite = 0.333d,
    double ASemiTransparent = 0.004d,
    double AHalfTransparent = 0.5d,
    double ATransparent = 0d,
    double ABackground = 0.824d,
    double AToolTip = 0.9d)
{
    public static readonly ToneProfile Light = new();

    public static readonly ToneProfile Dark = new(
        L1: 0.96d, L2: 0.75d, L3: 0.6d, L4: 0.65d,
        L5: 0.45d, L6: 0.25d, L7: 0.225d, L8: 0.2d,
        LBackground: 0.3d, LForeground: 1d, LWhite: 0.275d);
}

public sealed record ThemeColorEntry(
    string Key,
    OklchColor Color,
    bool HasColorObject = true,
    bool HasBrush = true);

public sealed record ThemeCustomColor
{
    public int Hue { get; init; } = 180;
    public double ChromaScale { get; init; } = -0.2d;
    public double LightnessBias { get; init; }
    public int HueSpread { get; init; }

    public static ThemeCustomColor FromSrgb(
        byte red,
        byte green,
        byte blue,
        ToneProfile? tone = null,
        int hueSpread = 0,
        int fallbackHue = 180)
    {
        var profile = tone ?? ToneProfile.Light;
        var color = OklchColor.FromSrgb(red, green, blue);
        var hue = color.C < 0.0001d ? fallbackHue : (int)Math.Round(color.H);

        return new ThemeCustomColor
        {
            Hue = NormalizeHue(hue),
            ChromaScale = ThemeColorService.InverseAdjustLinear(profile.C3, color.C),
            LightnessBias = ThemeColorService.InverseAdjustLinear(profile.L3, color.L),
            HueSpread = Math.Clamp(hueSpread, -90, 90)
        }.Normalize();
    }

    public OklchColor ToReferenceColor(ToneProfile tone)
    {
        var normalized = Normalize();
        return OklchColor.FromLch(
            ThemeColorService.AdjustLinear(tone.L3, normalized.LightnessBias),
            ThemeColorService.AdjustLinear(tone.C3, normalized.ChromaScale),
            normalized.Hue);
    }

    public OklchColor[] ToTitleBarColors(ToneProfile tone)
    {
        var normalized = Normalize();
        var lightness = ThemeColorService.AdjustLinear(tone.L3, normalized.LightnessBias);
        var chroma = ThemeColorService.AdjustLinear(tone.C3, normalized.ChromaScale);
        return
        [
            OklchColor.FromLch(lightness, chroma, normalized.Hue - normalized.HueSpread),
            OklchColor.FromLch(lightness, chroma, normalized.Hue),
            OklchColor.FromLch(lightness, chroma, normalized.Hue + normalized.HueSpread)
        ];
    }

    public ThemeCustomColor Normalize() => this with
    {
        Hue = NormalizeHue(Hue),
        ChromaScale = Math.Clamp(ChromaScale, -1d, 1d),
        LightnessBias = Math.Clamp(LightnessBias, -1d, 1d),
        HueSpread = Math.Clamp(HueSpread, -90, 90)
    };

    private static int NormalizeHue(int hue) => (hue % 360 + 360) % 360;
}
