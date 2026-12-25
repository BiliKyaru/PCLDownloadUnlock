using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Animation;

namespace PCLDownloadUnlock.UI.Controls;

public sealed class RadioButtonSelectionIndicator
{
    private static int _uuidSeed;
    private readonly Panel _buttons;
    private readonly Border _indicator;
    private readonly Visual _coordinateHost;
    private readonly TranslateTransform _transform = new();
    private readonly string _animationKey = $"RadioButton Indicator {Interlocked.Increment(ref _uuidSeed)}";
    private MyRadioButton? _target;
    private Rect _bounds;
    private double _currentX;
    private double _currentWidth;

    public RadioButtonSelectionIndicator(Panel buttons, Border indicator, Visual coordinateHost)
    {
        _buttons = buttons;
        _indicator = indicator;
        _coordinateHost = coordinateHost;
        _indicator.HorizontalAlignment = HorizontalAlignment.Left;
        _indicator.VerticalAlignment = VerticalAlignment.Center;
        _indicator.RenderTransform = _transform;
        _indicator.IsVisible = false;
        _buttons.Loaded += (_, _) => Update();
        _buttons.LayoutUpdated += (_, _) => Update();
        _buttons.Unloaded += (_, _) => Reset();
    }

    public void Update()
    {
        var target = _buttons.Children.OfType<MyRadioButton>()
            .FirstOrDefault(button => button.Checked && button.IsVisible);
        if (target is null)
        {
            Reset();
            return;
        }

        if (target.Bounds.Width <= 0d || target.TranslatePoint(default, _coordinateHost) is not { } point)
        {
            return;
        }

        var bounds = new Rect(point, target.Bounds.Size);
        if (_target == target && _bounds == bounds)
        {
            return;
        }

        var animate = _target is not null && _target != target && AnimationService.IsEnabled;
        _target = target;
        _bounds = bounds;
        _indicator.Height = bounds.Height;
        _indicator.IsVisible = true;

        if (!animate)
        {
            AnimationService.Cancel(_animationKey);
            _currentX = bounds.X;
            _currentWidth = bounds.Width;
            _transform.X = bounds.X;
            _indicator.Width = bounds.Width;
            return;
        }

        var fromX = _currentX;
        var fromWidth = _currentWidth > 0d ? _currentWidth : bounds.Width;
        var ease = new FluentEaseOut(EasePower.Strong);
        AnimationService.Run(
            [
                new DoubleAnimation(
                    delta =>
                    {
                        _currentX += delta;
                        _transform.X = _currentX;
                    },
                    bounds.X - fromX,
                    260,
                    ease: ease),
                new DoubleAnimation(
                    delta =>
                    {
                        _currentWidth += delta;
                        _indicator.Width = Math.Max(0d, _currentWidth);
                    },
                    bounds.Width - fromWidth,
                    260,
                    ease: ease)
            ],
            _animationKey);
    }

    private void Reset()
    {
        AnimationService.Cancel(_animationKey);
        _indicator.IsVisible = false;
        _target = null;
        _bounds = default;
    }
}
