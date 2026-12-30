using System.Windows;
using System.Windows.Controls;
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
        ThemeDropOverlay.Visibility = Visibility.Collapsed;
        _currentRoute = route;
        WorkspaceShade.Opacity = route == AppRoute.About ? 0.82 : 1;
        WorkspaceLabel.Text = route switch
        {
            AppRoute.ArtworkLibrary => "GALLERY",
            AppRoute.ArtworkStudio => "STUDIO",
            AppRoute.Pets => "COMPANIONS",
            AppRoute.ImportTheme => "DOWNLOADS",
            AppRoute.DisplayPreferences => "DISPLAY",
            AppRoute.Diagnostics => "DIAGNOSTICS",
            AppRoute.DataAndUpdates => "SYSTEM",
            _ => "ABOUT",
        };
        // The canvas-led artwork route needs enough width to preserve the real
        // banner/sidebar/chat proportions. The pet center is a stage-led
        // workspace and uses the full viewport; reading routes stay compact.
        InfoContentHost.MaxWidth = route switch
        {
            AppRoute.ArtworkStudio or AppRoute.ArtworkLibrary => 1440,
            AppRoute.Pets => double.PositiveInfinity,
            AppRoute.ImportTheme => 1120,
            _ => 980,
        };
        SetArtworkConnectionMonitoring(route == AppRoute.ArtworkStudio);
        if (route == AppRoute.Pets && PetCenterPageHost.Child is null)
        {
            PetCenterPageHost.Child = (Features.Pets.PetCenterView)PetCenterPageHost.Resources["Page"];
            InitializePetCenterFeature();
        }
        if (route == AppRoute.ArtworkLibrary) EnsureArtworkLibrary();
        var isPersonalization = route is AppRoute.ArtworkStudio or AppRoute.DisplayPreferences;
        ThemeLibraryPage.Visibility = Visibility.Collapsed;
        InfoPage.Visibility = Visibility.Visible;
        if (route == AppRoute.ImportTheme) RefreshDownloads();
        ImportInfoPanel.Visibility = route == AppRoute.ImportTheme ? Visibility.Visible : Visibility.Collapsed;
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

    private void Personalization_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var stacked = e.NewSize.Width < 820;
        Grid.SetColumn(SettingsThemeControlBar, stacked ? 0 : 2);
        Grid.SetColumnSpan(SettingsThemeControlBar, stacked ? 3 : 1);
        Grid.SetRow(SettingsThemeControlBar, stacked ? 1 : 0);
        SettingsThemeControlBar.Margin = new Thickness(0, stacked ? 8 : 0, 0, 0);
    }

    private void RenderPersonalizationPageHeader(AppRoute route)
    {
        var artwork = route == AppRoute.ArtworkStudio;
        PersonalizationPageTitleText.Text = artwork ? "图像工作台" : "显示偏好";
        PersonalizationPageDescriptionText.Text = artwork
            ? "选择位置，调整画面取景。"
            : "调整当前主题的动效、字号和间距。";
        PersonalizationPageStatusText.Text = artwork ? "离线也可编辑" : "跟随主题保存";
    }
}
