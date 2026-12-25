using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using PCLDownloadUnlock.UI.Animation;
using PCLDownloadUnlock.UI.Controls;
using PCLDownloadUnlock.UI.Dialogs;
using PCLDownloadUnlock.UI.Localization;
using PCLDownloadUnlock.UI.Theming;
using PCLDownloadUnlock.ViewModels;
using PCLDownloadUnlock.Views.Pages;
using PCLDownloadUnlock.Views.Shell;

namespace PCLDownloadUnlock.Views;

public partial class MainWindow : Window, IDesktopUi
{
    private readonly PageMain _pageMain;
    private readonly PageLanguage _pageLanguage;
    private readonly PageAbout _pageAbout;
    private readonly Dictionary<MainPage, MyPageRight> _pages;
    private readonly SemaphoreSlim _dialogGate = new(1, 1);
    private readonly Dictionary<WindowEdge, Cursor> _resizeCursors = [];
    private MainPage _current = MainPage.Main;
    private bool _closeConfirmed;
    private Cursor _defaultCursor = Cursor.Default;

    private MainWindowViewModel Model => (MainWindowViewModel)DataContext!;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
        Icon = new WindowIcon(AssetLoader.Open(new Uri($"avares://PCLDownloadUnlock/Assets/Images/{IconFileName()}")));
        ThemeCoordinator.Install(Application.Current!);

        _pageMain = new PageMain();
        _pageLanguage = new PageLanguage();
        _pageAbout = new PageAbout();
        _pages = new Dictionary<MainPage, MyPageRight>
        {
            [MainPage.Main] = _pageMain,
            [MainPage.Language] = _pageLanguage,
            [MainPage.About] = _pageAbout
        };

        var mainVm = new PageMainViewModel(this);
        _pageMain.InitializeViewModel(mainVm);
        mainVm.PropertyChanged += OnMainPropertyChanged;
        mainVm.SetTarget(AppSettings.Current.LastPath ?? AutoDetect());
        PageHost.Content = _pageMain;

        TitleBar.TabSelected += Navigate;
        TitleBar.MinimizeRequested += () => WindowState = WindowState.Minimized;
        TitleBar.CloseRequested += Close;
        TitleBar.SetActivePage(MainPage.Main);

        Opened += (_, _) =>
        {
            _defaultCursor = Cursor ?? Cursor.Default;
            _pageMain.ViewModel.Info(Lang.Text("Main.Log.Ready"));
            _pageMain.ViewModel.IsInitialized = true;
            _pageMain.PlayEnterAnimation();
        };

        AddHandler(PointerPressedEvent, OnResizePointerPressed, RoutingStrategies.Tunnel);
        PointerMoved += OnResizePointerMoved;
        AddHandler(DragDrop.DragEnterEvent, OnDrag);
        AddHandler(DragDrop.DragOverEvent, OnDrag);
        AddHandler(DragDrop.DropEvent, OnDrop);
        DragDrop.SetAllowDrop(this, true);
        AddHandler(KeyDownEvent, OnWindowKeyDown);
        Closing += OnClosing;
        LocalizationSource.Instance.LanguageChanged += OnLanguageChanged;
    }

    public void Navigate(MainPage page)
    {
        if (_current == page || !_pageMain.ViewModel.CanContinue)
        {
            return;
        }

        _current = page;
        var view = _pages[page];
        PageHost.Content = view;
        TitleBar.SetActivePage(page);
        Dispatcher.UIThread.Post(view.PlayEnterAnimation, DispatcherPriority.Render);
    }

    private void OnLanguageChanged() => Title = Model.WindowTitle;

    private static string IconFileName() => OperatingSystem.IsWindows() ? "app.ico" : "app.png";

    private void OnMainPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var vm = _pageMain.ViewModel;
            TitleBar.SetTabsEnabled(vm.CanContinue);
            Cursor = vm.IsBusy ? new Cursor(StandardCursorType.Wait) : _defaultCursor;
        });
    }

    private async Task<bool> ShowDialogAsync(string title, string message, bool showCancel, bool isWarn)
    {
        if (!IsVisible)
        {
            return false;
        }

        await _dialogGate.WaitAsync();
        try
        {
            var dialog = new MyMsgText(
                title,
                message,
                showCancel ? Lang.Text("Common.Action.Confirm") : Lang.Text("Common.Action.GotIt"),
                showCancel ? Lang.Text("Common.Action.Cancel") : null,
                isWarn: isWarn);

            PanDialogHost.Children.Clear();
            PanDialogHost.Children.Add(dialog);
            PanDialogLayer.IsVisible = true;
            AnimationService.Run(new OpacityAnimation(PanDialogLayer, 1d - PanDialogLayer.Opacity, 160), "DialogMask");

            var choice = await dialog.ResultTask;

            AnimationService.Run(
                [
                    new OpacityAnimation(PanDialogLayer, -PanDialogLayer.Opacity, 120),
                    new ActionAnimation(() =>
                    {
                        PanDialogHost.Children.Clear();
                        PanDialogLayer.IsVisible = false;
                    }, true)
                ],
                "DialogMask");

            return choice == 1;
        }
        finally
        {
            _dialogGate.Release();
        }
    }

    public Task<bool> ConfirmAsync(string title, string message, bool warning = false) =>
        ShowDialogAsync(title, message, true, warning);

    public async Task NotifyAsync(string title, string message, Action? acknowledged = null)
    {
        await ShowDialogAsync(title, message, false, false);
        acknowledged?.Invoke();
    }

    public Task<bool> ConfirmExitAsync() =>
        ConfirmAsync(Lang.Text("Main.Exit.Title"), Lang.Text("Main.Exit.Message"), true);

    public Task OpenUrlAsync(string url) => UI.Utilities.Shell.OpenUrlAsync(url);

    public Task RevealFileAsync(string path) => UI.Utilities.Shell.RevealFileAsync(path);

    public async Task<(TargetPickerResult Result, string? Path)> PickTargetAsync(string? currentPath)
    {
        try
        {
            var dir = Path.GetDirectoryName(currentPath);
            var folder = Directory.Exists(dir) ? await StorageProvider.TryGetFolderFromPathAsync(dir!) : null;
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = Lang.Text("Main.Select.Title"),
                AllowMultiple = false,
                SuggestedStartLocation = folder,
                FileTypeFilter =
                [
                    new FilePickerFileType(Lang.Text("Main.Select.Exe")) { Patterns = ["*.exe"] },
                    FilePickerFileTypes.All
                ]
            });
            var path = files.FirstOrDefault()?.TryGetLocalPath();
            return string.IsNullOrEmpty(path) ? (TargetPickerResult.Cancelled, null) : (TargetPickerResult.Selected, path);
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
        {
            return (TargetPickerResult.Unavailable, null);
        }
    }

    private void OnResizePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!CanResize
            || WindowState == WindowState.Maximized
            || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
            || (e.Source is Visual source && TopLevel.GetTopLevel(source) != this))
        {
            return;
        }

        if (GetResizeEdge(e.GetPosition(this)) is not { } edge)
        {
            return;
        }

        BeginResizeDrag(edge, e);
        e.Handled = true;
    }

    private void OnResizePointerMoved(object? sender, PointerEventArgs e)
    {
        if (e.Source is Visual source && TopLevel.GetTopLevel(source) != this)
        {
            return;
        }

        if (!CanResize
            || WindowState == WindowState.Maximized
            || GetResizeEdge(e.GetPosition(this)) is not { } edge)
        {
            var fallback = _pageMain.ViewModel.IsBusy ? new Cursor(StandardCursorType.Wait) : _defaultCursor;
            if (Cursor != fallback)
            {
                Cursor = fallback;
            }

            return;
        }

        if (!_resizeCursors.TryGetValue(edge, out var cursor))
        {
            _resizeCursors[edge] = cursor = new Cursor(edge switch
            {
                WindowEdge.NorthWest => StandardCursorType.TopLeftCorner,
                WindowEdge.North => StandardCursorType.TopSide,
                WindowEdge.NorthEast => StandardCursorType.TopRightCorner,
                WindowEdge.West => StandardCursorType.LeftSide,
                WindowEdge.East => StandardCursorType.RightSide,
                WindowEdge.SouthWest => StandardCursorType.BottomLeftCorner,
                WindowEdge.South => StandardCursorType.BottomSide,
                WindowEdge.SouthEast => StandardCursorType.BottomRightCorner,
                _ => StandardCursorType.Arrow
            });
        }

        if (Cursor != cursor)
        {
            Cursor = cursor;
        }
    }

    private WindowEdge? GetResizeEdge(Point point)
    {
        const double band = 14d;
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (point.X < 0d || point.Y < 0d || point.X > width || point.Y > height)
        {
            return null;
        }

        var left = point.X <= band;
        var right = point.X >= width - band;
        var top = point.Y <= band;
        var bottom = point.Y >= height - band;

        if (top && left) return WindowEdge.NorthWest;
        if (top && right) return WindowEdge.NorthEast;
        if (bottom && left) return WindowEdge.SouthWest;
        if (bottom && right) return WindowEdge.SouthEast;
        if (top) return WindowEdge.North;
        if (bottom) return WindowEdge.South;
        if (left) return WindowEdge.West;
        if (right) return WindowEdge.East;
        return null;
    }

    private void OnDrag(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.TryGetFiles() is { Length: > 0 } ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles();
        if (files is null || files.Length == 0)
        {
            return;
        }

        var path = files[0].TryGetLocalPath();
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            _pageMain.ViewModel.Warn(Lang.Text("Main.Log.DropExe"));
            return;
        }

        _pageMain.ViewModel.SetTarget(path);
        if (_current != MainPage.Main)
        {
            Navigate(MainPage.Main);
        }

        e.Handled = true;
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.F5 && _current == MainPage.Main && _pageMain.ViewModel.RefreshCommand.CanExecute(null))
        {
            _pageMain.ViewModel.RefreshCommand.Execute(null);
            e.Handled = true;
        }
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_closeConfirmed)
        {
            return;
        }

        if (!_pageMain.ViewModel.IsBusy)
        {
            _closeConfirmed = true;
            return;
        }

        e.Cancel = true;
        if (!await ConfirmExitAsync())
        {
            return;
        }

        _closeConfirmed = true;
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        LocalizationSource.Instance.LanguageChanged -= OnLanguageChanged;
        _pageMain.ViewModel.Unsubscribe();
        _pageLanguage.ViewModel.Unsubscribe();
        _pageAbout.Detach();
        foreach (var cursor in _resizeCursors.Values)
        {
            cursor.Dispose();
        }

        _resizeCursors.Clear();
        _dialogGate.Dispose();
        base.OnClosed(e);
    }

    public static string? AutoDetect()
    {
        var last = AppSettings.Current.LastPath;
        if (!string.IsNullOrWhiteSpace(last) && File.Exists(last))
        {
            return last;
        }

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "PCL2_CE_x64.exe"),
            Path.Combine(Environment.CurrentDirectory, "PCL2_CE_x64.exe")
        ];
        foreach (var path in candidates)
        {
            if (File.Exists(path))
            {
                return path;
            }
        }

        string[] desktops =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
        ];
        foreach (var dir in desktops)
        {
            try
            {
                if (!Directory.Exists(dir))
                {
                    continue;
                }

                foreach (var shortcut in Directory.GetFiles(dir, "*.lnk"))
                {
                    var target = UI.Utilities.Shell.ResolveShortcut(shortcut);
                    if (!string.IsNullOrEmpty(target)
                        && File.Exists(target)
                        && Path.GetFileName(target).StartsWith("PCL", StringComparison.OrdinalIgnoreCase))
                    {
                        return target;
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        return null;
    }
}
