using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Localization;

namespace PCLDownloadUnlock.UI.Controls.Inputs;

public sealed class ThemeColorPicker : UserControl
{
    public static readonly StyledProperty<Color> ColorProperty =
        AvaloniaProperty.Register<ThemeColorPicker, Color>(nameof(Color), Color.FromRgb(255, 99, 71),
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<int> HueSpreadProperty =
        AvaloniaProperty.Register<ThemeColorPicker, int>(nameof(HueSpread), defaultBindingMode: BindingMode.TwoWay);

    private enum Format
    {
        Hsv,
        Rgb,
        Hex
    }

    private enum DragKind
    {
        None,
        SaturationValue,
        Hue,
        Spread
    }

    private readonly ComboBox _formatBox;
    private readonly Grid _hsvFields;
    private readonly Grid _hexFields;
    private readonly TextBlock[] _fieldLabels = new TextBlock[3];
    private readonly TextBox[] _fieldBoxes = new TextBox[3];
    private readonly TextBox _hexBox;
    private readonly TextBlock _error;
    private readonly Border _svHost;
    private readonly Border _svHueLayer;
    private readonly Canvas _svOverlay;
    private readonly Grid _svCursor;
    private readonly Border _hueHost;
    private readonly Canvas _hueOverlay;
    private readonly Border _hueCursor;
    private readonly Border _gradientHost;
    private readonly Border _gradientLayer;
    private readonly Canvas _gradientOverlay;
    private readonly Border _gradientCursor;

    private Format _format = Format.Hsv;
    private double _hue;
    private double _saturation = 1d;
    private double _value = 1d;
    private bool _isUpdating;
    private DragKind _drag;
    private Control? _dragHost;

    public Color Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    public int HueSpread
    {
        get => GetValue(HueSpreadProperty);
        set => SetValue(HueSpreadProperty, value);
    }

    public event EventHandler<int>? HueSpreadPicked;
    public event EventHandler<Color>? ColorChanged;

    public ThemeColorPicker()
    {
        Focusable = false;

        _formatBox = new ComboBox
        {
            Width = 76,
            Height = 28,
            MinHeight = 0,
            Padding = new Thickness(8, 0, 24, 0),
            ItemsSource = new[] { "HSV", "RGB", "HEX" },
            SelectedIndex = 0,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _formatBox.SelectionChanged += (_, _) => OnFormatChanged();

        _hsvFields = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,8,Auto,*,8,Auto,*"),
            VerticalAlignment = VerticalAlignment.Top
        };
        for (var i = 0; i < 3; i++)
        {
            var label = new TextBlock
            {
                FontSize = 11,
                Foreground = Resolve("ColorBrushGray3"),
                Margin = new Thickness(0, 7, 6, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            var box = new TextBox
            {
                MinHeight = 28,
                Height = 28,
                MinWidth = 0,
                MaxLength = 6,
                Padding = new Thickness(2, 0),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            Grid.SetColumn(label, i * 3);
            Grid.SetColumn(box, i * 3 + 1);
            box.LostFocus += (_, _) => CommitFields(false);
            box.KeyDown += (_, e) =>
            {
                if (e.Key != Key.Enter) return;
                CommitFields(true);
                e.Handled = true;
            };
            _fieldLabels[i] = label;
            _fieldBoxes[i] = box;
            _hsvFields.Children.Add(label);
            _hsvFields.Children.Add(box);
        }

        _hexBox = new TextBox
        {
            MinHeight = 28,
            Height = 28,
            MaxLength = 9,
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        _hexBox.LostFocus += (_, _) => CommitFields(false);
        _hexBox.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            CommitFields(true);
            e.Handled = true;
        };
        var hash = new Border
        {
            Width = 28,
            Height = 28,
            Margin = new Thickness(0, 0, 4, 0),
            CornerRadius = new CornerRadius(3),
            VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock
            {
                Text = "#",
                FontWeight = FontWeight.Bold,
                Foreground = Resolve("ColorBrushGray3"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        hash.Bind(Border.BackgroundProperty, hash.GetResourceObservable("ColorBrush8"));
        _hexFields = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            VerticalAlignment = VerticalAlignment.Top,
            IsVisible = false
        };
        Grid.SetColumn(_hexBox, 1);
        _hexFields.Children.Add(hash);
        _hexFields.Children.Add(_hexBox);

        var fieldsHost = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        Grid.SetColumn(_hsvFields, 1);
        Grid.SetColumn(_hexFields, 1);
        fieldsHost.Children.Add(_hsvFields);
        fieldsHost.Children.Add(_hexFields);

        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,8,*"), VerticalAlignment = VerticalAlignment.Top };
        header.Children.Add(_formatBox);
        Grid.SetColumn(fieldsHost, 2);
        header.Children.Add(fieldsHost);

        _svHueLayer = new Border { CornerRadius = new CornerRadius(3) };
        var svDark = new Border
        {
            CornerRadius = new CornerRadius(3),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                GradientStops =
                [
                    new GradientStop(Color.FromArgb(0, 0, 0, 0), 0),
                    new GradientStop(Colors.Black, 1)
                ]
            }
        };
        _svCursor = new Grid { Width = 14, Height = 14 };
        _svCursor.Children.Add(new Avalonia.Controls.Shapes.Ellipse
        {
            Stroke = new SolidColorBrush(Color.FromArgb(102, 0, 0, 0)),
            StrokeThickness = 3,
            IsHitTestVisible = false
        });
        _svCursor.Children.Add(new Avalonia.Controls.Shapes.Ellipse
        {
            Stroke = Brushes.White,
            StrokeThickness = 2,
            IsHitTestVisible = false
        });
        _svOverlay = new Canvas { IsHitTestVisible = false };
        _svOverlay.Children.Add(_svCursor);
        var svGrid = new Grid();
        svGrid.Children.Add(_svHueLayer);
        svGrid.Children.Add(svDark);
        svGrid.Children.Add(_svOverlay);
        _svHost = new Border
        {
            Height = 150,
            BorderBrush = Resolve("ColorBrushGray5"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            ClipToBounds = true,
            Cursor = new Cursor(StandardCursorType.Cross),
            Child = svGrid
        };
        _svHost.Bind(Border.BorderBrushProperty, _svHost.GetResourceObservable("ColorBrushGray5"));
        AttachDrag(_svHost, DragKind.SaturationValue);

        _hueCursor = new Border
        {
            Width = 10,
            Height = 20,
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromArgb(102, 0, 0, 0)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(2),
            IsHitTestVisible = false
        };
        _hueOverlay = new Canvas { IsHitTestVisible = false };
        _hueOverlay.Children.Add(_hueCursor);
        _hueHost = new Border
        {
            Height = 20,
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(5),
            ClipToBounds = true,
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = new Grid
            {
                Children =
                {
                    new Border
                    {
                        CornerRadius = new CornerRadius(5),
                        Background = new LinearGradientBrush
                        {
                            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                            GradientStops =
                            [
                                new GradientStop(Color.FromRgb(255, 0, 0), 0d),
                                new GradientStop(Color.FromRgb(255, 255, 0), 1d / 6d),
                                new GradientStop(Color.FromRgb(0, 255, 0), 2d / 6d),
                                new GradientStop(Color.FromRgb(0, 255, 255), 3d / 6d),
                                new GradientStop(Color.FromRgb(0, 0, 255), 4d / 6d),
                                new GradientStop(Color.FromRgb(255, 0, 255), 5d / 6d),
                                new GradientStop(Color.FromRgb(255, 0, 0), 1d)
                            ]
                        }
                    },
                    _hueOverlay
                }
            }
        };
        AttachDrag(_hueHost, DragKind.Hue);

        _gradientLayer = new Border { CornerRadius = new CornerRadius(5) };
        _gradientCursor = new Border
        {
            Width = 10,
            Height = 20,
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromArgb(102, 0, 0, 0)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(2),
            IsHitTestVisible = false
        };
        _gradientOverlay = new Canvas { IsHitTestVisible = false };
        _gradientOverlay.Children.Add(_gradientCursor);
        _gradientHost = new Border
        {
            Height = 20,
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(5),
            ClipToBounds = true,
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = new Grid
            {
                Children =
                {
                    _gradientLayer,
                    new Border
                    {
                        Width = 1,
                        Height = 20,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Background = new SolidColorBrush(Color.FromArgb(102, 0, 0, 0)),
                        IsHitTestVisible = false
                    },
                    _gradientOverlay
                }
            }
        };
        AttachDrag(_gradientHost, DragKind.Spread);

        _error = new TextBlock
        {
            FontSize = 11.5,
            Foreground = Resolve("ColorBrushRedDark"),
            IsVisible = false,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.None,
            Margin = new Thickness(0, 6, 0, 0)
        };

        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,10,Auto,8,Auto,8,Auto,Auto")
        };
        root.Children.Add(header);
        var svWrap = new Border
        {
            BorderBrush = Resolve("ColorBrushGray5"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            ClipToBounds = true,
            Child = _svHost,
            Height = 152
        };
        Grid.SetRow(svWrap, 2);
        root.Children.Add(svWrap);
        var hueWrap = new Border
        {
            Height = 22,
            BorderBrush = Resolve("ColorBrushGray5"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            ClipToBounds = true,
            Child = _hueHost
        };
        Grid.SetRow(hueWrap, 4);
        root.Children.Add(hueWrap);
        var gradientWrap = new Border
        {
            Height = 22,
            BorderBrush = Resolve("ColorBrushGray5"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            ClipToBounds = true,
            Child = _gradientHost
        };
        Grid.SetRow(gradientWrap, 6);
        root.Children.Add(gradientWrap);
        Grid.SetRow(_error, 7);
        root.Children.Add(_error);
        Content = root;

        SyncFromColor(Color, false);
        UpdateFormatLabels();
        UpdateVisuals();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ColorProperty)
        {
            if (_isUpdating) return;
            SyncFromColor(Color, true);
            UpdateVisuals();
        }
        else if (change.Property == HueSpreadProperty)
        {
            UpdateVisuals();
        }
    }

    private void AttachDrag(Border host, DragKind kind)
    {
        host.PointerPressed += (_, e) =>
        {
            var point = e.GetCurrentPoint(host);
            if (!point.Properties.IsLeftButtonPressed) return;
            _drag = kind;
            _dragHost = host;
            e.Pointer.Capture(host);
            UpdateFromDrag(point.Position);
            e.Handled = true;
        };
        host.PointerMoved += (_, e) =>
        {
            if (_drag != kind || _dragHost != host) return;
            var point = e.GetCurrentPoint(host);
            if (!point.Properties.IsLeftButtonPressed) return;
            UpdateFromDrag(point.Position);
            e.Handled = true;
        };
        host.PointerReleased += (_, e) =>
        {
            if (_drag != kind || _dragHost != host) return;
            UpdateFromDrag(e.GetPosition(host));
            _drag = DragKind.None;
            _dragHost = null;
            e.Pointer.Capture(null);
            e.Handled = true;
        };
        host.PointerCaptureLost += (_, _) =>
        {
            if (_dragHost == host)
            {
                _drag = DragKind.None;
                _dragHost = null;
            }
        };
    }

    private void UpdateFromDrag(Point position)
    {
        if (_drag == DragKind.None || _dragHost is null) return;
        var width = _dragHost.Bounds.Width;
        var height = _dragHost.Bounds.Height;
        if (width <= 0d || height <= 0d) return;
        var x = Math.Clamp(position.X / width, 0d, 1d);
        var y = Math.Clamp(position.Y / height, 0d, 1d);
        switch (_drag)
        {
            case DragKind.SaturationValue:
                _saturation = x;
                _value = 1d - y;
                EmitColor();
                UpdateVisuals();
                break;
            case DragKind.Hue:
                _hue = x * 360d;
                if (_hue >= 360d) _hue = 359.999d;
                EmitColor();
                UpdateVisuals();
                break;
            case DragKind.Spread:
                var spread = Math.Clamp((int)Math.Round(x * 180d - 90d, MidpointRounding.AwayFromZero), -90, 90);
                _isUpdating = true;
                try
                {
                    SetCurrentValue(HueSpreadProperty, spread);
                }
                finally
                {
                    _isUpdating = false;
                }
                UpdateVisuals();
                HueSpreadPicked?.Invoke(this, spread);
                break;
        }
    }

    private void EmitColor()
    {
        var (r, g, b) = HsvToRgb(_hue, _saturation, _value);
        var color = Color.FromArgb(Color.A, r, g, b);
        _isUpdating = true;
        try
        {
            SetCurrentValue(ColorProperty, color);
        }
        finally
        {
            _isUpdating = false;
        }
        ColorChanged?.Invoke(this, color);
    }

    private void SyncFromColor(Color color, bool external)
    {
        var (h, s, v) = RgbToHsv(color.R, color.G, color.B);
        if (s > 0d || !external)
        {
            _hue = h;
        }
        _saturation = s;
        _value = v;
    }

    private void UpdateVisuals()
    {
        if (_svHost is null) return;
        var hueColor = HsvToRgb(_hue, 1d, 1d);
        _svHueLayer.Background = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            [
                new GradientStop(Color.FromRgb(255, 255, 255), 0d),
                new GradientStop(Color.FromRgb(hueColor.R, hueColor.G, hueColor.B), 1d)
            ]
        };

        var svWidth = _svHost.Bounds.Width > 0d ? _svHost.Bounds.Width : 500d;
        var svHeight = _svHost.Bounds.Height > 0d ? _svHost.Bounds.Height : 150d;
        Canvas.SetLeft(_svCursor, _saturation * svWidth - 7d);
        Canvas.SetTop(_svCursor, (1d - _value) * svHeight - 7d);

        var hueWidth = _hueHost.Bounds.Width > 0d ? _hueHost.Bounds.Width : 500d;
        Canvas.SetLeft(_hueCursor, _hue / 360d * hueWidth - 5d);
        Canvas.SetTop(_hueCursor, 0d);

        var spread = Math.Clamp(HueSpread, -90, 90);
        var left = HsvToRgb(NormalizeHue(_hue - spread), _saturation, _value);
        var mid = HsvToRgb(_hue, _saturation, _value);
        var right = HsvToRgb(NormalizeHue(_hue + spread), _saturation, _value);
        _gradientLayer.Background = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            [
                new GradientStop(Color.FromRgb(left.R, left.G, left.B), 0d),
                new GradientStop(Color.FromRgb(mid.R, mid.G, mid.B), 0.5d),
                new GradientStop(Color.FromRgb(right.R, right.G, right.B), 1d)
            ]
        };
        var gradientWidth = _gradientHost.Bounds.Width > 0d ? _gradientHost.Bounds.Width : 500d;
        Canvas.SetLeft(_gradientCursor, (spread + 90d) / 180d * gradientWidth - 5d);
        Canvas.SetTop(_gradientCursor, 0d);

        UpdateFieldTexts();
    }

    private void OnFormatChanged()
    {
        var index = _formatBox.SelectedIndex;
        _format = index == 1 ? Format.Rgb : index == 2 ? Format.Hex : Format.Hsv;
        _error.IsVisible = false;
        UpdateFormatLabels();
        UpdateFieldTexts();
    }

    private void UpdateFormatLabels()
    {
        var hex = _format == Format.Hex;
        _hsvFields.IsVisible = !hex;
        _hexFields.IsVisible = hex;
        var labels = _format == Format.Rgb ? new[] { "R", "G", "B" } : new[] { "H", "S", "V" };
        for (var i = 0; i < 3; i++)
        {
            _fieldLabels[i].Text = labels[i];
        }
    }

    private void UpdateFieldTexts()
    {
        if (_fieldBoxes[0] is null) return;
        switch (_format)
        {
            case Format.Hsv:
                _fieldBoxes[0].Text = ((int)Math.Round(_hue, MidpointRounding.AwayFromZero) % 360).ToString(CultureInfo.InvariantCulture);
                _fieldBoxes[1].Text = ((int)Math.Round(_saturation * 100d)).ToString(CultureInfo.InvariantCulture);
                _fieldBoxes[2].Text = ((int)Math.Round(_value * 100d)).ToString(CultureInfo.InvariantCulture);
                break;
            case Format.Rgb:
                var (r, g, b) = HsvToRgb(_hue, _saturation, _value);
                _fieldBoxes[0].Text = r.ToString(CultureInfo.InvariantCulture);
                _fieldBoxes[1].Text = g.ToString(CultureInfo.InvariantCulture);
                _fieldBoxes[2].Text = b.ToString(CultureInfo.InvariantCulture);
                break;
            default:
                _hexBox.Text = $"#{Color.R:X2}{Color.G:X2}{Color.B:X2}";
                break;
        }
    }

    private void CommitFields(bool fromEnter)
    {
        if (_format == Format.Hex)
        {
            var text = (_hexBox.Text ?? string.Empty).Trim();
            if (text.StartsWith('#')) text = text[1..];
            if ((text.Length != 6 && text.Length != 8) || !uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var packed))
            {
                RejectInput(fromEnter, _hexBox);
                return;
            }

            var color = text.Length == 6
                ? Color.FromRgb((byte)(packed >> 16), (byte)(packed >> 8), (byte)packed)
                : Color.FromArgb((byte)(packed >> 24), (byte)(packed >> 16), (byte)(packed >> 8), (byte)packed);
            _error.IsVisible = false;
            var (h, s, v) = RgbToHsv(color.R, color.G, color.B);
            if (s > 0d) _hue = h;
            _saturation = s;
            _value = v;
            _isUpdating = true;
            try
            {
                SetCurrentValue(ColorProperty, color);
            }
            finally
            {
                _isUpdating = false;
            }
            ColorChanged?.Invoke(this, color);
            UpdateVisuals();
            return;
        }

        if (!int.TryParse(_fieldBoxes[0].Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var a)
            || !int.TryParse(_fieldBoxes[1].Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var b)
            || !int.TryParse(_fieldBoxes[2].Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var c))
        {
            RejectInput(fromEnter, _fieldBoxes[0]);
            return;
        }

        if (_format == Format.Hsv)
        {
            if (a < 0 || a > 360 || b < 0 || b > 100 || c < 0 || c > 100)
            {
                RejectInput(fromEnter, _fieldBoxes[0]);
                return;
            }
            _error.IsVisible = false;
            _hue = a >= 360 ? 0d : a;
            _saturation = b / 100d;
            _value = c / 100d;
            EmitColor();
            UpdateVisuals();
        }
        else
        {
            if (a < 0 || a > 255 || b < 0 || b > 255 || c < 0 || c > 255)
            {
                RejectInput(fromEnter, _fieldBoxes[0]);
                return;
            }
            _error.IsVisible = false;
            var (h, s, v) = RgbToHsv((byte)a, (byte)b, (byte)c);
            if (s > 0d) _hue = h;
            _saturation = s;
            _value = v;
            EmitColor();
            UpdateVisuals();
        }
    }

    private void RejectInput(bool fromEnter, TextBox source)
    {
        _error.Text = Lang.Text("Setup.Theme.Custom.InvalidColor");
        _error.IsVisible = true;
        if (!fromEnter) UpdateFieldTexts();
        else source.Focus();
    }

    private static IBrush? Resolve(string key) =>
        Application.Current?.TryFindResource(key, out var value) == true ? value as IBrush : null;

    private static double NormalizeHue(double hue)
    {
        var result = hue % 360d;
        return result < 0d ? result + 360d : result;
    }

    private static (byte R, byte G, byte B) HsvToRgb(double hue, double saturation, double value)
    {
        hue = NormalizeHue(hue);
        saturation = Math.Clamp(saturation, 0d, 1d);
        value = Math.Clamp(value, 0d, 1d);
        var chroma = value * saturation;
        var sector = hue / 60d;
        var x = chroma * (1d - Math.Abs(sector % 2d - 1d));
        double r = 0d, g = 0d, b = 0d;
        if (sector < 1d) { r = chroma; g = x; }
        else if (sector < 2d) { r = x; g = chroma; }
        else if (sector < 3d) { g = chroma; b = x; }
        else if (sector < 4d) { g = x; b = chroma; }
        else if (sector < 5d) { r = x; b = chroma; }
        else { r = chroma; b = x; }
        var m = value - chroma;
        return ((byte)Math.Round((r + m) * 255d), (byte)Math.Round((g + m) * 255d), (byte)Math.Round((b + m) * 255d));
    }

    private static (double H, double S, double V) RgbToHsv(byte red, byte green, byte blue)
    {
        double r = red / 255d, g = green / 255d, b = blue / 255d;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var delta = max - min;
        double hue = 0d;
        if (delta > 0d)
        {
            if (max == r) hue = 60d * ((g - b) / delta % 6d);
            else if (max == g) hue = 60d * ((b - r) / delta + 2d);
            else hue = 60d * ((r - g) / delta + 4d);
        }
        hue = NormalizeHue(hue);
        var saturation = max <= 0d ? 0d : delta / max;
        return (hue, saturation, max);
    }
}
