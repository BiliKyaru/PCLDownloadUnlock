using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using PCLDownloadUnlock.UI.Controls;

namespace PCLDownloadUnlock.Views.Shell;

public enum MainPage
{
    Main,
    Language,
    About
}

public partial class TitleBar : UserControl
{
    private readonly RadioButtonSelectionIndicator _indicator;

    public event Action<MainPage>? TabSelected;
    public event Action? MinimizeRequested;
    public event Action? CloseRequested;

    public TitleBar()
    {
        InitializeComponent();
        _indicator = new RadioButtonSelectionIndicator(PanTitleTabs, TabSelectionIndicator, PanTitleSelect);

        TabMain.Click += (_, _) => TabSelected?.Invoke(MainPage.Main);
        TabLanguage.Click += (_, _) => TabSelected?.Invoke(MainPage.Language);
        TabAbout.Click += (_, _) => TabSelected?.Invoke(MainPage.About);

        BtnTitleMin.Click += (_, _) => MinimizeRequested?.Invoke();
        BtnTitleClose.Click += (_, _) => CloseRequested?.Invoke();

        AddHandler(PointerPressedEvent, Root_OnPointerPressed, RoutingStrategies.Tunnel, true);
    }

    public void SetActivePage(MainPage page)
    {
        TabMain.Checked = page == MainPage.Main;
        TabLanguage.Checked = page == MainPage.Language;
        TabAbout.Checked = page == MainPage.About;
        Dispatcher.UIThread.Post(_indicator.Update, DispatcherPriority.Render);
    }

    public void SetTabsEnabled(bool enabled)
    {
        TabMain.IsEnabled = enabled;
        TabLanguage.IsEnabled = enabled;
        TabAbout.IsEnabled = enabled;
    }

    private void Root_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || e.ClickCount > 1)
        {
            return;
        }

        if (IsInteractiveSource(e.Source) || TopLevel.GetTopLevel(this) is not Window window)
        {
            return;
        }

        if (window.WindowState == WindowState.Maximized)
        {
            return;
        }

        try
        {
            window.BeginMoveDrag(e);
            e.Handled = true;
        }
        catch (InvalidOperationException)
        {
        }
    }

    private bool IsInteractiveSource(object? source)
    {
        for (var visual = source as Visual; visual is not null && visual != this; visual = visual.GetVisualParent())
        {
            if (visual is MyIconButton or MyRadioButton or Button)
            {
                return true;
            }
        }

        return false;
    }
}
