using System.Windows;
using Tessalume.App.Features.Navigation;

namespace Tessalume.App;

public partial class MainWindow
{
    private void ShowThemeLibraryPage()
    {
        _currentRoute = AppRoute.ThemeLibrary;
        SetArtworkConnectionMonitoring(false);
        if (PetCenterPageHost.Child is not null) PetCenterPage.SetPageActive(false);
        ThemeLibraryPage.Visibility = Visibility.Visible;
        InfoPage.Visibility = Visibility.Collapsed;
        UpdateCategoryButtons();
        AnimatePage(ThemeLibraryPage);
    }

    private void NavigateTo(AppRoute route)
    {
        CloseThemeDetailPanel();
        ThemeDropOverlay.Visibility = Visibility.Collapsed;
        _currentRoute = route;
        // The canvas-led artwork route needs enough width to preserve the real
        // banner/sidebar/chat proportions. The pet center is a stage-led
        // workspace and uses the full viewport; reading routes stay compact.
        InfoContentHost.MaxWidth = route switch
        {
            AppRoute.ArtworkStudio or AppRoute.ArtworkLibrary => 1440,
            AppRoute.Pets => double.PositiveInfinity,
            _ => 940,
        };
        SetArtworkConnectionMonitoring(route == AppRoute.ArtworkStudio);
        if (route == AppRoute.CreatorCenter) EnsureCreatorCenter();
        if (route == AppRoute.Pets && PetCenterPageHost.Child is null)
        {
            PetCenterPageHost.Child = (Features.Pets.PetCenterView)PetCenterPageHost.Resources["Page"];
            InitializePetCenterFeature();
        }
        if (route == AppRoute.ArtworkLibrary) EnsureArtworkLibrary();
        var isPersonalization = route is AppRoute.ArtworkStudio or AppRoute.DisplayPreferences;
        ThemeLibraryPage.Visibility = Visibility.Collapsed;
        InfoPage.Visibility = Visibility.Visible;
        ImportInfoPanel.Visibility = route == AppRoute.ImportTheme ? Visibility.Visible : Visibility.Collapsed;
        CreatorCenterHost.Visibility = route == AppRoute.CreatorCenter ? Visibility.Visible : Visibility.Collapsed;
        PetCenterPageHost.Visibility = route == AppRoute.Pets ? Visibility.Visible : Visibility.Collapsed;
        if (PetCenterPageHost.Child is not null) PetCenterPage.SetPageActive(route == AppRoute.Pets);
        ArtworkLibraryHost.Visibility = route == AppRoute.ArtworkLibrary ? Visibility.Visible : Visibility.Collapsed;
        PersonalizationInfoPanel.Visibility = isPersonalization ? Visibility.Visible : Visibility.Collapsed;
        SettingsInfoPanel.Visibility = route == AppRoute.ArtworkStudio ? Visibility.Visible : Visibility.Collapsed;
        DisplayPreferencesInfoPanel.Visibility = route == AppRoute.DisplayPreferences ? Visibility.Visible : Visibility.Collapsed;
        DiagnosticsPage.Visibility = route == AppRoute.Diagnostics ? Visibility.Visible : Visibility.Collapsed;
        AboutPage.Visibility = route is AppRoute.About or AppRoute.DataAndUpdates
            ? Visibility.Visible
            : Visibility.Collapsed;
        if (isPersonalization)
        {
            RenderPersonalizationPageHeader(route);
        }
        InfoScroll.ScrollToTop();
        UpdateCategoryButtons();
        AnimatePage(InfoPage);
    }

    private void RenderPersonalizationPageHeader(AppRoute route)
    {
        var artwork = route == AppRoute.ArtworkStudio;
        PersonalizationPageTitleText.Text = artwork ? "图像工作台" : "显示偏好";
        PersonalizationPageDescriptionText.Text = artwork
            ? "在原图上完成最终取景，再检查页面中的真实效果。"
            : "调整动效、正文字号和内容疏密，让当前主题读起来更舒服。";
        PersonalizationPageStatusText.Text = artwork ? "离线也可编辑" : "跟随主题保存";
    }
}
