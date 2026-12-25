using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Animation;
using PCLDownloadUnlock.UI.Theming;

namespace PCLDownloadUnlock.UI.Controls;

public sealed class MyTextButton : Button
{
    private static int _uuidSeed;

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<MyTextButton, string?>(nameof(Text));

    public static readonly StyledProperty<bool> IsSecondaryProperty =
        AvaloniaProperty.Register<MyTextButton, bool>(nameof(IsSecondary));

    private readonly int _uuid = Interlocked.Increment(ref _uuidSeed);
    private TextBlock? _label;
    private bool _isMouseDown;

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public bool IsSecondary
    {
        get => GetValue(IsSecondaryProperty);
        set => SetValue(IsSecondaryProperty, value);
    }

    private string ColorKey => ButtonAnimation.Name("MyTextButton Color", _uuid);
    private string TextKey => ButtonAnimation.Name("MyTextButton Text", _uuid);

    public MyTextButton()
    {
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);
        Padding = new Thickness(6, 3);
        FontSize = 12;
        Cursor = new Cursor(StandardCursorType.Hand);
        Focusable = true;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _label = e.NameScope.Find<TextBlock>("LabText");
        if (_label is not null)
        {
            _label.Text = Text;
        }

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
        AnimationService.Cancel(ColorKey);
        AnimationService.Cancel(TextKey);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnColorModeChanged(bool dark, ColorTheme theme) => RefreshColor(false);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty)
        {
            UpdateText(change.NewValue as string ?? string.Empty);
        }
        else if (change.Property == IsPointerOverProperty || change.Property == IsSecondaryProperty)
        {
            RefreshColor(true);
        }
        else if (change.Property == IsEnabledProperty)
        {
            RefreshColor(false);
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

    private void UpdateText(string text)
    {
        if (_label is null)
        {
            return;
        }

        if (!ButtonAnimation.CanAnimate(this))
        {
            _label.Text = text;
            _label.Opacity = 1d;
            return;
        }

        AnimationService.Run(
            [
                new OpacityAnimation(_label, -_label.Opacity, 50),
                new ActionAnimation(() => _label.Text = text, true),
                new OpacityAnimation(_label, 1d, 170, delayMs: 50)
            ],
            TextKey);
    }

    private void RefreshColor(bool animate)
    {
        if (_label is null)
        {
            return;
        }

        var normalKey = IsSecondary ? "ColorBrushGray2" : "ColorBrush3";
        var (key, time) = !IsEffectivelyEnabled
            ? (normalKey, 200)
            : _isMouseDown
                ? ("ColorBrush4", 30)
                : IsPointerOver
                    ? ("ColorBrush2", 100)
                    : (normalKey, 200);

        ButtonAnimation.ApplyColor(_label, TextBlock.ForegroundProperty, key, null, time, animate, ColorKey);
    }
}
