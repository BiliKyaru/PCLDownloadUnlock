using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Animation;
using PCLDownloadUnlock.UI.Theming;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace PCLDownloadUnlock.UI.Controls;

public sealed class MyRadioButton : Button
{
    public enum ColorState
    {
        White,
        Highlight
    }

    private static int _uuidSeed;

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<MyRadioButton, string?>(nameof(Text));

    public static readonly StyledProperty<string?> SvgIconProperty =
        AvaloniaProperty.Register<MyRadioButton, string?>(nameof(SvgIcon));

    public static readonly StyledProperty<bool> CheckedProperty =
        AvaloniaProperty.Register<MyRadioButton, bool>(nameof(Checked));

    public static readonly StyledProperty<ColorState> ColorTypeProperty =
        AvaloniaProperty.Register<MyRadioButton, ColorState>(nameof(ColorType), ColorState.White);

    private readonly int _uuid = Interlocked.Increment(ref _uuidSeed);
    private Border? _panBack;
    private ShapePath? _icon;
    private TextBlock? _label;
    private bool _isMouseDown;

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string? SvgIcon
    {
        get => GetValue(SvgIconProperty);
        set => SetValue(SvgIconProperty, value);
    }

    public bool Checked
    {
        get => GetValue(CheckedProperty);
        set => SetValue(CheckedProperty, value);
    }

    public ColorState ColorType
    {
        get => GetValue(ColorTypeProperty);
        set => SetValue(ColorTypeProperty, value);
    }

    private string BgKey => ButtonAnimation.Name("MyRadioButton Bg", _uuid);
    private string FgKey => ButtonAnimation.Name("MyRadioButton Fg", _uuid);
    private string IconKey => ButtonAnimation.Name("MyRadioButton Icon", _uuid);

    public MyRadioButton()
    {
        Focusable = true;
        Cursor = new Cursor(StandardCursorType.Hand);
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _panBack = e.NameScope.Find<Border>("PanBackElement");
        _icon = e.NameScope.Find<ShapePath>("ShapeIconElement");
        _label = e.NameScope.Find<TextBlock>("LabTextElement");
        ApplyIcon();
        RefreshColor(false);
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
        AnimationService.Cancel(BgKey);
        AnimationService.Cancel(FgKey);
        AnimationService.Cancel(IconKey);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnColorModeChanged(bool dark, ColorTheme theme) => RefreshColor(false);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SvgIconProperty)
        {
            ApplyIcon();
        }
        else if (change.Property == CheckedProperty || change.Property == IsPointerOverProperty || change.Property == ColorTypeProperty || change.Property == IsEnabledProperty)
        {
            RefreshColor(true);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _isMouseDown = true;
        RefreshColor(true);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        _isMouseDown = false;
        RefreshColor(true);
        base.OnPointerReleased(e);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _isMouseDown = false;
        RefreshColor(true);
    }

    private void ApplyIcon()
    {
        if (_icon is null)
        {
            return;
        }

        var hasIcon = !string.IsNullOrEmpty(SvgIcon);
        _icon.IsVisible = hasIcon;
        if (hasIcon)
        {
            _icon.Data = IconPaths.Parse(SvgIcon!);
        }
    }

    private void RefreshColor(bool animate)
    {
        if (_panBack is null || _label is null)
        {
            return;
        }

        var time = _isMouseDown ? 60 : Checked ? 120 : IsPointerOver ? 90 : 150;
        var hoverBg = !Checked && ColorType == ColorState.White && IsPointerOver
            ? Color.FromArgb(_isMouseDown ? (byte)70 : (byte)45, 255, 255, 255)
            : Color.FromArgb(0, 255, 255, 255);
        ButtonAnimation.ApplyColor(_panBack, Border.BackgroundProperty, string.Empty, hoverBg, time, animate, BgKey);

        var (fgKey, literal) = ColorType == ColorState.White
            ? Checked
                ? ("ColorBrush3", (Color?)null)
                : (string.Empty, (Color?)Colors.White)
            : Checked
                ? ("ColorBrush1", (Color?)null)
                : ("ColorBrush3", (Color?)null);

        ButtonAnimation.ApplyColor(_label, TextBlock.ForegroundProperty, fgKey, literal, time, animate, FgKey);
        if (_icon is not null)
        {
            ButtonAnimation.ApplyColor(_icon, Avalonia.Controls.Shapes.Shape.StrokeProperty, fgKey, literal, time, animate, IconKey);
        }
    }
}
