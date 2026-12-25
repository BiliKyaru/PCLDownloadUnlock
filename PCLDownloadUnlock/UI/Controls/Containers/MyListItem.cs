using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace PCLDownloadUnlock.UI.Controls;

public sealed class MyListItem : ContentControl
{
    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<MyListItem, string>(nameof(Title), string.Empty);

    public static readonly StyledProperty<string> InfoProperty =
        AvaloniaProperty.Register<MyListItem, string>(nameof(Info), string.Empty);

    public static readonly StyledProperty<string> IconProperty =
        AvaloniaProperty.Register<MyListItem, string>(nameof(Icon), string.Empty);

    public MyListItem()
    {
        Focusable = false;
    }

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Info
    {
        get => GetValue(InfoProperty);
        set => SetValue(InfoProperty, value);
    }

    public string Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        UpdateIcon();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconProperty)
        {
            UpdateIcon();
        }
    }

    private void UpdateIcon()
    {
        if (this.GetVisualDescendants().OfType<ShapePath>().FirstOrDefault(x => x.Name == "Icon") is not { } icon)
        {
            return;
        }

        var name = Icon;
        icon.IsVisible = !string.IsNullOrEmpty(name);
        if (!string.IsNullOrEmpty(name))
        {
            icon.Data = IconPaths.Parse(name);
        }
    }
}
