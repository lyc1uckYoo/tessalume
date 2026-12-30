using System.Windows;
using Tessalume.App.Features.About;
using Tessalume.App.Infrastructure;

namespace Tessalume.App;

public partial class MainWindow
{
    private void QuickSwitchButton_Click(object sender, RoutedEventArgs e)
    {
        if (_quickSwitchWindow is { IsVisible: true })
        {
            CloseQuickSwitchWindow(rememberClosed: true);
            return;
        }

        OpenQuickSwitchWindow(rememberVisibility: true);
    }

    private void SyncStartupSetting()
    {
        if (_uiInitialized) AboutPage.SetStartupEnabled(StartupRegistration.IsEnabled());
    }

    private void UpdateQuickSwitchButton()
    {
        if (!_uiInitialized || QuickSwitchButton is null) return;

        var enabled = _quickSwitchWindow is { IsVisible: true };
        QuickSwitchButton.Tag = enabled ? "active" : "inactive";
        QuickSwitchButton.ToolTip = enabled ? "点击关闭主题浮窗" : "点击打开主题浮窗";
    }

    private void AboutPage_StartupSettingChanged(
        object? sender,
        AboutBooleanSettingChangedEventArgs e)
    {
        try
        {
            var enabled = e.Enabled;
            StartupRegistration.SetEnabled(enabled);
            SyncStartupSetting();
            StatusText.Text = enabled ? "已启用开机自动启动" : "已关闭开机自动启动";
        }
        catch (Exception exception)
        {
            AboutPage.SetStartupEnabled(StartupRegistration.IsEnabled());
            SyncStartupSetting();
            ShowProductMessage("无法更新开机启动设置", exception.Message, ProductDialogKind.Error);
        }
    }

    private Task SavePreferencesAsync() => _preferencesStore.SaveAsync(new UiPreferences
    {
        DarkMode = _darkMode,
        OnboardingCompleted = _onboardingCompleted,
        AutomaticUpdateChecks = _automaticUpdateChecks,
        QuickSwitchVisible = _quickSwitchVisible,
        QuickSwitchPosition = _quickSwitchPosition,
        LastUpdateCheckAt = _lastUpdateCheckAt,
        FavoriteThemeIds = _favoriteThemeIds.Order(StringComparer.OrdinalIgnoreCase).ToList(),
        LastChosenThemeId = _lastChosenThemeId,
        ThemeLibrarySort = ThemeLibraryState.NormalizeSort(_themeLibrarySort),
        RecentThemeUsage = ThemeLibraryState.NormalizeUsage(_themeUsage.Values),
        ThemeVisualOverrides = new(_themeVisualOverrides, StringComparer.OrdinalIgnoreCase),
    });
}
