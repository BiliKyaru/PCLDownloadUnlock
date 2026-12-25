using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Animation;
using PCLDownloadUnlock.UI.Theming;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace PCLDownloadUnlock.UI.Controls;

public sealed class MyCard : ContentControl
{
    private const double SwappedHeight = 40d;
    private const int TitleColorTime = 90;
    private const int ShadowColorTime = 90;
    private const double SwapSpringAngularFrequency = 24d;
    private const double SwapSpringDurationSeconds = 0.32d;
    private const int SwapSpringDurationMs = 320;
    private static int _uuidSeed;

    private static readonly SmoothSpringEasing ExpandSpring =
        new(0.73d, SwapSpringAngularFrequency, SwapSpringDurationSeconds);

    private static readonly SmoothSpringEasing CollapseSpring =
        new(0.78d, SwapSpringAngularFrequency, SwapSpringDurationSeconds);

    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<MyCard, string>(nameof(Title), string.Empty);

    public static readonly StyledProperty<bool> CanSwapProperty =
        AvaloniaProperty.Register<MyCard, bool>(nameof(CanSwap));

    public static readonly StyledProperty<bool> IsSwappedProperty =
        AvaloniaProperty.Register<MyCard, bool>(nameof(IsSwapped));

    private readonly int _uuid = Interlocked.Increment(ref _uuidSeed);
    private Grid? _header;
    private Border? _body;
    private Border? _toggle;
    private Border? _surface;
    private TextBlock? _titleBlock;
    private ShapePath? _arrow;
    private bool _isHeightAnimating;

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public bool CanSwap
    {
        get => GetValue(CanSwapProperty);
        set => SetValue(CanSwapProperty, value);
    }

    public bool IsSwapped
    {
        get => GetValue(IsSwappedProperty);
        set => SetValue(IsSwappedProperty, value);
    }

    private string TitleColorKey => ButtonAnimation.Name("MyCard Title", _uuid);
    private string HeightKey => ButtonAnimation.Name("MyCard Height", _uuid);
    private string ArrowKey => ButtonAnimation.Name("MyCard Arrow", _uuid);
    private string ShadowKey => ButtonAnimation.Name("MyCard Shadow", _uuid);

    public MyCard()
    {
        Focusable = false;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_header is not null)
        {
            _header.PointerPressed -= OnHeaderPressed;
        }

        _header = e.NameScope.Find<Grid>("CardHeader");
        _body = e.NameScope.Find<Border>("Body");
        _toggle = e.NameScope.Find<Border>("ToggleHost");
        _surface = e.NameScope.Find<Border>("CardSurface");
        _titleBlock = e.NameScope.Find<TextBlock>("CardTitle");
        _arrow = e.NameScope.Find<ShapePath>("SwapArrow");

        if (_header is not null)
        {
            _header.PointerPressed += OnHeaderPressed;
            _header.Cursor = CanSwap ? new Cursor(StandardCursorType.Hand) : Cursor.Default;
        }

        ApplyVisualState(false);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeCoordinator.ColorModeChanged += OnColorModeChanged;
        RefreshHoverVisual(false);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeCoordinator.ColorModeChanged -= OnColorModeChanged;
        AnimationService.Cancel(TitleColorKey);
        AnimationService.Cancel(HeightKey);
        AnimationService.Cancel(ArrowKey);
        AnimationService.Cancel(ShadowKey);
        _isHeightAnimating = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnColorModeChanged(bool dark, ColorTheme theme) => RefreshHoverVisual(false);

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        RefreshHoverVisual(true);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        RefreshHoverVisual(true);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == CanSwapProperty)
        {
            if (_header is not null)
            {
                _header.Cursor = CanSwap ? new Cursor(StandardCursorType.Hand) : Cursor.Default;
            }

            if (_toggle is not null)
            {
                _toggle.IsVisible = CanSwap;
            }
        }
        else if (change.Property == IsSwappedProperty)
        {
            ApplyVisualState(true);
        }
    }

    private void OnHeaderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!CanSwap || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        IsSwapped = !IsSwapped;
        e.Handled = true;
    }

    private void RefreshHoverVisual(bool animate)
    {
        var hovered = IsPointerOver;
        if (_titleBlock is not null)
        {
            var key = hovered ? "ColorBrush2" : "ColorBrush1";
            ButtonAnimation.ApplyColor(_titleBlock, TextBlock.ForegroundProperty, key, null, TitleColorTime, animate, TitleColorKey);
        }

        if (_surface is null)
        {
            return;
        }

        var targetAlpha = hovered ? 0.14d : 0.07d;
        var accent = ButtonAnimation.ThemeColor(this, "ColorObject3") ?? Colors.Black;
        var shadowColor = hovered ? accent : Colors.Black;
        if (!animate || !ButtonAnimation.CanAnimate(this))
        {
            AnimationService.Cancel(ShadowKey);
            _surface.BoxShadow = CreateShadow(shadowColor, targetAlpha);
            return;
        }

        var startAlpha = _surface.BoxShadow.Count > 0 ? _surface.BoxShadow[0].Color.A / 255d : 0.07d;
        var currentAlpha = startAlpha;
        AnimationService.Run(
            new DoubleAnimation(
                delta =>
                {
                    currentAlpha = Math.Clamp(currentAlpha + delta, 0d, 1d);
                    _surface.BoxShadow = CreateShadow(shadowColor, currentAlpha);
                },
                targetAlpha - startAlpha,
                ShadowColorTime,
                ease: new FluentEaseOut()),
            ShadowKey);
    }

    private static BoxShadows CreateShadow(Color baseColor, double opacity)
    {
        var alpha = (byte)Math.Clamp(Math.Round(opacity * 255d), 0d, 255d);
        return new BoxShadows(new BoxShadow
        {
            Blur = 4d,
            Color = Color.FromArgb(alpha, baseColor.R, baseColor.G, baseColor.B)
        });
    }

    private void ApplyVisualState(bool animate)
    {
        if (_toggle is not null)
        {
            _toggle.IsVisible = CanSwap;
        }

        if (_body is null || _surface is null)
        {
            return;
        }

        var targetAngle = IsSwapped ? 0d : 180d;
        if (_arrow is not null)
        {
            _arrow.RenderTransformOrigin = RelativePoint.Center;
            if (_arrow.RenderTransform is not RotateTransform rotate)
            {
                rotate = new RotateTransform(targetAngle);
                _arrow.RenderTransform = rotate;
            }
            else if (animate && ButtonAnimation.CanAnimate(this))
            {
                AnimationService.Run(
                    new RotateTransformAnimation(_arrow, targetAngle - rotate.Angle, 260, ease: new FluentEaseOut(EasePower.Strong)),
                    ArrowKey);
            }
            else
            {
                AnimationService.Cancel(ArrowKey);
                rotate.Angle = targetAngle;
            }
        }

        if (!animate || !ButtonAnimation.CanAnimate(this))
        {
            AnimationService.Cancel(HeightKey);
            _isHeightAnimating = false;
            _body.IsVisible = !IsSwapped;
            _surface.Height = IsSwapped ? SwappedHeight : double.NaN;
            return;
        }

        if (IsSwapped)
        {
            var startHeight = _surface.Bounds.Height;
            if (startHeight <= SwappedHeight + 1d)
            {
                _body.IsVisible = false;
                _surface.Height = SwappedHeight;
                return;
            }

            _isHeightAnimating = true;
            _surface.Height = startHeight;
            AnimationService.Run(
                [
                    new HeightAnimation(_surface, SwappedHeight - startHeight, SwapSpringDurationMs, ease: CollapseSpring),
                    new ActionAnimation(() =>
                    {
                        _isHeightAnimating = false;
                        if (IsSwapped)
                        {
                            _body.IsVisible = false;
                            _surface.Height = SwappedHeight;
                        }
                    }, true)
                ],
                HeightKey);
        }
        else
        {
            var startHeight = _isHeightAnimating ? _surface.Height : SwappedHeight;
            _body.IsVisible = true;
            _surface.Height = double.NaN;
            Measure(new Size(Bounds.Width > 0 ? Bounds.Width : double.PositiveInfinity, double.PositiveInfinity));
            var bodyHeight = _body.DesiredSize.Height;
            var targetHeight = Math.Max(SwappedHeight, SwappedHeight + bodyHeight);
            _surface.Height = startHeight;
            _isHeightAnimating = true;
            AnimationService.Run(
                [
                    new HeightAnimation(_surface, targetHeight - startHeight, SwapSpringDurationMs, ease: ExpandSpring),
                    new ActionAnimation(() =>
                    {
                        _isHeightAnimating = false;
                        if (!IsSwapped)
                        {
                            _surface.Height = double.NaN;
                        }
                    }, true)
                ],
                HeightKey);
        }
    }
}
