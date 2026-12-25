using Avalonia;
using Avalonia.Media;

namespace PCLDownloadUnlock;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (Cli.LooksLikeCli(args))
        {
            Environment.ExitCode = Cli.Run(args);
            return;
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(new FontManagerOptions
            {
                FontFallbacks =
                [
                    new FontFallback { FontFamily = new FontFamily("Microsoft YaHei UI") }
                ]
            })
            .LogToTrace();
    }
}
