using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace PCLDownloadUnlock.UI.Localization;

public sealed class LocExtension : MarkupExtension
{
    public LocExtension()
    {
    }

    public LocExtension(string key)
    {
        Key = key;
    }

    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (string.IsNullOrWhiteSpace(Key))
        {
            throw new ArgumentException("本地化资源键不能为空", nameof(Key));
        }

        return new Binding
        {
            Mode = BindingMode.OneWay,
            Source = LocalizationSource.Instance,
            Path = $"[{Key}]"
        };
    }
}
