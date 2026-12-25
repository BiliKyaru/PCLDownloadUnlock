using Avalonia;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Controls;
using PCLDownloadUnlock.UI.Controls.Inputs;
using PCLDownloadUnlock.UI.Localization;
using PCLDownloadUnlock.UI.Theming;
using PCLDownloadUnlock.ViewModels;

namespace PCLDownloadUnlock.Views.Pages;

public partial class PageAbout : MyPageRight
{
    public PageAboutViewModel ViewModel { get; } = new();

    public PageAbout()
    {
        InitializeComponent();
        DataContext = ViewModel;
        ModeControl.PropertyChanged += OnModeControlPropertyChanged;
        ModeControl.Options = ThemeOptionText.Segments(ViewModel.Modes);
        ModeControl.SelectedIndex = (int)ThemeCoordinator.CurrentOption;
        ThemePicker.Color = ViewModel.PickerColor;
        ThemePicker.HueSpread = ViewModel.HueSpread;
        ThemePicker.ColorChanged += OnPickerColorChanged;
        ThemePicker.HueSpreadPicked += OnHueSpreadPicked;
        LocalizationSource.Instance.LanguageChanged += OnLanguageChanged;
        ThemeCoordinator.ColorModeChanged += OnColorModeChanged;
    }

    private void OnModeControlPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != SegmentedControl.SelectedIndexProperty)
        {
            return;
        }

        var index = ModeControl.SelectedIndex;
        if (index >= 0 && index < ViewModel.Modes.Count)
        {
            ViewModel.SelectedMode = ViewModel.Modes[index];
        }
    }

    private void OnPickerColorChanged(object? sender, Color color) => ViewModel.ApplyPickerColor(color);

    private void OnHueSpreadPicked(object? sender, int hueSpread) => ViewModel.ApplyHueSpread(hueSpread);

    private void OnLanguageChanged()
    {
        ModeControl.Options = ThemeOptionText.Segments(ViewModel.Modes);
        ModeControl.SelectedIndex = (int)ThemeCoordinator.CurrentOption;
    }

    private void OnColorModeChanged(bool dark, ColorTheme theme)
    {
        ThemePicker.Color = ViewModel.PickerColor;
        ThemePicker.HueSpread = ViewModel.HueSpread;
        ModeControl.SelectedIndex = (int)ThemeCoordinator.CurrentOption;
    }

    public void Detach()
    {
        ModeControl.PropertyChanged -= OnModeControlPropertyChanged;
        ThemePicker.ColorChanged -= OnPickerColorChanged;
        ThemePicker.HueSpreadPicked -= OnHueSpreadPicked;
        LocalizationSource.Instance.LanguageChanged -= OnLanguageChanged;
        ThemeCoordinator.ColorModeChanged -= OnColorModeChanged;
        ViewModel.Unsubscribe();
    }
}
