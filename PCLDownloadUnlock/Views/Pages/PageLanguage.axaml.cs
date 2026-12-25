using PCLDownloadUnlock.UI.Controls;
using PCLDownloadUnlock.ViewModels;

namespace PCLDownloadUnlock.Views.Pages;

public partial class PageLanguage : MyPageRight
{
    public PageLanguageViewModel ViewModel { get; } = new();

    public PageLanguage()
    {
        InitializeComponent();
        DataContext = ViewModel;
        BannerGlobe.Data = IconPaths.Parse("lucide/earth");
    }
}
