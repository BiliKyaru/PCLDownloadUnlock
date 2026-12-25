using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PCLDownloadUnlock.UI.Utilities;

internal static partial class Shell
{
    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int ShellExecuteW(nint hwnd, string? verb, string path, string? args, string? directory, int showCmd);

    public static Task OpenUrlAsync(string url) => Task.Run(() =>
    {
        try
        {
            if (OperatingSystem.IsWindows() && ShellExecuteW(0, null, url, null, null, 1) > 32)
            {
                return;
            }

            if (OperatingSystem.IsWindows())
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
        }
        catch (Win32Exception)
        {
        }
    });

    public static Task RevealFileAsync(string path) => Task.Run(() =>
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
            }
        }
        catch (Win32Exception)
        {
        }
    });

    public static string? ResolveShortcut(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type is null)
            {
                return null;
            }

            dynamic shell = Activator.CreateInstance(type)!;
            dynamic shortcut = shell.CreateShortcut(path);
            string target = shortcut.TargetPath;
            Marshal.FinalReleaseComObject(shortcut);
            Marshal.FinalReleaseComObject(shell);
            return string.IsNullOrEmpty(target) ? null : target;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
