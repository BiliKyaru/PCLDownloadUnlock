using System.ComponentModel;

namespace PCLDownloadUnlock.UI.Localization;

public sealed class LocalizationSource : INotifyPropertyChanged
{
    public static LocalizationSource Instance { get; } = new();

    private LocalizationSource()
    {
    }

    public string this[string key] => Lang.Text(key);

    public event PropertyChangedEventHandler? PropertyChanged;

    public event Action? LanguageChanged;

    public void NotifyLanguageChanged()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        LanguageChanged?.Invoke();
    }
}
