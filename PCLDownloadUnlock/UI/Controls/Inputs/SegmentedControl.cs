using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Animation;
using PCLDownloadUnlock.UI.Theming;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace PCLDownloadUnlock.UI.Controls.Inputs;

public sealed record SegmentedOption(string Text, string Icon);

public sealed class SegmentedItem : Button
{
    private static int _uuidSeed;

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<SegmentedItem, string?>(nameof(Text));

    public static readonly StyledProperty<string?> SvgIconProperty =
        AvaloniaProperty.Register<SegmentedItem, string?>(nameof(SvgIcon));

    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<SegmentedItem, bool>(nameof(IsSelected));

    private readonly int _uuid = Interlocked.Increment(ref _uuidSeed);
    private ShapePath? _icon;
    private TextBlock? _label;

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

    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    private string TextKey => ButtonAnimation.Name("SegmentedItem Text", _uuid);
    private string IconKey => ButtonAnimation.Name("SegmentedItem Icon", _uuid);

    public SegmentedItem()
    {
        Focusable = false;
        Cursor = new Cursor(StandardCursorType.Hand);
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);
        Padding = new Thickness(0);
        UseLayoutRounding = true;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _icon = e.NameScope.Find<ShapePath>("PART_Icon");
        _label = e.NameScope.Find<TextBlock>("PART_Text");
        RefreshVisual(false);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeCoordinator.ColorModeChanged += OnColorModeChanged;
        RefreshVisual(false);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeCoordinator.ColorModeChanged -= OnColorModeChanged;
        AnimationService.Cancel(TextKey);
        AnimationService.Cancel(IconKey);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsSelectedProperty || change.Property == IsPointerOverProperty || change.Property == IsEnabledProperty)
        {
            RefreshVisual(true);
        }
        else if (change.Property == TextProperty || change.Property == SvgIconProperty)
        {
            RefreshVisual(false);
        }
    }

    private void OnColorModeChanged(bool dark, ColorTheme theme) => RefreshVisual(false);

    private void RefreshVisual(bool animate)
    {
        if (_icon is not null)
        {
            var hasIcon = !string.IsNullOrEmpty(SvgIcon);
            _icon.IsVisible = hasIcon;
            if (hasIcon)
            {
                _icon.Data = IconPaths.Parse(SvgIcon!);
            }
        }

        if (_label is not null)
        {
            _label.Text = Text;
        }

        var foregroundKey = IsSelected ? "ColorBrush1" : IsPointerOver ? "ColorBrush2" : "ColorBrush3";
        if (_label is not null)
        {
            ButtonAnimation.ApplyColor(_label, TextBlock.ForegroundProperty, foregroundKey, null, 120, animate, TextKey);
        }

        if (_icon is not null)
        {
            ButtonAnimation.ApplyColor(_icon, Avalonia.Controls.Shapes.Shape.StrokeProperty, foregroundKey, null, 120, animate, IconKey);
        }
    }
}

public sealed class SegmentedControl : UserControl
{
    private static int _uuidSeed;

    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<SegmentedControl, int>(nameof(SelectedIndex));

    public static readonly StyledProperty<IReadOnlyList<SegmentedOption>?> OptionsProperty =
        AvaloniaProperty.Register<SegmentedControl, IReadOnlyList<SegmentedOption>?>(nameof(Options));

    private readonly string _indicatorKey = $"SegmentedControl Indicator {Interlocked.Increment(ref _uuidSeed)}";
    private readonly Border _track;
    private readonly Border _indicator;
    private readonly TranslateTransform _indicatorTransform = new();
    private readonly UniformGrid _host;
    private readonly List<SegmentedItem> _items = [];
    private double _currentX;
    private double _currentWidth;
    private bool _hasPositioned;

    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public IReadOnlyList<SegmentedOption>? Options
    {
        get => GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value);
    }

    public SegmentedControl()
    {
        _host = new UniformGrid { Rows = 1 };
        _indicator = new Border
        {
            CornerRadius = new CornerRadius(5),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Stretch,
            IsHitTestVisible = false,
            RenderTransform = _indicatorTransform
        };
        _indicator.Bind(Border.BackgroundProperty, _indicator.GetResourceObservable("ColorBrushWhite"));

        var inner = new Grid();
        inner.Children.Add(_indicator);
        inner.Children.Add(_host);

        _track = new Border
        {
            Height = 28,
            Padding = new Thickness(2),
            CornerRadius = new CornerRadius(6),
            ClipToBounds = false,
            Child = inner
        };
        _track.Bind(Border.BackgroundProperty, _track.GetResourceObservable("ColorBrush8"));
        Content = _track;
        Focusable = true;

        Loaded += (_, _) => UpdateIndicator(false);
        _track.SizeChanged += (_, _) => UpdateIndicator(false);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeCoordinator.ColorModeChanged += OnColorModeChanged;
        UpdateGlow();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ThemeCoordinator.ColorModeChanged -= OnColorModeChanged;
        AnimationService.Cancel(_indicatorKey);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnColorModeChanged(bool dark, ColorTheme theme) => UpdateGlow();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OptionsProperty)
        {
            RebuildItems();
        }
        else if (change.Property == SelectedIndexProperty)
        {
            UpdateSelection(true);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_items.Count == 0)
        {
            base.OnKeyDown(e);
            return;
        }

        if (e.Key is Key.Left or Key.Up)
        {
            SelectedIndex = (SelectedIndex + _items.Count - 1) % _items.Count;
            e.Handled = true;
        }
        else if (e.Key is Key.Right or Key.Down)
        {
            SelectedIndex = (SelectedIndex + 1) % _items.Count;
            e.Handled = true;
        }
        else
        {
            base.OnKeyDown(e);
        }
    }

    private void RebuildItems()
    {
        _host.Children.Clear();
        _items.Clear();
        _hasPositioned = false;

        if (Options is null)
        {
            return;
        }

        for (var i = 0; i < Options.Count; i++)
        {
            var option = Options[i];
            var index = i;
            var item = new SegmentedItem
            {
                Text = option.Text,
                SvgIcon = option.Icon
            };
            item.Click += (_, _) => SelectedIndex = index;
            _items.Add(item);
            _host.Children.Add(item);
        }

        _host.Columns = Math.Max(1, _items.Count);
        UpdateSelection(false);
    }

    private void UpdateSelection(bool animate)
    {
        for (var i = 0; i < _items.Count; i++)
        {
            _items[i].IsSelected = i == SelectedIndex;
        }

        UpdateIndicator(animate);
    }

    private void UpdateIndicator(bool animate)
    {
        if (_items.Count == 0 || !IsLoaded)
        {
            return;
        }

        var index = Math.Clamp(SelectedIndex, 0, _items.Count - 1);
        var item = _items[index];
        var bounds = item.Bounds;
        if (bounds.Width <= 0d)
        {
            return;
        }

        if (!animate || !_hasPositioned || !AnimationService.IsEnabled)
        {
            AnimationService.Cancel(_indicatorKey);
            _hasPositioned = true;
            _currentX = bounds.X;
            _currentWidth = bounds.Width;
            _indicator.Width = bounds.Width;
            _indicatorTransform.X = bounds.X;
            return;
        }

        var fromX = _currentX;
        var fromWidth = _currentWidth;
        var ease = new FluentEaseOut(EasePower.Strong);
        AnimationService.Run(
            [
                new DoubleAnimation(
                    delta =>
                    {
                        _currentX += delta;
                        _indicatorTransform.X = _currentX;
                    },
                    bounds.X - fromX,
                    240,
                    ease: ease),
                new DoubleAnimation(
                    delta =>
                    {
                        _currentWidth += delta;
                        _indicator.Width = Math.Max(0d, _currentWidth);
                    },
                    bounds.Width - fromWidth,
                    240,
                    ease: ease)
            ],
            _indicatorKey);
    }

    private void UpdateGlow()
    {
        var accent = ButtonAnimation.ThemeColor(this, "ColorObject3") ?? Colors.DodgerBlue;
        _indicator.BoxShadow = new BoxShadows(new BoxShadow
        {
            Blur = 4d,
            Color = Color.FromArgb(0x77, accent.R, accent.G, accent.B)
        });
    }
}
