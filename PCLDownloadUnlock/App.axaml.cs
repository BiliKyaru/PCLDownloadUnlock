using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Themes.Fluent;
using PCLDownloadUnlock.UI.Localization;
using PCLDownloadUnlock.UI.Theming;
using PCLDownloadUnlock.Views;

namespace PCLDownloadUnlock;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        Styles.Insert(0, new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        AppSettings.Load();
        LocalizationBackend.ApplyLanguage(AppSettings.Current.Language);
        ThemeCoordinator.Configure(
            AppSettings.Current.ThemeMode,
            AppSettings.Current.CustomThemeChoice,
            AppSettings.Current.GetCustomTheme(false),
            AppSettings.Current.GetCustomTheme(true));

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime lifetime)
        {
            lifetime.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }

    public void SetLanguage(string language)
    {
        LocalizationBackend.ApplyLanguage(language);
        LocalizationSource.Instance.NotifyLanguageChanged();
    }
}
