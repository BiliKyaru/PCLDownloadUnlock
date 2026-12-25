using System.Diagnostics;
using Avalonia;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace PCLDownloadUnlock.UI.Animation;

public interface IAnimation
{
    int DurationMs { get; }
    int DelayMs { get; }
    bool IsAfter { get; }
    void Start();
    void Apply(double progress);
    void Complete();
}

public static class AnimationService
{
    private sealed class Group
    {
        public required string Name { get; init; }
        public required List<IAnimation> Items { get; init; }
        public required long StartTimestamp { get; init; }
        public double[]? StartTimes { get; set; }
    }

    private static readonly Dictionary<string, Group> ActiveGroups = new(StringComparer.Ordinal);
    private static readonly List<string> FinishedKeys = [];
    private static DispatcherTimer? _timer;

    public static bool IsEnabled { get; set; } = true;

    public static bool IsRunning(string name) => ActiveGroups.ContainsKey(name);

    public static void Cancel(string name)
    {
        ActiveGroups.Remove(name);
        StopTimerIfIdle();
    }

    public static void Run(IAnimation animation, string name) => Run([animation], name);

    public static void Run(IReadOnlyList<IAnimation> animations, string name)
    {
        Cancel(name);
        if (animations.Count == 0)
        {
            return;
        }

        var items = new List<IAnimation>(animations);
        if (!IsEnabled)
        {
            foreach (var item in items)
            {
                item.Start();
                item.Complete();
            }

            return;
        }

        var startTimes = new double[items.Count];
        double maxEnd = 0d;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item.IsAfter)
            {
                startTimes[i] = maxEnd + item.DelayMs;
            }
            else
            {
                startTimes[i] = item.DelayMs;
                var end = startTimes[i] + item.DurationMs;
                if (end > maxEnd)
                {
                    maxEnd = end;
                }
            }

            if (startTimes[i] <= 0d)
            {
                item.Start();
            }
        }

        ActiveGroups[name] = new Group
        {
            Name = name,
            Items = items,
            StartTimestamp = Stopwatch.GetTimestamp(),
            StartTimes = startTimes
        };
        EnsureTimer();
    }

    private static void EnsureTimer()
    {
        if (_timer is null)
        {
            _timer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(8)
            };
            _timer.Tick += OnTick;
        }

        if (!_timer.IsEnabled)
        {
            _timer.Start();
        }
    }

    private static void StopTimerIfIdle()
    {
        if (ActiveGroups.Count == 0 && _timer is { IsEnabled: true })
        {
            _timer.Stop();
        }
    }

    private static void OnTick(object? sender, EventArgs e)
    {
        if (ActiveGroups.Count == 0)
        {
            StopTimerIfIdle();
            return;
        }

        FinishedKeys.Clear();
        var now = Stopwatch.GetTimestamp();
        var snapshot = ActiveGroups.ToArray();

        foreach (var (key, group) in snapshot)
        {
            if (!ActiveGroups.TryGetValue(key, out var current) || !ReferenceEquals(current, group))
            {
                continue;
            }

            var elapsedMs = Stopwatch.GetElapsedTime(group.StartTimestamp, now).TotalMilliseconds;
            var startTimes = group.StartTimes!;
            var allDone = true;

            for (var i = 0; i < group.Items.Count; i++)
            {
                var item = group.Items[i];
                var localElapsed = elapsedMs - startTimes[i];
                if (localElapsed < 0d)
                {
                    allDone = false;
                    continue;
                }

                if (item.DurationMs <= 0)
                {
                    item.Start();
                    item.Complete();
                    continue;
                }

                item.Start();
                var progress = Math.Clamp(localElapsed / item.DurationMs, 0d, 1d);
                if (progress < 1d)
                {
                    item.Apply(progress);
                    allDone = false;
                }
                else
                {
                    item.Complete();
                }
            }

            if (allDone && ActiveGroups.TryGetValue(key, out var stillCurrent) && ReferenceEquals(stillCurrent, group))
            {
                FinishedKeys.Add(key);
            }
        }

        foreach (var key in FinishedKeys)
        {
            ActiveGroups.Remove(key);
        }

        StopTimerIfIdle();
    }
}

public sealed class ActionAnimation(Action callback, bool isAfter = false, int delayMs = 0) : IAnimation
{
    private bool _executed;

    public int DurationMs => 0;
    public int DelayMs { get; } = delayMs;
    public bool IsAfter { get; } = isAfter;

    public void Start()
    {
    }

    public void Apply(double progress)
    {
    }

    public void Complete()
    {
        if (_executed)
        {
            return;
        }

        _executed = true;
        callback();
    }
}

public sealed class DoubleAnimation(
    Action<double> applyDelta,
    double totalDelta,
    int durationMs,
    int delayMs = 0,
    IEasing? ease = null) : IAnimation
{
    private readonly IEasing _ease = ease ?? LinearEasing.Instance;
    private double _applied;
    private bool _completed;

    public int DurationMs { get; } = Math.Max(0, durationMs);
    public int DelayMs { get; } = Math.Max(0, delayMs);
    public bool IsAfter => false;

    public void Start()
    {
    }

    public void Apply(double progress)
    {
        if (_completed)
        {
            return;
        }

        var next = totalDelta * _ease.Ease(progress);
        var delta = next - _applied;
        _applied = next;
        if (delta != 0d)
        {
            applyDelta(delta);
        }
    }

    public void Complete()
    {
        if (_completed)
        {
            return;
        }

        var remaining = totalDelta - _applied;
        _applied = totalDelta;
        _completed = true;
        if (remaining != 0d)
        {
            applyDelta(remaining);
        }
    }
}

public sealed class OpacityAnimation(
    Visual target,
    double delta,
    int durationMs,
    int delayMs = 0,
    IEasing? ease = null) : IAnimation
{
    private readonly IEasing _ease = ease ?? LinearEasing.Instance;
    private bool _started;
    private bool _completed;
    private double _startValue;

    public int DurationMs { get; } = Math.Max(0, durationMs);
    public int DelayMs { get; } = Math.Max(0, delayMs);
    public bool IsAfter => false;

    public void Start()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        _startValue = target.Opacity;
    }

    public void Apply(double progress)
    {
        if (_completed)
        {
            return;
        }

        target.Opacity = Math.Clamp(_startValue + delta * _ease.Ease(progress), 0d, 1d);
    }

    public void Complete()
    {
        if (_completed)
        {
            return;
        }

        _completed = true;
        target.Opacity = Math.Clamp(_startValue + delta, 0d, 1d);
    }
}

public sealed class ScaleTransformAnimation(
    Visual target,
    double delta,
    int durationMs,
    int delayMs = 0,
    IEasing? ease = null) : IAnimation
{
    private readonly IEasing _ease = ease ?? LinearEasing.Instance;
    private double _applied;
    private bool _completed;

    public int DurationMs { get; } = Math.Max(0, durationMs);
    public int DelayMs { get; } = Math.Max(0, delayMs);
    public bool IsAfter => false;

    public void Start() => EnsureScale(target);

    public void Apply(double progress)
    {
        if (_completed)
        {
            return;
        }

        var next = delta * _ease.Ease(progress);
        var step = next - _applied;
        _applied = next;
        if (step == 0d)
        {
            return;
        }

        var scale = EnsureScale(target);
        scale.ScaleX += step;
        scale.ScaleY += step;
    }

    public void Complete()
    {
        if (_completed)
        {
            return;
        }

        var remaining = delta - _applied;
        _applied = delta;
        _completed = true;
        if (remaining == 0d)
        {
            return;
        }

        var scale = EnsureScale(target);
        scale.ScaleX += remaining;
        scale.ScaleY += remaining;
    }

    private static ScaleTransform EnsureScale(Visual target)
    {
        target.RenderTransformOrigin = RelativePoint.Center;
        if (target.RenderTransform is ScaleTransform scale)
        {
            return scale;
        }

        scale = new ScaleTransform(1d, 1d);
        target.RenderTransform = scale;
        return scale;
    }
}

public sealed class TranslateXAnimation(
    Visual target,
    double delta,
    int durationMs,
    int delayMs = 0,
    IEasing? ease = null) : IAnimation
{
    private readonly IEasing _ease = ease ?? LinearEasing.Instance;
    private double _applied;
    private bool _completed;

    public int DurationMs { get; } = Math.Max(0, durationMs);
    public int DelayMs { get; } = Math.Max(0, delayMs);
    public bool IsAfter => false;

    public void Start() => EnsureTranslate(target);

    public void Apply(double progress)
    {
        if (_completed)
        {
            return;
        }

        var next = delta * _ease.Ease(progress);
        var step = next - _applied;
        _applied = next;
        if (step != 0d)
        {
            EnsureTranslate(target).X += step;
        }
    }

    public void Complete()
    {
        if (_completed)
        {
            return;
        }

        var remaining = delta - _applied;
        _applied = delta;
        _completed = true;
        if (remaining != 0d)
        {
            EnsureTranslate(target).X += remaining;
        }
    }

    internal static TranslateTransform EnsureTranslate(Visual target)
    {
        if (target.RenderTransform is TranslateTransform translate)
        {
            return translate;
        }

        translate = new TranslateTransform();
        target.RenderTransform = translate;
        return translate;
    }
}

public sealed class TranslateYAnimation(
    Visual target,
    double delta,
    int durationMs,
    int delayMs = 0,
    IEasing? ease = null) : IAnimation
{
    private readonly IEasing _ease = ease ?? LinearEasing.Instance;
    private double _applied;
    private bool _completed;

    public int DurationMs { get; } = Math.Max(0, durationMs);
    public int DelayMs { get; } = Math.Max(0, delayMs);
    public bool IsAfter => false;

    public void Start() => TranslateXAnimation.EnsureTranslate(target);

    public void Apply(double progress)
    {
        if (_completed)
        {
            return;
        }

        var next = delta * _ease.Ease(progress);
        var step = next - _applied;
        _applied = next;
        if (step != 0d)
        {
            TranslateXAnimation.EnsureTranslate(target).Y += step;
        }
    }

    public void Complete()
    {
        if (_completed)
        {
            return;
        }

        var remaining = delta - _applied;
        _applied = delta;
        _completed = true;
        if (remaining != 0d)
        {
            TranslateXAnimation.EnsureTranslate(target).Y += remaining;
        }
    }
}

public sealed class RotateTransformAnimation(
    Visual target,
    double delta,
    int durationMs,
    int delayMs = 0,
    IEasing? ease = null) : IAnimation
{
    private readonly IEasing _ease = ease ?? LinearEasing.Instance;
    private double _applied;
    private bool _completed;

    public int DurationMs { get; } = Math.Max(0, durationMs);
    public int DelayMs { get; } = Math.Max(0, delayMs);
    public bool IsAfter => false;

    public void Start() => EnsureRotate(target);

    public void Apply(double progress)
    {
        if (_completed)
        {
            return;
        }

        var next = delta * _ease.Ease(progress);
        var step = next - _applied;
        _applied = next;
        if (step != 0d)
        {
            EnsureRotate(target).Angle += step;
        }
    }

    public void Complete()
    {
        if (_completed)
        {
            return;
        }

        var remaining = delta - _applied;
        _applied = delta;
        _completed = true;
        if (remaining != 0d)
        {
            EnsureRotate(target).Angle += remaining;
        }
    }

    private static RotateTransform EnsureRotate(Visual target)
    {
        target.RenderTransformOrigin = RelativePoint.Center;
        if (target.RenderTransform is RotateTransform rotate)
        {
            return rotate;
        }

        rotate = new RotateTransform();
        target.RenderTransform = rotate;
        return rotate;
    }
}

public sealed class ColorAnimation(
    AvaloniaObject target,
    AvaloniaProperty property,
    Color targetColor,
    int durationMs,
    int delayMs = 0,
    IEasing? ease = null) : IAnimation
{
    private readonly IEasing _ease = ease ?? LinearEasing.Instance;
    private bool _started;
    private bool _completed;
    private Color _startColor;

    public int DurationMs { get; } = Math.Max(0, durationMs);
    public int DelayMs { get; } = Math.Max(0, delayMs);
    public bool IsAfter => false;

    public void Start()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        _startColor = target.GetValue(property) switch
        {
            ISolidColorBrush brush => brush.Color,
            Color color => color,
            _ => Color.FromArgb(0, targetColor.R, targetColor.G, targetColor.B)
        };
    }

    public void Apply(double progress)
    {
        if (_completed)
        {
            return;
        }

        var k = _ease.Ease(progress);
        target.SetValue(property, new SolidColorBrush(Color.FromArgb(
            LerpByte(_startColor.A, targetColor.A, k),
            LerpByte(_startColor.R, targetColor.R, k),
            LerpByte(_startColor.G, targetColor.G, k),
            LerpByte(_startColor.B, targetColor.B, k))));
    }

    public void Complete()
    {
        if (_completed)
        {
            return;
        }

        _completed = true;
        target.SetValue(property, new SolidColorBrush(targetColor));
    }

    private static byte LerpByte(byte from, byte to, double t) =>
        (byte)Math.Clamp(Math.Round(from + (to - from) * t), 0d, 255d);
}

public sealed class HeightAnimation(
    Layoutable target,
    double delta,
    int durationMs,
    int delayMs = 0,
    IEasing? ease = null) : IAnimation
{
    private readonly IEasing _ease = ease ?? LinearEasing.Instance;
    private double _startHeight;
    private bool _started;
    private bool _completed;

    public int DurationMs { get; } = Math.Max(0, durationMs);
    public int DelayMs { get; } = Math.Max(0, delayMs);
    public bool IsAfter => false;

    public void Start()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        _startHeight = double.IsNaN(target.Height) ? target.Bounds.Height : target.Height;
    }

    public void Apply(double progress)
    {
        if (_completed)
        {
            return;
        }

        target.Height = Math.Max(0d, _startHeight + delta * _ease.Ease(progress));
    }

    public void Complete()
    {
        if (_completed)
        {
            return;
        }

        _completed = true;
        target.Height = Math.Max(0d, _startHeight + delta);
    }
}
