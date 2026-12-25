using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace PCLDownloadUnlock.UI.Dialogs;

public sealed class MyMsgText : MyMsgDialogBase
{
    public MyMsgText(
        string title,
        string message,
        string button1,
        string? button2 = null,
        string? button3 = null,
        bool isWarn = false) : base(title, button1, button2, button3, isWarn)
    {
        var caption = new SelectableTextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 14d,
            LineHeight = 22d,
            Padding = new Thickness(1d),
            VerticalAlignment = VerticalAlignment.Top
        };
        caption.Bind(TextBlock.ForegroundProperty, caption.GetResourceObservable("ColorBrush1"));
        SetBody(caption);
    }
}
