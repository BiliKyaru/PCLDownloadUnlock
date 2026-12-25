using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Animation;
using PCLDownloadUnlock.UI.Theming;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace PCLDownloadUnlock.UI.Controls;

public sealed class MyButton : Button
{
    public enum ColorState
    {
        Normal,
        Highlight,
        Red
    }

    private const int AnimationColorIn = 100;
    private const int AnimationColorOut = 200;
    private static int _uuidSeed;

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<MyButton, string?>(nameof(Text));

    public static readonly StyledProperty<ColorState> ColorTypeProperty =
        AvaloniaProperty.Register<MyButton, ColorState>(nameof(ColorType));

    public static readonly StyledProperty<string?> GlyphProperty =
        AvaloniaProperty.Register<MyButton, string?>(nameof(Glyph));

    private readonly int _uuid = Interlocked.Increment(ref _uuidSeed);
    private Border? _panFore;
    private TextBlock? _label;
    private ShapePath? _glyph;
    private bool _isMouseDown;

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public ColorState ColorType
    {
        get => GetValue(ColorTypeProperty);
        set => SetValue(ColorTypeProperty, value);
    }

    public string? Glyph
    {
        get => GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    private string ScaleKey => ButtonAnimation.Name("MyButton Scale", _uuid);
    private string BackgroundKey => ButtonAnimation.Name("MyButton Background", _uuid);
    private string BorderKey => ButtonAnimation.Name("MyButton Border", _uuid);

    public MyButton()
    {
        Focusable = true;
        Cursor = new Cursor(StandardCursorType.Hand);
        UseLayoutRounding = true;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _panFore = e.NameScope.Find<Border>("PanFore");
        _label = e.NameScope.Find<TextBlock>("LabText");
        _glyph = e.NameScope.Find<ShapePath>("GlyphIcon");
        RefreshColor(false);
        RefreshGlyph();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeCoordinator.ColorModeChanged += OnColorModeChanged;
        RefreshColor(false);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeCoordinator.ColorModeChanged -= OnColorModeChanged;
        AnimationService.Cancel(BackgroundKey);
        AnimationService.Cancel(BorderKey);
        AnimationService.Cancel(ScaleKey);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnColorModeChanged(bool dark, ColorTheme theme) => RefreshColor(true, 300);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ColorTypeProperty || change.Property == IsPointerOverProperty)
        {
            RefreshColor(true);
        }
        else if (change.Property == IsEnabledProperty)
        {
            RefreshColor(false);
        }
        else if (change.Property == GlyphProperty)
        {
            RefreshGlyph();
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || !IsEffectivelyEnabled || _panFore is null)
        {
            return;
        }

        _isMouseDown = true;
        RefreshColor(true);
        if (ButtonAnimation.CanAnimate(this))
        {
            AnimationService.Run(
                [
                    new ScaleTransformAnimation(
                        _panFore,
                        0.955d - ButtonAnimation.CurrentScale(_panFore),
                        80,
                        ease: new FluentEaseOut(EasePower.ExtraStrong)),
                    new ScaleTransformAnimation(
                        _panFore,
                        -0.01d,
                        700,
                        ease: new FluentEaseOut())
                ],
                ScaleKey);
        }
        else
        {
            ButtonAnimation.SetScale(_panFore, 0.955d);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        var wasDown = _isMouseDown;
        _isMouseDown = false;
        if (wasDown && _panFore is not null)
        {
            ButtonAnimation.AnimateScale(_panFore, 1d, 300, ScaleKey, 10, new FluentEaseOut());
            RefreshColor(true);
            ButtonAnimation.AnimateSpin(_glyph, ButtonAnimation.Name("MyButton Spin", _uuid), Glyph);
        }

        base.OnPointerReleased(e);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (_panFore is null)
        {
            return;
        }

        _isMouseDown = false;
        ButtonAnimation.AnimateScale(_panFore, 1d, 800, ScaleKey, ease: new FluentEaseOut(EasePower.Strong));
        RefreshColor(true);
    }

    private void RefreshColor(bool animate, int? overrideTime = null)
    {
        if (_panFore is null || _label is null)
        {
            return;
        }

        var (background, border) = GetColorKeys();
        var time = overrideTime ?? (IsPointerOver ? AnimationColorIn : AnimationColorOut);
        var bgTime = overrideTime ?? (_isMouseDown ? 30 : time);

        ButtonAnimation.ApplyColor(_panFore, Border.BackgroundProperty, background, null, bgTime, animate, BackgroundKey);
        ButtonAnimation.ApplyColor(_panFore, Border.BorderBrushProperty, border, null, time, animate, BorderKey);
    }

    private (string Background, string Border) GetColorKeys()
    {
        if (!IsEffectivelyEnabled)
        {
            return ("ColorBrushHalfWhite", "ColorBrushGray4");
        }

        return ColorType switch
        {
            ColorState.Red => (
                IsPointerOver ? "ColorBrushRedBack" : "ColorBrushHalfWhite",
                IsPointerOver ? "ColorBrushRedLight" : "ColorBrushRedDark"),
            ColorState.Highlight => (
                IsPointerOver ? "ColorBrush7" : "ColorBrushHalfWhite",
                IsPointerOver ? "ColorBrush3" : "ColorBrush2"),
            _ => (
                IsPointerOver ? "ColorBrush7" : "ColorBrushHalfWhite",
                IsPointerOver ? "ColorBrush3" : "ColorBrush1")
        };
    }

    private void RefreshGlyph()
    {
        if (_glyph is null)
        {
            return;
        }

        var hasGlyph = !string.IsNullOrEmpty(Glyph);
        _glyph.IsVisible = hasGlyph;
        if (hasGlyph)
        {
            _glyph.Data = IconPaths.Parse(Glyph!);
        }
    }
}
