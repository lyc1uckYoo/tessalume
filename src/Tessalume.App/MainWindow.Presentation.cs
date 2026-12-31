using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Tessalume.App.Infrastructure;
using Tessalume.App.Models;
using Tessalume.Core.Runtime;
using Tessalume.Core.Themes;
using Tessalume.Core.Updates;
using Microsoft.Win32;

namespace Tessalume.App;

public partial class MainWindow
{
    internal Task PreviewsReady { get; private set; } = Task.CompletedTask;

    private async Task RefreshPreviewModeAsync(bool dark)
    {
        // Refresh the current page first, even when browsing the end of the strip.
        var start = (int)(Filmstrip.HorizontalOffset / PreviewStep);
        var page = _visibleThemes.Skip(start).Take((int)Math.Ceiling(Filmstrip.ViewportWidth / PreviewStep));
        foreach (var theme in page.Union(_themes).ToArray())
        {
            if (dark != _darkMode || _disposeStarted != 0) return;
            if (!theme.HasPreview) continue;
            await theme.LoadPreviewAsync(dark);
            theme.SetDarkMode(_darkMode);
        }
    }

    private void ApplyStudioTheme(bool dark)
    {
        SetGradientBrush(
            "WindowBackground",
            dark ? "#0D1417" : "#F6FCFC",
            dark ? "#111B20" : "#F0F8F8");
        SetGradientBrush(
            "SidebarBackground",
            dark ? "#101C2C" : "#FAFEFE",
            dark ? "#142739" : "#F1FAFA");
        SetGradientBrush(
            "PrimaryGradient",
            dark ? "#06756F" : "#128C86",
            dark ? "#168882" : "#1A847E");
        SetGradientBrush(
            "PrimaryActionGradient",
            dark ? "#006D68" : "#006E69",
            dark ? "#006761" : "#006965");
        SetGradientBrush(
            "AdvancedPreview",
            dark ? "#17212C" : "#E8EDF3",
            dark ? "#33475C" : "#BECBD8");
        SetGradientBrush(
            "SettingsControlBar",
            dark ? "#152436" : "#FFFFFF",
            dark ? "#1D3144" : "#EFF5FA");
        SetGradientBrush(
            "SettingsCurrentThemeGradient",
            dark ? "#32454F" : "#FFFFFF",
            dark ? "#233449" : "#E6F2F6");
        SetGradientBrush(
            "PersonalizationCanvasGradient",
            dark ? "#203038" : "#FCFFFF",
            dark ? "#21323A" : "#F1FFFE");
        SetGradientBrush(
            "PersonalizationMotionGradient",
            dark ? "#243D49" : "#F4FFFE",
            dark ? "#203743" : "#EDFFFE");
        SetGradientBrush(
            "PersonalizationTextGradient",
            dark ? "#2A3D47" : "#F4FFFE",
            dark ? "#24363F" : "#EDFFFE");
        SetGradientBrush(
            "PersonalizationDensityGradient",
            dark ? "#20383A" : "#F1FBF9",
            dark ? "#1E3034" : "#EAF7F5");
        SetGradientBrush(
            "PersonalizationNoticeGradient",
            dark ? "#203742" : "#F1FFFE",
            dark ? "#203536" : "#F4FAF9");
        SetBrush("Surface", dark ? "#1C272C" : "#FFFFFF");
        SetBrush("SidebarBrandBorder", dark ? "#7699AE" : "#7396AB");
        SetBrush("RailJade", dark ? "#62EAD5" : "#007C76");
        SetBrush("RailRose", dark ? "#FF99B4" : "#CC3E69");
        SetBrush("RailBlue", dark ? "#86BFFF" : "#2469C1");
        SetBrush("RailGold", dark ? "#FFCC7B" : "#AF6209");
        SetBrush("SurfaceAlt", dark ? "#252C37" : "#F2F8F8");
        SetBrush("SurfaceElevated", dark ? "#202732" : "#FFFFFF");
        SetBrush("HoverSurface", dark ? "#2C3A41" : "#E9F3F2");
        SetBrush("InfoSurface", dark ? "#293C46" : "#EFFFFE");
        SetBrush("InfoBorder", dark ? "#466371" : "#D8F7F5");
        SetBrush("PrimaryText", dark ? "#EFF8F8" : "#172227");
        SetBrush("MutedText", dark ? "#ADC6C5" : "#445865");
        SetBrush("SubtleText", dark ? "#85A19F" : "#556873");
        SetBrush("Border", dark ? "#35464E" : "#DDECEB");
        SetBrush("Accent", dark ? "#5CFFF6" : "#006C69");
        SetBrush("AccentSoft", dark ? "#2F4A58" : "#EDFFFE");
        SetBrush("ActiveNav", dark ? "#2D4450" : "#C9F1EE");
        SetBrush("Positive", dark ? "#55D6A6" : "#087552");
        SetBrush("Danger", dark ? "#FF829E" : "#B92D55");
        SetBrush("DangerSoft", dark ? "#38232B" : "#FFF0F4");
        SetBrush("Sky", dark ? "#5CFFF6" : "#006763");
        SetBrush("SkySoft", dark ? "#294452" : "#C9F1EE");
        SetBrush("Amber", dark ? "#F1B85B" : "#91520C");
        SetBrush("AmberSoft", dark ? "#3A3020" : "#FFF5E7");
        SetBrush("Rose", dark ? "#F58CB6" : "#D9598C");
        SetBrush("RoseSoft", dark ? "#412737" : "#FFF0F7");
        SetBrush("Teal", dark ? "#55D4D1" : "#006E70");
        SetBrush("TealSoft", dark ? "#203B3D" : "#EAF9F7");
        SetBrush("SettingsBarBorder", dark ? "#615B7C8C" : "#BAD8D6");
        SetBrush("WorkspaceDetail", dark ? "#DE9B47" : "#33B3AE");
        SetBrush("WorkspaceAction", dark ? "#89F5DF" : "#096C68");
        SetBrush("WorkspaceActionText", dark ? "#092536" : "#FFFFFF");
        SetBrush("SettingsBarPrimaryText", dark ? "#FFF7FA" : "#25343B");
        SetBrush("SettingsBarMutedText", dark ? "#B8D4E5E4" : "#475863");
        SetBrush("SettingsControlSurface", dark ? "#18FFFFFF" : "#F9FBFE");
        SetBrush("SettingsControlBorder", dark ? "#32FFFFFF" : "#C7DEDD");
        SetBrush("SettingsControlHover", dark ? "#29FFFFFF" : "#FFFFFF");
        SetBrush("SettingsTrack", dark ? "#46505D" : "#D9E8E7");
        SetBrush("SettingsBarSheen", dark ? "#38FFFFFF" : "#B8FFFFFF");
        SetBrush("SettingsPlayerSurface", dark ? "#18FFFFFF" : "#F7FCFC");
        SetBrush("SettingsPlayerBorder", dark ? "#2AFFFFFF" : "#C2DDDC");
        SetBrush("SettingsAccentSurface", dark ? "#2866CFC9" : "#EAFBFA");
        SetBrush("SettingsAccentBorder", dark ? "#3970D6D0" : "#C0EDEB");
        SetBrush("SettingsColorSurface", dark ? "#2A6AD1CB" : "#E8FBFA");
        SetBrush("SettingsColorBorder", dark ? "#4A1D817C" : "#BFEEEB");
        SetBrush("SettingsSeparator", dark ? "#30FFFFFF" : "#9DB8B7");
        SetBrush("SettingsPanelBorder", dark ? "#3AFFFFFF" : "#B5D5D3");
        SetBrush("SettingsBadgeSurface", dark ? "#18FFFFFF" : "#F8FAFD");
        SetBrush("SettingsBadgeBorder", dark ? "#2FFFFFFF" : "#C3DBDA");
        SetBrush("PersonalizationCanvasBorder", dark ? "#415863" : "#CFEAE9");
        SetBrush("PersonalizationMotionBorder", dark ? "#3B5D6E" : "#C8F3F1");
        SetBrush("PersonalizationTextBorder", dark ? "#47616E" : "#CCF0EE");
        SetBrush("PersonalizationDensityBorder", dark ? "#365759" : "#C3E1DC");
        SetBrush("PersonalizationNoticeBorder", dark ? "#3D5364" : "#CAD7E8");
        SetBrush("DropOverlayBackground", dark ? "#F51A252B" : "#F5F7FFF5");
        SetBrush("HomeToolbarSurface", dark ? "#172228" : "#F8FAFD");
        SetBrush("HomeToolbarBorder", dark ? "#30424B" : "#D9EAE9");
        Resources["SettingsBarShadow"] = new System.Windows.Media.Effects.DropShadowEffect
        {
            Color = (Color)ColorConverter.ConvertFromString(dark ? "#0B1418" : "#596F7A"),
            BlurRadius = dark ? 28 : 24,
            ShadowDepth = dark ? 8 : 7,
            Opacity = dark ? 0.4 : 0.18,
        };
        Resources["PersonalizationCardShadow"] = new System.Windows.Media.Effects.DropShadowEffect
        {
            Color = (Color)ColorConverter.ConvertFromString(dark ? "#080E11" : "#5988A0"),
            BlurRadius = dark ? 26 : 22,
            ShadowDepth = dark ? 7 : 5,
            Opacity = dark ? 0.34 : 0.13,
        };
        SetGradientBrush("WorkspaceVeil",
            dark ? "#F4091628" : "#F9F5FBFF",
            dark ? "#C4112238" : "#D9E7F1FA");
        PreviewsReady = RefreshPreviewModeAsync(dark);
        RefreshHero();
        _quickSwitchWindow?.SetShellTheme(dark);
        SetEngineState(_engineStateText);
        NativeTitleBar.Apply(this, dark);
        UpdateCategoryButtons();
        UpdateModeButtons();
        SyncStartupSetting();
        UpdateQuickSwitchButton();
        UpdateCodexModeButton();
    }

    private void SetBrush(string key, string color) =>
        Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));

    private void SetGradientBrush(string key, string startColor, string endColor) =>
        Resources[key] = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(startColor),
            (Color)ColorConverter.ConvertFromString(endColor),
            new Point(0, 0),
            new Point(1, 1));

    private void UpdateAppliedThemeState()
    {
        foreach (var theme in _themes)
        {
            theme.IsApplied = !string.IsNullOrWhiteSpace(_activeThemeId) &&
                string.Equals(theme.ThemeId, _activeThemeId, StringComparison.OrdinalIgnoreCase);
        }
    }

    private void UpdateCategoryButtons()
    {
        if (ThemesButton is null || FavoritesButton is null) return;
        var themesActive = _currentRoute == Features.Navigation.AppRoute.ThemeLibrary && !_showFavorites;
        UpdateInfoNavigationButton(ThemesButton, themesActive);
        UpdateInfoNavigationButton(FavoritesButton, _currentRoute == Features.Navigation.AppRoute.ThemeLibrary && _showFavorites);
        FavoritesButton.ToolTip = $"收藏 · {_favoriteThemeIds.Count}";
        UpdateInfoNavigationButton(DiagnosticsButton, _currentRoute == Features.Navigation.AppRoute.Diagnostics);
        UpdateInfoNavigationButton(ArtworkLibraryButton, _currentRoute == Features.Navigation.AppRoute.ArtworkLibrary);
        UpdateInfoNavigationButton(SettingsButton, _currentRoute == Features.Navigation.AppRoute.ArtworkStudio);
        UpdateInfoNavigationButton(DisplayPreferencesButton, _currentRoute == Features.Navigation.AppRoute.DisplayPreferences);
        UpdateInfoNavigationButton(ImportGuideButton, _currentRoute == Features.Navigation.AppRoute.ImportTheme);
        UpdateInfoNavigationButton(DataButton, _currentRoute == Features.Navigation.AppRoute.DataAndUpdates);
        UpdateInfoNavigationButton(AboutButton, _currentRoute == Features.Navigation.AppRoute.About);
    }

    private void RoundedCard_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is not Border border || border.ActualWidth <= 0 || border.ActualHeight <= 0)
        {
            return;
        }

        border.Clip = new RectangleGeometry(
            new Rect(0, 0, border.ActualWidth, border.ActualHeight),
            16,
            16);
    }

    private void AnimateSelectionDock()
    {
        if (!_uiInitialized || SelectionDock is null)
        {
            return;
        }

        SelectionDock.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0.82, 1, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            });
    }

    private static void AnimatePage(FrameworkElement page)
    {
        page.Opacity = 0;
        if (page.RenderTransform is not TranslateTransform translate)
        {
            translate = new TranslateTransform();
            page.RenderTransform = translate;
        }

        translate.Y = 10;
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        page.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)) { EasingFunction = easing });
        translate.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(240)) { EasingFunction = easing });
    }

    private Button? _activeNavigation;

    private void RailScroll_SizeChanged(object sender, SizeChangedEventArgs e) =>
        _activeNavigation?.BringIntoView();

    private void UpdateInfoNavigationButton(Button button, bool active)
    {
        button.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
        button.Tag = active ? "active" : "inactive";
        if (active && _activeNavigation != button)
        {
            _activeNavigation = button;
            button.BringIntoView();
        }
    }

    private void UpdateModeButtons()
    {
        if (LightModeButton is null || DarkModeButton is null) return;
        LightModeButton.Background = _darkMode ? Brushes.Transparent : (Brush)Resources["SkySoft"];
        LightModeButton.Foreground = (Brush)Resources[_darkMode ? "MutedText" : "Sky"];
        LightModeButton.BorderBrush = _darkMode ? Brushes.Transparent : (Brush)Resources["Sky"];
        LightModeButton.FontWeight = _darkMode ? FontWeights.Normal : FontWeights.SemiBold;
        DarkModeButton.Background = _darkMode ? (Brush)Resources["AccentSoft"] : Brushes.Transparent;
        DarkModeButton.Foreground = (Brush)Resources[_darkMode ? "Accent" : "MutedText"];
        DarkModeButton.BorderBrush = _darkMode ? (Brush)Resources["Accent"] : Brushes.Transparent;
        DarkModeButton.FontWeight = _darkMode ? FontWeights.SemiBold : FontWeights.Normal;
    }

    private void UpdateCodexModeButton()
    {
        if (!_uiInitialized)
        {
            return;
        }

        UpdateSettingsVisualHeader();
        if (CodexModeButton is null || CodexModeText is null || CodexModeIconPath is null)
        {
            return;
        }

        if (_codexDarkMode is true)
        {
            CodexModeText.Text = "Codex 当前暗色";
            CodexModeIconPath.Data = Geometry.Parse("M 15,3 C 9,4 7,9 8.5,13.5 C 10,18 14.5,19.5 19,17 C 17,20.5 12.5,22 8.5,20 C 4,17.8 2,12.5 4,8 C 6,3.8 11,1.7 15,3 Z");
            CodexModeButton.ToolTip = "Codex 当前为暗色，点击切换到亮色";
            return;
        }

        if (_codexDarkMode is false)
        {
            CodexModeText.Text = "Codex 当前亮色";
            CodexModeIconPath.Data = Geometry.Parse("M 12,7 A 5,5 0 1 1 11.9,7 M 12,1 L 12,3 M 12,21 L 12,23 M 1,12 L 3,12 M 21,12 L 23,12");
            CodexModeButton.ToolTip = "Codex 当前为亮色，点击切换到暗色";
            return;
        }

        CodexModeText.Text = "切换 Codex 明暗";
        CodexModeIconPath.Data = Geometry.Parse("M 2,3 H22 V17 H2 Z M12,17 V21 M7,21 H17");
        CodexModeButton.ToolTip = "点击切换 Codex 明暗色；首次切换后显示当前状态";
    }

    private void SetBusy(bool busy, string? status)
    {
        if (!_uiInitialized) return;

        ActivateButton.IsEnabled = !busy && _selectedTheme?.IsValid == true;
        RestoreButton.IsEnabled = !busy;
        CodexModeButton.IsEnabled = !busy;
        UpdateBrowseButtons(busy);
        QuickSwitchButton.IsEnabled = !busy;
        DeleteButton.IsEnabled = !busy && _selectedTheme?.CanDelete == true;
        SettingsThemeSwitchPanel.IsEnabled = !busy;
        if (status is not null) StatusText.Text = status;
    }

    private void SetStatus(string status)
    {
        if (_uiInitialized)
        {
            StatusText.Text = status;
        }
    }

    private Window? ProductDialogOwner => IsVisible
        ? this
        : _quickSwitchWindow is { IsVisible: true }
            ? _quickSwitchWindow
            : null;

    private bool ShowProductConfirmation(
        string title,
        string message,
        string confirmText,
        bool dangerous = false) =>
        ProductDialogWindow.Confirm(
            ProductDialogOwner,
            title,
            message,
            confirmText,
            dangerous: dangerous,
            darkMode: _darkMode);

    private void ShowProductMessage(string title, string message, ProductDialogKind kind) =>
        ProductDialogWindow.ShowMessage(ProductDialogOwner, title, message, kind, _darkMode);

    private void ShowToast(string message, bool warning = false)
    {
        if (!_uiInitialized || !IsVisible || ToastPanel is null || _toastTimer is null)
        {
            return;
        }

        _toastTimer.Stop();
        ToastPanel.BeginAnimation(OpacityProperty, null);
        ToastText.Text = message;
        ToastIcon.Data = Geometry.Parse(warning ? "M12,7 V13 M12,16 V17" : "M7.5,12 L11,15.5 17,9");
        ToastIcon.Stroke = (Brush)Resources[warning ? "Amber" : "Accent"];
        ToastPanel.Visibility = Visibility.Visible;
        ToastPanel.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            });
        _toastTimer.Start();
    }

    private void ToastTimer_Tick(object? sender, EventArgs e)
    {
        _toastTimer?.Stop();
        var animation = new DoubleAnimation(0, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn },
        };
        animation.Completed += (_, _) => ToastPanel.Visibility = Visibility.Collapsed;
        ToastPanel.BeginAnimation(OpacityProperty, animation);
    }

    private void SetEngineState(string status)
    {
        _engineStateText = status;
        if (_uiInitialized)
        {
            EngineStateText.Text = status;
            EngineStateDot.Fill = (Brush)Resources[
                status.Contains("运行中", StringComparison.Ordinal) ||
                status.Contains("可用", StringComparison.Ordinal)
                    ? "Positive"
                    : status.Contains("失败", StringComparison.Ordinal) ||
                      status.Contains("不在", StringComparison.Ordinal)
                        ? "Danger"
                        : "SubtleText"];
        }
    }

    private void Runtime_StatusChanged(object? sender, string status) =>
        _ = Dispatcher.InvokeAsync(() => SetStatus(status));
}
