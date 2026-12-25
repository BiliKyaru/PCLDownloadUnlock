using System.Globalization;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCLDownloadUnlock.Core;
using PCLDownloadUnlock.UI.Localization;

namespace PCLDownloadUnlock.ViewModels;

public sealed partial class PageMainViewModel : ObservableObject, ILog
{
    private readonly IDesktopUi _ui;
    private readonly List<string> _logLines = [];
    private CancellationTokenSource? _operation;
    private Analysis? _analysis;
    private string? _lastLogSignature;
    private bool _initialized;
    private bool _busy;
    private bool _pendingRefresh;
    private string? _pendingTarget;

    [ObservableProperty] private string _targetPath = string.Empty;
    [ObservableProperty] private string _version = "—";
    [ObservableProperty] private string _size = "—";
    [ObservableProperty] private string _backup = "—";
    [ObservableProperty] private string _sha256 = "—";
    [ObservableProperty] private string _statusKey = "Main.Status.Empty";
    [ObservableProperty] private string _statusDetailKey = "Main.Status.EmptyDetail";
    [ObservableProperty] private string _bannerIcon = "lucide/download";
    [ObservableProperty] private string _bannerColorKey = "ColorBrushGray3";
    [ObservableProperty] private bool _showPatchPoints;
    [ObservableProperty] private string _patchDetailKey = string.Empty;
    [ObservableProperty] private string _logText = string.Empty;
    [ObservableProperty] private IReadOnlyList<PatchPointItem> _patchPoints = [];

    public PageMainViewModel() : this(null)
    {
    }

    public PageMainViewModel(IDesktopUi? ui)
    {
        _ui = ui ?? new UnavailableUi();
        LocalizationSource.Instance.LanguageChanged += OnLanguageChanged;
        RenderEmpty();
    }

    public bool IsBusy
    {
        get => _busy;
        private set
        {
            if (_busy == value)
            {
                return;
            }

            _busy = value;
            OnPropertyChanged();
            UpdateCommands();
        }
    }

    public bool IsInitialized
    {
        get => _initialized;
        set
        {
            _initialized = value;
            if (value)
            {
                _ = RefreshAsync();
            }
        }
    }

    public bool CanApply =>
        !_busy
        && _analysis is { IsBundle: true, IsLocked: false, AllPatched: false }
        && _analysis.Sites.Count > 0
        && string.Equals(NormalizePath(_analysis.Path), NormalizePath(TargetPath), StringComparison.Ordinal);

    public bool CanRevert =>
        !_busy
        && _analysis is { HasBackup: true, IsLocked: false }
        && string.Equals(NormalizePath(_analysis.Path), NormalizePath(TargetPath), StringComparison.Ordinal);

    public bool CanOpenFolder => !_busy && _analysis is not null && File.Exists(_analysis.Path);
    public bool CanRefresh => !_busy && File.Exists(NormalizePath(TargetPath));
    public bool CanBrowse => !_busy;
    public bool CanClearLog => !_busy && LogText.Length > 0;
    public bool CanContinue => !_busy || _operation is null;

    public string Status => Lang.Text(StatusKey);
    public string StatusDetail => Lang.Text(StatusDetailKey);
    public string PatchDetail => string.IsNullOrEmpty(PatchDetailKey) ? string.Empty : Lang.Text(PatchDetailKey);
    public string VersionDisplay =>
        Version.Equals("Unknown", StringComparison.OrdinalIgnoreCase) ? Lang.Text("Main.Status.Unknown") : Version;

    public Task<(TargetPickerResult Result, string? Path)> PickTargetAsync() =>
        _ui.PickTargetAsync(NormalizePath(TargetPath));

    [RelayCommand(CanExecute = nameof(CanApply))]
    private async Task ApplyAsync()
    {
        if (_busy || !CanApply || !TryGetTarget(out var path))
        {
            return;
        }

        var message = $"{Lang.Text("Main.ApplyConfirm.Message")}\n\n{path}\n\n"
            + $"{Lang.Text("Main.ApplyConfirm.Backup")}\n"
            + $"{Lang.Text("Main.ApplyConfirm.Policy")}\n"
            + $"{Lang.Text("Main.ApplyConfirm.ClosePcl")}\n\n"
            + Lang.Text("Main.ApplyConfirm.Continue");

        if (!await _ui.ConfirmAsync(Lang.Text("Main.ApplyConfirm.Title"), message))
        {
            return;
        }

        if (path != NormalizePath(TargetPath) || !CanApply)
        {
            return;
        }

        var outcome = await RunOperationAsync(
            () => PatchEngine.Apply(path, this),
            "Main.Dialog.ApplyFailed",
            "Main.Log.ApplyFailed");

        if (outcome is { Patched.Count: 0 })
        {
            LogKey("Main.Log.Exists");
        }
        else if (outcome is { Patched.Count: > 0 })
        {
            LogKey("Main.Log.Applied");
        }

        if (outcome?.After is { AllPatched: true })
        {
            await _ui.NotifyAsync(
                Lang.Text("Main.Apply.Done"),
                Lang.Text("Main.Apply.DoneDetail"),
                () => _ = RefreshAsync());
        }
    }

    [RelayCommand(CanExecute = nameof(CanRevert))]
    private async Task RevertAsync()
    {
        if (_busy || !CanRevert || !TryGetTarget(out var path))
        {
            return;
        }

        var backup = PatchEngine.BackupPath(path);
        var message = $"{Lang.Text("Main.RevertConfirm.Message")}\n\n{backup}\n\n"
            + Lang.Text("Main.RevertConfirm.Warning");

        if (!await _ui.ConfirmAsync(Lang.Text("Main.RevertConfirm.Title"), message, true))
        {
            return;
        }

        if (path != NormalizePath(TargetPath) || !CanRevert)
        {
            return;
        }

        var outcome = await RunOperationAsync(
            () => PatchEngine.Revert(path, this),
            "Main.Dialog.RevertFailed",
            "Main.Log.RevertFailed");

        if (outcome)
        {
            LogKey("Main.Log.Restored");
            await RefreshAsync();
        }
        else if (!string.IsNullOrEmpty(backup))
        {
            LogRaw(Lang.Format("Main.Log.RevertFailed", backup));
        }
    }

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    public async Task RefreshAsync()
    {
        if (_busy)
        {
            _pendingRefresh = _initialized;
            return;
        }

        if (!TryGetTarget(out var path))
        {
            return;
        }

        var result = await RunOperationAsync(
            () => PatchEngine.Analyze(path),
            "Main.Dialog.Failure",
            "Main.Log.ScanFailed");

        if (result is null)
        {
            return;
        }

        if (_pendingTarget == path)
        {
            _pendingTarget = null;
        }

        _pendingRefresh = false;
        if (result.Path == NormalizePath(TargetPath))
        {
            if (result.Compatible)
            {
                AppSettings.Current.LastPath = result.Path;
                AppSettings.Save();
            }

            RenderAnalysis(result);
        }
    }

    [RelayCommand(CanExecute = nameof(CanOpenFolder))]
    private async Task OpenFolderAsync()
    {
        if (!_busy && TryGetTarget(out var path))
        {
            await _ui.RevealFileAsync(path);
        }
    }

    [RelayCommand(CanExecute = nameof(CanClearLog))]
    public void ClearLog()
    {
        if (_busy)
        {
            return;
        }

        LogText = string.Empty;
        lock (_logLines)
        {
            _logLines.Clear();
        }

        _lastLogSignature = null;
        UpdateCommands();
    }

    public void SetTarget(string? path)
    {
        path = NormalizePath(path);
        if (string.Equals(TargetPath, path, StringComparison.Ordinal))
        {
            return;
        }

        if (_busy)
        {
            _pendingTarget = path;
            _pendingRefresh = _initialized && !string.IsNullOrEmpty(path);
            return;
        }

        _pendingTarget = null;
        _pendingRefresh = false;
        TargetPath = path;
        _analysis = null;
        RenderEmpty();
        if (_initialized)
        {
            _ = RefreshAsync();
        }
    }

    public void Info(string message) => LogRaw(message);

    public void Warn(string message) => LogRaw("[!] " + message);

    public void Error(string message) => LogRaw("[×] " + message);

    public void Unsubscribe() => LocalizationSource.Instance.LanguageChanged -= OnLanguageChanged;

    partial void OnTargetPathChanged(string value)
    {
        if (!_initialized)
        {
            return;
        }

        if (!string.Equals(NormalizePath(value), NormalizePath(_analysis?.Path), StringComparison.Ordinal))
        {
            _analysis = null;
            _lastLogSignature = null;
            RenderEmpty();
        }

        UpdateCommands();
    }

    partial void OnVersionChanged(string value) => OnPropertyChanged(nameof(VersionDisplay));
    partial void OnStatusKeyChanged(string value) => OnPropertyChanged(nameof(Status));
    partial void OnStatusDetailKeyChanged(string value) => OnPropertyChanged(nameof(StatusDetail));
    partial void OnPatchDetailKeyChanged(string value) => OnPropertyChanged(nameof(PatchDetail));

    private void OnLanguageChanged()
    {
        _lastLogSignature = null;
        if (_analysis is null)
        {
            RenderEmpty();
        }
        else
        {
            RenderAnalysis(_analysis);
        }
    }

    private void RenderEmpty()
    {
        BannerIcon = "lucide/download";
        BannerColorKey = "ColorBrushGray3";
        StatusKey = "Main.Status.Empty";
        StatusDetailKey = "Main.Status.EmptyDetail";
        PatchDetailKey = string.Empty;
        ShowPatchPoints = false;
        Version = "—";
        Size = "—";
        Backup = "—";
        Sha256 = "—";
        PatchPoints = [];
        UpdateCommands();
    }

    private void RenderAnalysis(Analysis result)
    {
        _analysis = result;
        Version = result.Version;
        Size = FormatSize(result.Size);
        Backup = Lang.Text(result.HasBackup ? "Main.Status.BackupExists" : "Main.Status.BackupNone");
        Sha256 = string.IsNullOrWhiteSpace(result.Sha256) ? "—" : result.Sha256;

        if (!result.IsBundle)
        {
            BannerIcon = "lucide/circle-alert";
            BannerColorKey = "ColorBrushRedDark";
            StatusKey = "Main.Status.NotBundle";
            StatusDetailKey = "Main.Status.NotBundleDetail";
            PatchDetailKey = string.Empty;
            ShowPatchPoints = false;
            PatchPoints = [];
        }
        else if (!result.Compatible)
        {
            BannerIcon = "lucide/circle-alert";
            BannerColorKey = "ColorBrushWarn";
            StatusKey = "Main.Status.Incompatible";
            StatusDetailKey = "Main.Status.IncompatibleDetail";
            PatchDetailKey = string.Empty;
            ShowPatchPoints = false;
            PatchPoints = [];
        }
        else if (result.AllPatched)
        {
            BannerIcon = "lucide/shield-check";
            BannerColorKey = "ColorBrush3";
            StatusKey = result.IsLocked ? "Main.Status.PatchedRunning" : "Main.Status.Patched";
            StatusDetailKey = "Main.Status.PatchedDetail";
            PatchDetailKey = string.Empty;
            ShowPatchPoints = result.Sites.Count > 0;
            PatchPoints = BuildPatchPoints(result);
        }
        else
        {
            BannerIcon = result.IsLocked ? "lucide/circle-alert" : "lucide/target";
            BannerColorKey = result.IsLocked ? "ColorBrushWarn" : "ColorBrush2";
            StatusKey = "Main.Status.NotPatched";
            StatusDetailKey = result.IsLocked ? "Main.Status.Running" : "Main.Status.NotPatchedDetail";
            PatchDetailKey = string.Empty;
            ShowPatchPoints = result.Sites.Count > 0;
            PatchPoints = BuildPatchPoints(result);
        }

        LogAnalysisSummary(result);
        UpdateCommands();
    }

    private static IReadOnlyList<PatchPointItem> BuildPatchPoints(Analysis result)
    {
        return result.Sites.Select(site =>
        {
            var effectKey = site.Name.Contains("IsRestricted", StringComparison.OrdinalIgnoreCase)
                ? "Main.Status.Unrestricted"
                : "Main.Status.Allow";
            var state = Lang.Text(site.PatchApplied ? "Main.Status.Applied" : "Main.Status.Pending");
            return new PatchPointItem(
                $"{site.Name} · {state}",
                Lang.Text(effectKey),
                $"RVA=0x{site.Rva:X}",
                site.PatchApplied);
        }).ToList();
    }

    private void LogAnalysisSummary(Analysis result)
    {
        var signature = $"{result.Path}|{result.AllPatched}|{result.IsLocked}|{result.Sites.Count}";
        if (_lastLogSignature == signature)
        {
            return;
        }

        _lastLogSignature = signature;
        if (!string.IsNullOrEmpty(result.BundleInfo))
        {
            LogRaw(Lang.Format("Main.Log.Bundle", result.BundleInfo));
        }

        foreach (var site in result.Sites)
        {
            var state = Lang.Text(site.PatchApplied ? "Main.Status.Applied" : "Main.Status.Pending");
            LogRaw(Lang.Format("Main.Log.PatchPoint", site.Name, site.Rva.ToString("X", CultureInfo.InvariantCulture), state));
        }
    }

    private async Task<T?> RunOperationAsync<T>(Func<T> work, string dialogTitleKey, string logFormatKey)
    {
        _operation = new CancellationTokenSource();
        IsBusy = true;
        try
        {
            return await Task.Run(work);
        }
        catch (Exception ex)
        {
            var message = ex.Message;
            LogRaw(Lang.Format(logFormatKey, message));
            await _ui.NotifyAsync(Lang.Text(dialogTitleKey), message);
            return default;
        }
        finally
        {
            _operation?.Dispose();
            _operation = null;
            IsBusy = false;

            if (_pendingTarget is not null)
            {
                var next = _pendingTarget;
                _pendingTarget = null;
                SetTarget(next);
            }
            else if (_pendingRefresh)
            {
                _pendingRefresh = false;
                _ = RefreshAsync();
            }
        }
    }

    private bool TryGetTarget(out string path)
    {
        path = NormalizePath(TargetPath);
        if (string.IsNullOrEmpty(path))
        {
            Warn(Lang.Text("Main.Log.ChooseTarget"));
            return false;
        }

        if (!File.Exists(path))
        {
            Warn(Lang.Format("Main.Log.FileMissing", path));
            return false;
        }

        return true;
    }

    private void LogKey(string key) => LogRaw(Lang.Text(key));

    private void LogRaw(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        void Append()
        {
            lock (_logLines)
            {
                _logLines.Add(line);
                if (_logLines.Count > 200)
                {
                    _logLines.RemoveAt(0);
                }

                LogText = string.Join('\n', _logLines);
            }

            ClearLogCommand.NotifyCanExecuteChanged();
        }

        if (Dispatcher.UIThread.CheckAccess())
        {
            Append();
        }
        else
        {
            Dispatcher.UIThread.Post(Append);
        }
    }

    private void UpdateCommands()
    {
        OnPropertyChanged(nameof(CanApply));
        OnPropertyChanged(nameof(CanRevert));
        OnPropertyChanged(nameof(CanOpenFolder));
        OnPropertyChanged(nameof(CanRefresh));
        OnPropertyChanged(nameof(CanBrowse));
        OnPropertyChanged(nameof(CanClearLog));
        OnPropertyChanged(nameof(CanContinue));
        ApplyCommand.NotifyCanExecuteChanged();
        RevertCommand.NotifyCanExecuteChanged();
        OpenFolderCommand.NotifyCanExecuteChanged();
        RefreshCommand.NotifyCanExecuteChanged();
        ClearLogCommand.NotifyCanExecuteChanged();
    }

    private static string NormalizePath(string? path) =>
        string.IsNullOrWhiteSpace(path) ? string.Empty : path.Trim().Trim('"');

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024d:0.0} KB";
        }

        return $"{bytes / (1024d * 1024d):0.00} MB";
    }
}
