using Avalonia;
using CommunityToolkit.Mvvm.ComponentModel;
using PCLDownloadUnlock.UI.Localization;

namespace PCLDownloadUnlock.ViewModels;

public sealed record LanguageOption(string Code, string Name)
{
    public override string ToString() => Name;
}

public sealed partial class PageLanguageViewModel : ObservableObject
{
    private string? _selectedCode;

    public IReadOnlyList<LanguageOption> Languages { get; } =
    [
        new(Lang.Chinese, "简体中文"),
        new(Lang.English, "English (US)")
    ];

    [ObservableProperty] private LanguageOption? _selectedLanguage;

    public PageLanguageViewModel()
    {
        _selectedCode = Lang.Normalize(AppSettings.Current.Language);
        SelectedLanguage = Languages.First(item => item.Code == _selectedCode);
        LocalizationSource.Instance.LanguageChanged += OnLanguageChanged;
    }

    partial void OnSelectedLanguageChanged(LanguageOption? value)
    {
        if (value is null || value.Code == _selectedCode)
        {
            return;
        }

        _selectedCode = value.Code;
        AppSettings.Current.Language = value.Code;
        AppSettings.Save();
        if (Application.Current is App app)
        {
            app.SetLanguage(value.Code);
        }
    }

    private void OnLanguageChanged()
    {
        _selectedCode = Lang.Normalize(AppSettings.Current.Language);
        SelectedLanguage = Languages.First(item => item.Code == _selectedCode);
    }

    public void Unsubscribe() => LocalizationSource.Instance.LanguageChanged -= OnLanguageChanged;
}
