using Avalonia.Media;

namespace PCLDownloadUnlock.UI.Theming;

public readonly record struct OklchColor(double L, double C, double H, double Alpha = 1d)
{
    public static OklchColor FromLch(double l, double c = 0d, double h = 0d, double alpha = 1d) =>
        new(Math.Clamp(l, 0d, 1d), Math.Max(0d, c), NormalizeHue(h), Math.Clamp(alpha, 0d, 1d));

    public static OklchColor FromSrgb(byte red, byte green, byte blue, double alpha = 1d)
    {
        var r = SrgbToLinear(red / 255d);
        var g = SrgbToLinear(green / 255d);
        var b = SrgbToLinear(blue / 255d);

        var l = 0.4122214708d * r + 0.5363325363d * g + 0.0514459929d * b;
        var m = 0.2119034982d * r + 0.6806995451d * g + 0.1073969566d * b;
        var s = 0.0883024619d * r + 0.2817188376d * g + 0.6299787005d * b;

        var lRoot = Math.Cbrt(l);
        var mRoot = Math.Cbrt(m);
        var sRoot = Math.Cbrt(s);

        var okL = 0.2104542553d * lRoot + 0.7936177850d * mRoot - 0.0040720468d * sRoot;
        var okA = 1.9779984951d * lRoot - 2.4285922050d * mRoot + 0.4505937099d * sRoot;
        var okB = 0.0259040371d * lRoot + 0.7827717662d * mRoot - 0.8086757660d * sRoot;

        var c = Math.Sqrt(okA * okA + okB * okB);
        var h = c < 1e-6d ? 0d : NormalizeHue(Math.Atan2(okB, okA) * 180d / Math.PI);
        return new OklchColor(Math.Clamp(okL, 0d, 1d), c, h, Math.Clamp(alpha, 0d, 1d));
    }

    public Color ToColor()
    {
        var (r, g, b) = ToLinearSrgbGamutMapped(L, C, H);
        return Color.FromArgb(
            ToByte(Alpha),
            ToByte(LinearToSrgb(Math.Clamp(r, 0d, 1d))),
            ToByte(LinearToSrgb(Math.Clamp(g, 0d, 1d))),
            ToByte(LinearToSrgb(Math.Clamp(b, 0d, 1d))));
    }

    private static (double R, double G, double B) ToLinearSrgbGamutMapped(double l, double c, double h)
    {
        var direct = OklchToLinearSrgb(l, c, h);
        if (IsInGamut(direct))
        {
            return direct;
        }

        double low = 0d;
        double high = c;
        var best = OklchToLinearSrgb(l, 0d, h);
        for (var i = 0; i < 16; i++)
        {
            var mid = (low + high) * 0.5d;
            var candidate = OklchToLinearSrgb(l, mid, h);
            if (IsInGamut(candidate))
            {
                low = mid;
                best = candidate;
            }
            else
            {
                high = mid;
            }
        }

        return best;
    }

    private static (double R, double G, double B) OklchToLinearSrgb(double l, double c, double h)
    {
        var rad = h * Math.PI / 180d;
        var a = c * Math.Cos(rad);
        var b = c * Math.Sin(rad);

        var lRoot = l + 0.3963377774d * a + 0.2158037573d * b;
        var mRoot = l - 0.1055613458d * a - 0.0638541728d * b;
        var sRoot = l - 0.0894841775d * a - 1.2914855480d * b;

        var lc = lRoot * lRoot * lRoot;
        var mc = mRoot * mRoot * mRoot;
        var sc = sRoot * sRoot * sRoot;

        return (
            4.0767416621d * lc - 3.3077115913d * mc + 0.2309699292d * sc,
            -1.2684380046d * lc + 2.6097574011d * mc - 0.3413193965d * sc,
            -0.0041960863d * lc - 0.7034186147d * mc + 1.7076147010d * sc);
    }

    private static bool IsInGamut((double R, double G, double B) rgb) =>
        rgb.R is >= -1e-4d and <= 1.0001d
        && rgb.G is >= -1e-4d and <= 1.0001d
        && rgb.B is >= -1e-4d and <= 1.0001d;

    private static double SrgbToLinear(double x) =>
        x <= 0.04045d ? x / 12.92d : Math.Pow((x + 0.055d) / 1.055d, 2.4d);

    private static double LinearToSrgb(double x) =>
        x <= 0.0031308d ? x * 12.92d : 1.055d * Math.Pow(x, 1d / 2.4d) - 0.055d;

    private static double NormalizeHue(double hue)
    {
        var result = hue % 360d;
        return result < 0d ? result + 360d : result;
    }

    private static byte ToByte(double value) =>
        (byte)Math.Clamp(Math.Round(value * 255d), 0d, 255d);
}
