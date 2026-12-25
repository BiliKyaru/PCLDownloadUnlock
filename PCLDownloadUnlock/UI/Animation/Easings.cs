namespace PCLDownloadUnlock.UI.Animation;

public interface IEasing
{
    double Ease(double progress);
}

public enum EasePower
{
    Weak = 2,
    Middle = 3,
    Strong = 4,
    ExtraStrong = 5
}

public sealed class LinearEasing : IEasing
{
    public static LinearEasing Instance { get; } = new();

    public double Ease(double progress) => Math.Clamp(progress, 0d, 1d);
}

public sealed class FluentEaseIn(EasePower power = EasePower.Middle) : IEasing
{
    public double Ease(double progress) => Math.Pow(Math.Clamp(progress, 0d, 1d), (double)power);
}

public sealed class FluentEaseOut(EasePower power = EasePower.Middle) : IEasing
{
    public double Ease(double progress) => 1d - Math.Pow(Math.Clamp(1d - progress, 0d, 1d), (double)power);
}

public sealed class BackEaseWithPowerOut(EasePower power = EasePower.Middle) : IEasing
{
    private readonly double _p = 3.0d - (double)power * 0.5d;

    public double Ease(double progress)
    {
        var t = Math.Clamp(progress, 0d, 1d);
        var inv = 1d - t;
        return 1d - Math.Pow(inv, _p) * Math.Cos(1.5d * Math.PI * t);
    }
}

public sealed class SmoothSpringEasing : IEasing
{
    public const double DefaultDamping = 0.69d;
    public const double DefaultAngularFrequency = 30d;
    public const double DefaultDurationSeconds = 0.26d;
    private const double SeriesThreshold = 1e-2d;

    private readonly double _damping;
    private readonly double _angularFrequency;
    private readonly double _durationSeconds;

    public SmoothSpringEasing(
        double damping = DefaultDamping,
        double angularFrequency = DefaultAngularFrequency,
        double durationSeconds = DefaultDurationSeconds)
    {
        if (!double.IsFinite(damping) || damping <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(damping));
        }

        if (!double.IsFinite(angularFrequency) || angularFrequency <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(angularFrequency));
        }

        if (!double.IsFinite(durationSeconds) || durationSeconds <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        }

        _damping = damping;
        _angularFrequency = angularFrequency;
        _durationSeconds = durationSeconds;
    }

    public double Ease(double progress)
    {
        var zeta = _damping;
        var omega = _angularFrequency;
        var duration = _durationSeconds;
        var x = omega * duration;

        if (double.IsFinite(x) && x < SeriesThreshold && Math.Abs(zeta * x) < SeriesThreshold)
        {
            var series = progress * progress * SeriesShape(zeta, x * progress) / SeriesShape(zeta, x);
            if (double.IsFinite(series))
            {
                return series;
            }
        }

        var total = EvaluateDisplacement(zeta, omega, duration);
        if (double.IsFinite(total) && total > 0d)
        {
            var normalized = EvaluateDisplacement(zeta, omega, progress * duration) / total;
            if (double.IsFinite(normalized))
            {
                return normalized;
            }
        }

        return zeta >= 1d ? progress : progress * progress;
    }

    private static double SeriesShape(double zeta, double x)
    {
        var zx = zeta * x;
        var x2 = x * x;
        var zx2 = zx * zx;
        var zx4 = zx2 * zx2;
        return 0.5d - zx / 3d + (4d * zx2 - x2) / 24d
            + zx * (x2 - 2d * zx2) / 30d
            + (x2 * x2 / 720d - zx2 * x2 / 60d + zx4 / 45d)
            + zx * x2 * x2 * (-1d / 840d + 2d * zx2 / 315d - 2d * zx4 / 315d);
    }

    private static double EvaluateDisplacement(double zeta, double omega, double seconds)
    {
        if (seconds <= 0d)
        {
            return 0d;
        }

        var x = omega * seconds;
        if (double.IsInfinity(x))
        {
            return 1d;
        }

        var zx = zeta * x;
        if (x < SeriesThreshold && Math.Abs(zx) < SeriesThreshold)
        {
            return x * x * SeriesShape(zeta, x);
        }

        if (zeta < 1d)
        {
            var decay = Math.Exp(-zx);
            if (decay == 0d)
            {
                return 1d;
            }

            var root = Math.Sqrt((1d - zeta) * (1d + zeta));
            var phase = x * root;
            if (!double.IsFinite(phase))
            {
                return 1d;
            }

            var value = 1d - decay * (Math.Cos(phase) + zeta * x / phase * Math.Sin(phase));
            return value is < 0d and > -1e-12d ? 0d : value;
        }

        if (zeta == 1d)
        {
            var decay = Math.Exp(-x);
            var value = 1d - decay * (1d + x);
            return value is < 0d and > -1e-12d ? 0d : value;
        }

        if (zx <= 1d)
        {
            var invZeta = 1d / zeta;
            var r0 = Math.Sqrt((1d - invZeta) * (1d + invZeta));
            var u = x * zeta * r0;
            var decay = Math.Exp(-zx);
            if (decay == 0d)
            {
                return 1d;
            }

            var sinhOverU = u < 1e-4d ? 1d + u * u * (1d / 6d + u * u / 120d) : Math.Sinh(u) / u;
            var value = 1d - decay * (Math.Cosh(u) + zx * sinhOverU);
            return value is < 0d and > -1e-12d ? 0d : value;
        }

        var inv = 1d / zeta;
        var r = Math.Sqrt((1d - inv) * (1d + inv));
        var c1 = 0.5d * (1d + r) / r;
        var c2 = 0.5d * inv * inv / ((1d + r) * r);
        var slowRate = omega * inv / (1d + r);
        var fastRate = omega * zeta * (1d + r);
        var over = c1 * OneMinusExp(slowRate * seconds) - c2 * OneMinusExp(fastRate * seconds);
        return over is < 0d and > -1e-12d ? 0d : over;
    }

    private static double OneMinusExp(double x)
    {
        if (x >= 745d)
        {
            return 1d;
        }

        if (x < 1e-5d)
        {
            return x * (1d - x * (0.5d - x / 6d));
        }

        return 1d - Math.Exp(-x);
    }
}
