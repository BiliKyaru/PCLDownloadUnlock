using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Interactivity;
using PCLDownloadUnlock.UI.Controls;
using PCLDownloadUnlock.ViewModels;

namespace PCLDownloadUnlock.Views.Pages;

public partial class PageMain : MyPageRight
{
    private IDisposable? _strokeBinding;

    public PageMainViewModel ViewModel => (PageMainViewModel)DataContext!;

    public PageMain()
    {
        InitializeComponent();
        var vm = new PageMainViewModel();
        DataContext = vm;
        vm.PropertyChanged += OnViewModelPropertyChanged;
        ApplyStatusVisual();
    }

    public void InitializeViewModel(PageMainViewModel viewModel)
    {
        ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        ViewModel.Unsubscribe();
        DataContext = viewModel;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        ApplyStatusVisual();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PageMainViewModel.BannerIcon) or nameof(PageMainViewModel.BannerColorKey) or null)
        {
            ApplyStatusVisual();
        }
    }

    private void ApplyStatusVisual()
    {
        StatusIcon.Data = IconPaths.Parse(ViewModel.BannerIcon);
        _strokeBinding?.Dispose();
        _strokeBinding = StatusIcon.Bind(Shape.StrokeProperty, StatusIcon.GetResourceObservable(ViewModel.BannerColorKey));
    }

    private async void Browse_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not Window)
        {
            return;
        }

        var (result, path) = await ViewModel.PickTargetAsync();
        if (result == TargetPickerResult.Unavailable)
        {
            TargetBox.Focus();
        }
        else if (result == TargetPickerResult.Selected && !string.IsNullOrEmpty(path))
        {
            ViewModel.SetTarget(path);
        }
    }
}
