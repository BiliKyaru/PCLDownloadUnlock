using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Animation;
using PCLDownloadUnlock.UI.Controls;

namespace PCLDownloadUnlock.UI.Dialogs;

public abstract class MyMsgDialogBase : UserControl
{
    private const double EnterAngle = -4d;
    private const double EnterOffsetY = 40d;
    private const double ExitAngle = 6d;
    private const double ExitOffsetY = 20d;
    private const int EnterDuration = 300;
    private const int ExitDuration = 150;

    private readonly MyScrollViewer _bodyScroll;
    private readonly MyButton[] _buttons;
    private readonly RotateTransform _rotate = new(EnterAngle);
    private readonly TranslateTransform _translate = new(0d, EnterOffsetY);
    private readonly TaskCompletionSource<int> _resultSource = new();
    private bool _hasPlayedEnter;
    private bool _isExiting;

    protected MyMsgDialogBase(
        string title,
        string button1,
        string? button2 = null,
        string? button3 = null,
        bool isWarn = false)
    {
        Focusable = true;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;

        var titleBrushKey = isWarn ? "ColorBrushRedLight" : "ColorBrush2";
        var labTitle = new TextBlock
        {
            Text = title,
            FontSize = 17d,
            FontWeight = FontWeight.Bold,
            Margin = new Thickness(7d, -1d, 70d, 9d),
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.None,
            VerticalAlignment = VerticalAlignment.Top
        };
        labTitle.Bind(TextBlock.ForegroundProperty, labTitle.GetResourceObservable(titleBrushKey));

        var shapeLine = new Rectangle
        {
            Height = 2d,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        shapeLine.Bind(Shape.FillProperty, shapeLine.GetResourceObservable(titleBrushKey));

        _bodyScroll = new MyScrollViewer
        {
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Margin = new Thickness(0d, 0d, 0d, 17d),
            Padding = new Thickness(7d, 0d, 6d, 0d),
            MaxHeight = 260d
        };

        var panBtn = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(80d, 0d, 8d, 0d)
        };

        var labels = new[] { button1, button2, button3 };
        _buttons = new MyButton[3];
        for (var i = 0; i < 3; i++)
        {
            var number = i + 1;
            var button = new MyButton
            {
                Height = 31d,
                MinWidth = 76d,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12d, 0d, 0d, 0d),
                Padding = new Thickness(14d, 0d),
                Text = labels[i] ?? string.Empty,
                IsVisible = !string.IsNullOrEmpty(labels[i]),
                ColorType = i == 0
                    ? isWarn ? MyButton.ColorState.Red : MyButton.ColorState.Highlight
                    : MyButton.ColorState.Normal
            };
            button.Click += (_, _) => CloseWithResult(number);
            _buttons[i] = button;
            panBtn.Children.Add(button);
        }

        var main = new Grid
        {
            Margin = new Thickness(22d, 22d, 22d, 23d),
            VerticalAlignment = VerticalAlignment.Top,
            RowDefinitions = new RowDefinitions("Auto,2,13,*,Auto")
        };
        Grid.SetRow(labTitle, 0);
        Grid.SetRow(shapeLine, 1);
        Grid.SetRow(_bodyScroll, 3);
        Grid.SetRow(panBtn, 4);
        main.Children.Add(labTitle);
        main.Children.Add(shapeLine);
        main.Children.Add(_bodyScroll);
        main.Children.Add(panBtn);

        var card = new Border
        {
            CornerRadius = new CornerRadius(7d),
            BorderThickness = new Thickness(0d),
            BoxShadow = BoxShadows.Parse("0 2 20 0 #CC3C3C3C"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MaxWidth = 500d,
            Child = main
        };
        card.Bind(Border.BackgroundProperty, card.GetResourceObservable("ColorBrushBackground"));

        var root = new Grid
        {
            Margin = new Thickness(25d),
            MinWidth = 400d,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        root.Children.Add(card);
        Content = root;

        RenderTransformOrigin = new RelativePoint(0d, 0.5d, RelativeUnit.Relative);
        var group = new TransformGroup();
        group.Children.Add(_rotate);
        group.Children.Add(_translate);
        RenderTransform = group;
        Opacity = 0d;

        Loaded += OnDialogLoaded;
        AddHandler(KeyDownEvent, OnDialogKeyDown, RoutingStrategies.Tunnel);
    }

    public Task<int> ResultTask => _resultSource.Task;

    protected void SetBody(Control body) => _bodyScroll.Content = body;

    private void OnDialogLoaded(object? sender, RoutedEventArgs e)
    {
        Loaded -= OnDialogLoaded;
        PlayEnterAnimation();
        var focusTarget = _buttons[1].IsVisible ? _buttons[1] : _buttons[0];
        focusTarget.Focus();
    }

    private void OnDialogKeyDown(object? sender, KeyEventArgs e)
    {
        if (_isExiting)
        {
            return;
        }

        if (e.Key == Key.Escape)
        {
            CloseWithResult(_buttons[1].IsVisible ? 2 : 1);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            CloseWithResult(1);
            e.Handled = true;
        }
    }

    public void CloseWithResult(int buttonNumber)
    {
        if (_isExiting)
        {
            return;
        }

        PlayExitAnimation(() => _resultSource.TrySetResult(buttonNumber));
    }

    private void PlayEnterAnimation()
    {
        if (_hasPlayedEnter)
        {
            return;
        }

        _hasPlayedEnter = true;
        if (!ButtonAnimation.CanAnimate(this))
        {
            Opacity = 1d;
            _rotate.Angle = 0d;
            _translate.Y = 0d;
            return;
        }

        AnimationService.Run(
            [
                new OpacityAnimation(this, 1d, 120, delayMs: 60),
                new DoubleAnimation(delta => _translate.Y += delta, -_translate.Y, EnterDuration, delayMs: 60, ease: new BackEaseWithPowerOut(EasePower.Weak)),
                new DoubleAnimation(delta => _rotate.Angle += delta, -_rotate.Angle, EnterDuration, delayMs: 60, ease: new FluentEaseOut(EasePower.Weak))
            ],
            $"MyMsg Enter {GetHashCode()}");
    }

    private void PlayExitAnimation(Action completed)
    {
        if (_isExiting)
        {
            return;
        }

        _isExiting = true;
        if (!ButtonAnimation.CanAnimate(this))
        {
            Opacity = 0d;
            _translate.Y = ExitOffsetY;
            _rotate.Angle = ExitAngle;
            completed();
            return;
        }

        AnimationService.Run(
            [
                new OpacityAnimation(this, -Opacity, 80, delayMs: 20),
                new DoubleAnimation(delta => _translate.Y += delta, ExitOffsetY - _translate.Y, ExitDuration, ease: new FluentEaseOut()),
                new DoubleAnimation(delta => _rotate.Angle += delta, ExitAngle - _rotate.Angle, ExitDuration, ease: new FluentEaseIn(EasePower.Weak)),
                new ActionAnimation(completed, true)
            ],
            $"MyMsg Exit {GetHashCode()}");
    }
}
