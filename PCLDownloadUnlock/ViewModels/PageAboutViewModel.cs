using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCLDownloadUnlock.UI.Controls.Inputs;
using PCLDownloadUnlock.UI.Localization;
using PCLDownloadUnlock.UI.Theming;
using PCLDownloadUnlock.UI.Utilities;

namespace PCLDownloadUnlock.ViewModels;

public sealed record ModeOption(AppThemeOption Value, string Key, string Icon);

public sealed record ThemeChoice(ColorTheme Value, string Key)
{
    public string Label => Lang.Text(Key);
}

public sealed partial class PageAboutViewModel : ObservableObject
{
    private bool _syncing;
    private bool _customActive;

    public string VersionText => $"{AppInfo.Version} · {Lang.Text("Setup.About.Tool.Target")}";

    public IReadOnlyList<ModeOption> Modes { get; private set; } = [];
    public IReadOnlyList<ThemeChoice> Themes { get; private set; } = [];

    [ObservableProperty] private ModeOption? _selectedMode;
    [ObservableProperty] private ThemeChoice? _selectedTheme;
    [ObservableProperty] private bool _isCustom;
    [ObservableProperty] private IReadOnlyList<IBrush> _ladder = [];
    [ObservableProperty] private Color _pickerColor;
    [ObservableProperty] private int _hueSpread;

    public PageAboutViewModel()
    {
        LocalizationSource.Instance.LanguageChanged += Relocalize;
        ThemeCoordinator.ColorModeChanged += OnColorModeChanged;
        _syncing = true;
        try
        {
            RebuildOptions();
            _customActive = ThemeCoordinator.CurrentTheme == ColorTheme.Custom;
            IsCustom = _customActive;
            LoadCustomEditor();
            RefreshLadder();
        }
        finally
        {
            _syncing = false;
        }
    }

    private void RebuildOptions()
    {
        Modes =
        [
            new(AppThemeOption.System, "Setup.Theme.FollowSystem", "lucide/monitor"),
            new(AppThemeOption.Light, "Setup.Theme.Light", "lucide/sun"),
            new(AppThemeOption.Dark, "Setup.Theme.Dark", "lucide/moon")
        ];
        Themes =
        [
            new(ColorTheme.CatBlue, "Setup.Theme.Color.CatBlue"),
            new(ColorTheme.SkyBlue, "Setup.Theme.Color.SkyBlue"),
            new(ColorTheme.DeathBlue, "Setup.Theme.Color.CrashBlue"),
            new(ColorTheme.HmclBlue, "Setup.Theme.Color.Hmcl"),
            new(ColorTheme.Custom, "Setup.Theme.Color.Custom")
        ];
        OnPropertyChanged(nameof(Modes));
        OnPropertyChanged(nameof(Themes));
        SelectedMode = Modes.FirstOrDefault(x => x.Value == ThemeCoordinator.CurrentOption) ?? Modes[0];
        SelectedTheme = Themes.FirstOrDefault(x => x.Value == ThemeCoordinator.CurrentTheme) ?? Themes[0];
    }

    private void OnColorModeChanged(bool dark, ColorTheme theme)
    {
        _syncing = true;
        try
        {
            _customActive = theme == ColorTheme.Custom;
            IsCustom = _customActive;
            if (SelectedTheme?.Value != ThemeCoordinator.CurrentTheme)
            {
                SelectedTheme = Themes.FirstOrDefault(x => x.Value == ThemeCoordinator.CurrentTheme);
            }

            if (SelectedMode?.Value != ThemeCoordinator.CurrentOption)
            {
                SelectedMode = Modes.FirstOrDefault(x => x.Value == ThemeCoordinator.CurrentOption);
            }

            LoadCustomEditor();
            RefreshLadder();
        }
        finally
        {
            _syncing = false;
        }
    }

    private void LoadCustomEditor()
    {
        var custom = ThemeCoordinator.Custom;
        var tone = ThemeCoordinator.IsDarkMode ? ToneProfile.Dark : ToneProfile.Light;
        PickerColor = custom.ToReferenceColor(tone).ToColor();
        HueSpread = custom.HueSpread;
    }

    private void RefreshLadder()
    {
        var dark = ThemeCoordinator.IsDarkMode;
        Ladder = ThemeColorService.GetLadder(dark, ThemeCoordinator.CurrentTheme, ThemeCoordinator.GetCustom(dark));
    }

    partial void OnSelectedModeChanged(ModeOption? value)
    {
        if (_syncing || value is null)
        {
            return;
        }

        AppSettings.Current.Theme = value.Value;
        AppSettings.Save();
        ThemeCoordinator.Apply(value.Value);
    }

    partial void OnSelectedThemeChanged(ThemeChoice? value)
    {
        if (_syncing || value is null)
        {
            return;
        }

        AppSettings.Current.ThemeColor = value.Value;
        AppSettings.Save();
        if (value.Value == ColorTheme.Custom)
        {
            _customActive = true;
            ThemeCoordinator.SetCustom(ThemeCoordinator.Custom);
        }
        else
        {
            _customActive = false;
            ThemeCoordinator.SetTheme(value.Value);
        }

        IsCustom = _customActive;
        LoadCustomEditor();
        RefreshLadder();
    }

    partial void OnHueSpreadChanged(int value) => ApplyHueSpread(value);

    public void ApplyPickerColor(Color color)
    {
        if (_syncing || !_customActive)
        {
            return;
        }

        var dark = ThemeCoordinator.IsDarkMode;
        var tone = dark ? ToneProfile.Dark : ToneProfile.Light;
        var current = ThemeCoordinator.GetCustom(dark);
        var updated = ThemeCustomColor.FromSrgb(color.R, color.G, color.B, tone, current.HueSpread, current.Hue);
        PersistCustom(dark, updated);
        RefreshLadder();
    }

    public void ApplyHueSpread(int hueSpread)
    {
        if (_syncing || !_customActive)
        {
            return;
        }

        var dark = ThemeCoordinator.IsDarkMode;
        var updated = (ThemeCoordinator.GetCustom(dark) with { HueSpread = Math.Clamp(hueSpread, -90, 90) }).Normalize();
        PersistCustom(dark, updated);
        RefreshLadder();
    }

    private static void PersistCustom(bool dark, ThemeCustomColor custom)
    {
        AppSettings.Current.SetCustomTheme(dark, custom);
        AppSettings.Save();
        ThemeCoordinator.SetCustom(custom);
    }

    private void Relocalize()
    {
        OnPropertyChanged(nameof(VersionText));
        _syncing = true;
        try
        {
            RebuildOptions();
        }
        finally
        {
            _syncing = false;
        }
    }

    public void Unsubscribe()
    {
        LocalizationSource.Instance.LanguageChanged -= Relocalize;
        ThemeCoordinator.ColorModeChanged -= OnColorModeChanged;
    }

    [RelayCommand] private Task OpenRepo() => Shell.OpenUrlAsync(AppInfo.RepoUrl);
    [RelayCommand] private Task OpenPolicy() => Shell.OpenUrlAsync(AppInfo.PrUrl);
    [RelayCommand] private Task OpenCe() => Shell.OpenUrlAsync("https://github.com/PCL-Community/PCL-CE");
}

public static class ThemeOptionText
{
    public static IReadOnlyList<SegmentedOption> Segments(IReadOnlyList<ModeOption> modes) =>
        modes.Select(mode => new SegmentedOption(Lang.Text(mode.Key), mode.Icon)).ToList();
}
