using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using PCLDownloadUnlock.UI.Animation;

namespace PCLDownloadUnlock.UI.Controls;

public sealed class MyScrollViewer : ScrollViewer
{
    private const double WheelScrollStep = 120d;
    private const int WheelAnimationMs = 280;
    private static int _uuidSeed;

    private readonly string _wheelKey = $"MyScrollViewer Wheel {Interlocked.Increment(ref _uuidSeed)}";
    private double _targetOffsetY;

    public MyScrollViewer()
    {
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        AllowAutoHide = false;
        BringIntoViewOnFocusChange = false;
        AddHandler(PointerWheelChangedEvent, OnPreviewPointerWheel, RoutingStrategies.Tunnel);
        ScrollChanged += OnScrollChanged;
    }

    private double MaxOffsetY => Math.Max(0d, Extent.Height - Viewport.Height);

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (!AnimationService.IsRunning(_wheelKey))
        {
            _targetOffsetY = Offset.Y;
        }
    }

    private void OnPreviewPointerWheel(object? sender, PointerWheelEventArgs e)
    {
        if (MaxOffsetY <= 0d || Math.Abs(e.Delta.Y) < 0.0001d)
        {
            return;
        }

        var baseOffset = AnimationService.IsRunning(_wheelKey) ? _targetOffsetY : Offset.Y;
        var nextOffset = Math.Clamp(baseOffset - e.Delta.Y * WheelScrollStep, 0d, MaxOffsetY);
        var delta = nextOffset - Offset.Y;
        if (Math.Abs(delta) < 0.5d)
        {
            return;
        }

        _targetOffsetY = nextOffset;
        e.Handled = true;

        if (!AnimationService.IsEnabled)
        {
            AnimationService.Cancel(_wheelKey);
            Offset = new Vector(Offset.X, nextOffset);
            return;
        }

        var current = Offset.Y;
        AnimationService.Run(
            new DoubleAnimation(
                step =>
                {
                    current = Math.Clamp(current + step, 0d, MaxOffsetY);
                    Offset = new Vector(Offset.X, current);
                },
                delta,
                WheelAnimationMs,
                ease: new FluentEaseOut(EasePower.Strong)),
            _wheelKey);
    }
}
