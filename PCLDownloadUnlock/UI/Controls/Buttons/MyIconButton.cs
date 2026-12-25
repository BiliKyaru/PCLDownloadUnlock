using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Animation;
using PCLDownloadUnlock.UI.Theming;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace PCLDownloadUnlock.UI.Controls;

public sealed class MyIconButton : Button
{
    public enum Themes
    {
        Color,
        White,
        Black,
        Red
    }

    private const int AnimationColorIn = 120;
    private const int AnimationColorOut = 150;
    private static int _uuidSeed;

    public static readonly StyledProperty<string?> SvgIconProperty =
        AvaloniaProperty.Register<MyIconButton, string?>(nameof(SvgIcon));

    public static readonly StyledProperty<Themes> ThemeStyleProperty =
        AvaloniaProperty.Register<MyIconButton, Themes>(nameof(ThemeStyle), Themes.White);

    private readonly int _uuid = Interlocked.Increment(ref _uuidSeed);
    private Border? _panBack;
    private ShapePath? _icon;
    private bool _isMouseDown;

    public string? SvgIcon
    {
        get => GetValue(SvgIconProperty);
        set => SetValue(SvgIconProperty, value);
    }

    public Themes ThemeStyle
    {
        get => GetValue(ThemeStyleProperty);
        set => SetValue(ThemeStyleProperty, value);
    }

    private string ScaleKey => ButtonAnimation.Name("MyIconButton Scale", _uuid);
    private string StrokeKey => ButtonAnimation.Name("MyIconButton Stroke", _uuid);
    private string BackgroundKey => ButtonAnimation.Name("MyIconButton Background", _uuid);

    public MyIconButton()
    {
        Width = 28;
        Height = 28;
        Padding = new Thickness(0);
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);
        Focusable = true;
        Cursor = new Cursor(StandardCursorType.Hand);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _panBack = e.NameScope.Find<Border>("PanBack");
        _icon = e.NameScope.Find<ShapePath>("Icon");
        ApplyIcon();
        RefreshAnim(false);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeCoordinator.ColorModeChanged += OnColorModeChanged;
        RefreshAnim(false);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeCoordinator.ColorModeChanged -= OnColorModeChanged;
        AnimationService.Cancel(ScaleKey);
        AnimationService.Cancel(StrokeKey);
        AnimationService.Cancel(BackgroundKey);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnColorModeChanged(bool dark, ColorTheme theme) => RefreshAnim(true, 300);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SvgIconProperty)
        {
            ApplyIcon();
        }
        else if (change.Property == ThemeStyleProperty || change.Property == IsPointerOverProperty || change.Property == IsEnabledProperty)
        {
            RefreshAnim(true);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || !IsEffectivelyEnabled || _panBack is null)
        {
            return;
        }

        _isMouseDown = true;
        if (ButtonAnimation.CanAnimate(this))
        {
            AnimationService.Run(
                new ScaleTransformAnimation(
                    _panBack,
                    0.8d - ButtonAnimation.CurrentScale(_panBack),
                    150,
                    ease: new FluentEaseOut(EasePower.Strong)),
                ScaleKey);
        }
        else
        {
            ButtonAnimation.SetScale(_panBack, 0.8d);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        var wasDown = _isMouseDown;
        _isMouseDown = false;
        if (wasDown && _panBack is not null)
        {
            if (ButtonAnimation.CanAnimate(this))
            {
                AnimationService.Run(
                    [
                        new ScaleTransformAnimation(
                            _panBack,
                            1.05d - ButtonAnimation.CurrentScale(_panBack),
                            250,
                            ease: new BackEaseWithPowerOut(EasePower.Weak)),
                        new ScaleTransformAnimation(
                            _panBack,
                            -0.05d,
                            250,
                            delayMs: 250,
                            ease: new FluentEaseOut(EasePower.Strong))
                    ],
                    ScaleKey);
            }
            else
            {
                ButtonAnimation.SetScale(_panBack, 1d);
            }

            ButtonAnimation.AnimateSpin(_icon, ButtonAnimation.Name("MyIconButton Spin", _uuid), SvgIcon);
            RefreshAnim(true);
        }

        base.OnPointerReleased(e);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _isMouseDown = false;
        if (_panBack is not null)
        {
            ButtonAnimation.AnimateScale(_panBack, 1d, 250, ScaleKey, ease: new FluentEaseOut());
        }

        RefreshAnim(true);
    }

    private void ApplyIcon()
    {
        if (_icon is null || string.IsNullOrEmpty(SvgIcon))
        {
            return;
        }

        _icon.Data = IconPaths.Parse(SvgIcon);
    }

    private void RefreshAnim(bool animate, int? overrideTime = null)
    {
        if (_panBack is null || _icon is null)
        {
            return;
        }

        var time = overrideTime ?? (IsPointerOver ? AnimationColorIn : AnimationColorOut);
        var hoverBg = ThemeStyle == Themes.White && IsEffectivelyEnabled && IsPointerOver
            ? Color.FromArgb(50, 255, 255, 255)
            : Color.FromArgb(0, 255, 255, 255);
        ButtonAnimation.ApplyColor(_panBack, Border.BackgroundProperty, string.Empty, hoverBg, time, animate, BackgroundKey);

        var (key, literal) = ThemeStyle switch
        {
            Themes.White => (string.Empty, (Color?)Color.FromRgb(234, 242, 254)),
            Themes.Black => (string.Empty, ThemeCoordinator.IsDarkMode
                ? Color.FromArgb((byte)(IsPointerOver ? 230 : 160), 255, 255, 255)
                : Color.FromArgb((byte)(IsPointerOver ? 230 : 160), 0, 0, 0)),
            Themes.Red => IsPointerOver
                ? ("ColorBrushRedLight", (Color?)null)
                : ("ColorBrushRedLight", AlphaThemeColor("ColorBrushRedLight", 160)),
            _ => IsPointerOver
                ? ("ColorBrush2", (Color?)null)
                : ("ColorBrush4", (Color?)null)
        };
        ButtonAnimation.ApplyColor(_icon, Shape.StrokeProperty, key, literal, time, animate, StrokeKey);
    }

    private Color? AlphaThemeColor(string key, byte alpha)
    {
        return ButtonAnimation.ThemeColor(this, key) is { } color
            ? Color.FromArgb(alpha, color.R, color.G, color.B)
            : null;
    }
}
