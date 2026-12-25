using CommunityToolkit.Mvvm.ComponentModel;
using PCLDownloadUnlock.UI.Localization;

namespace PCLDownloadUnlock.ViewModels;

public sealed record PatchPointItem(string Name, string Effect, string Location, bool IsApplied);

public enum TargetPickerResult
{
    Cancelled,
    Selected,
    Unavailable
}

public interface IDesktopUi
{
    Task<bool> ConfirmAsync(string title, string message, bool warning = false);
    Task<(TargetPickerResult Result, string? Path)> PickTargetAsync(string? currentPath);
    Task NotifyAsync(string title, string message, Action? acknowledged = null);
    Task<bool> ConfirmExitAsync();
    Task OpenUrlAsync(string url);
    Task RevealFileAsync(string path);
}

public sealed class MainWindowViewModel : ObservableObject
{
    public MainWindowViewModel()
    {
        LocalizationSource.Instance.LanguageChanged += () => OnPropertyChanged(nameof(WindowTitle));
    }

    public string WindowTitle => Lang.Text("Main.Title");
}

public sealed class UnavailableUi : IDesktopUi
{
    public Task<bool> ConfirmAsync(string title, string message, bool warning = false) => Task.FromResult(false);
    public Task<(TargetPickerResult Result, string? Path)> PickTargetAsync(string? currentPath) =>
        Task.FromResult((TargetPickerResult.Cancelled, (string?)null));
    public Task NotifyAsync(string title, string message, Action? acknowledged = null)
    {
        acknowledged?.Invoke();
        return Task.CompletedTask;
    }
    public Task<bool> ConfirmExitAsync() => Task.FromResult(true);
    public Task OpenUrlAsync(string url) => Task.CompletedTask;
    public Task RevealFileAsync(string path) => Task.CompletedTask;
}
