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
    private int _catalogRevision;

    private async Task ReloadThemesAsync(string? preferredId = null, bool? loadPreviews = null)
    {
        if (_uiInitialized)
        {
            StatusText.Text = "正在验证本地主题包…";
        }

        var revision = ++_catalogRevision;
        preferredId ??= _selectedTheme?.CatalogItem.Package?.Manifest.Id;
        var shouldLoadPreviews = loadPreviews ?? _uiInitialized;
        // Package validation and especially BitmapImage decoding can take noticeable
        // time on a cold disk. Build only frozen, cross-thread-safe models here, then
        // publish the completed collection on the dispatcher below.
        var dark = _darkMode;
        var loadedThemes = await Task.Run(async () =>
        {
            var catalog = await new ThemeCatalog(new ThemePackageLoader())
                .ScanAsync(_layout.ThemesDirectory)
                .ConfigureAwait(false);
            return catalog.Select(item => new ThemeCardModel(item, false, shouldLoadPreviews, dark)).ToArray();
        });

        var defaults = await LoadArtworkDefaultsAsync(loadedThemes.Select(theme => theme.CatalogItem.Package));
        if (revision != _catalogRevision) return;

        _themes.Clear();
        foreach (var theme in loadedThemes)
        {
            theme.IsFavorite = theme.ThemeId is { } id && _favoriteThemeIds.Contains(id);
            theme.SetDarkMode(_darkMode);
            theme.IsApplied = theme.ThemeId is not null &&
                string.Equals(theme.ThemeId, _activeThemeId, StringComparison.OrdinalIgnoreCase);
            _themes.Add(theme);
        }
        if (dark != _darkMode && shouldLoadPreviews) PreviewsReady = RefreshPreviewModeAsync(_darkMode);
        ApplyArtworkDefaults(defaults);
        if (_uiInitialized && ImportInfoPanel.IsVisible) RefreshDownloads();

        if (!_uiInitialized)
        {
            RefreshQuickSwitchWindow();
            return;
        }

        if (_showFavorites)
        {
            ShowFavorites(preferredId);
        }
        else
        {
            ShowThemes(preferredId);
        }
        var validCount = _themes.Count(theme => theme.IsValid);
        StatusText.Text = validCount > 0
            ? string.Empty
            : _themes.Count == 0
                ? "本地主题库为空"
                : "主题包格式不完整，请打开诊断查看";
        RefreshQuickSwitchWindow();
    }

    private void ShowThemes(string? preferredId = null)
    {
        _showFavorites = false;
        UpdateCategoryButtons();
        ApplyThemeLibraryFilter(preferredId);
    }

    private void ShowFavorites(string? preferredId = null)
    {
        _showFavorites = true;
        UpdateCategoryButtons();
        ApplyThemeLibraryFilter(preferredId);
    }

    private void ApplyThemeLibraryFilter(string? preferredId = null)
    {
        var source = _showFavorites
            ? _themes.Where(theme => theme.IsFavorite)
            : _themes.AsEnumerable();
        source = OrderThemeSource(source);

        _visibleThemes.Clear();
        foreach (var theme in source)
        {
            _visibleThemes.Add(theme);
        }

        UpdateEmptyState();
        UpdateBrowseButtons();

        var selectedId = preferredId ?? _selectedTheme?.ThemeId ?? PreferredHomeId;
        var preferred = _visibleThemes.FirstOrDefault(theme =>
            string.Equals(theme.ThemeId, selectedId, StringComparison.OrdinalIgnoreCase) && theme.IsValid);
        var next = preferred ?? _visibleThemes.FirstOrDefault(theme => theme.IsValid);
        if (next is not null)
        {
            SelectTheme(next);
            return;
        }

        foreach (var theme in _themes) theme.IsSelected = false;
        _selectedTheme = null;
        RefreshHero();
        HeroLabel.Text = "";
        HeroSubtitle.Text = "";
        SelectedThemeText.Text = _showFavorites ? "还没有可用的收藏主题" : "这里还没有可用主题";
        ActivateButton.IsEnabled = false;
        DeleteButton.IsEnabled = false;
    }

    private void UpdateEmptyState()
    {
        var isEmpty = _visibleThemes.Count == 0;
        EmptyState.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
        SelectionDock.Visibility = isEmpty ? Visibility.Collapsed : Visibility.Visible;
        EmptyStateTitleText.Text = _showFavorites ? "还没有收藏的主题" : "这里还没有主题";
        EmptyStateBodyText.Text = _showFavorites
            ? "从主题画廊收藏常用主题，它们也会优先出现在主题浮窗中。"
            : "下载官方主题或导入本地主题包，即可开始预览和应用。";
        EmptyStateActionButton.Content = _showFavorites ? "浏览主题画廊" : "获取主题";
    }

    private void EmptyStateAction_Click(object sender, RoutedEventArgs e)
    {
        if (_showFavorites)
        {
            ShowThemes_Click(sender, e);
            return;
        }

        ImportGuide_Click(sender, e);
    }

    private async Task TryResumeAsync(StudioState state)
    {
        var theme = _themes.FirstOrDefault(item =>
            item.CatalogItem.Package?.Manifest.Id == state.ThemeId && item.IsValid);
        if (theme?.CatalogItem.Package is null)
        {
            SetEngineState("上次主题已不在本地库");
            return;
        }

        _lastThemeId = theme.CatalogItem.Package.Manifest.Id;
        SelectTheme(theme);
        if (!state.Enabled)
        {
            SetEngineState("Codex 默认外观");
            SetStatus("上次关闭时使用默认外观，已保留最后运行的主题");
            RefreshQuickSwitchWindow();
            return;
        }

        if ((await ApplyPackageAsync(theme.CatalogItem.Package, true, true, CancellationToken.None)).Succeeded)
        {
            SetStatus($"{theme.Name} 已恢复为上次关闭时运行的主题");
        }
    }

    private ThemeCardModel[] GetQuickSwitchCandidates()
    {
        var favorites = _themes.Where(theme => theme.IsFavorite && theme.IsValid).ToArray();
        return favorites.Length > 0
            ? favorites
            : _themes.Where(theme => theme.IsValid).ToArray();
    }

    private void ShowThemes_Click(object sender, RoutedEventArgs e)
    {
        ShowThemeLibraryPage();
        ShowThemes(PreferredHomeId);
    }

    private void ShowFavorites_Click(object sender, RoutedEventArgs e)
    {
        ShowThemeLibraryPage();
        ShowFavorites();
    }

    private async void ThemeCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: ThemeCardModel theme }) await PreviewThemeAsync(theme);
    }

    private void UpdateBrowseButtons(bool busy = false)
    {
        PreviousThemeButton.IsEnabled = NextThemeButton.IsEnabled =
            !busy && _visibleThemes.Where(theme => theme.IsValid).Skip(1).Any();
    }

    private async void BrowseTheme_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedTheme is null) return;
        var index = _visibleThemes.IndexOf(_selectedTheme);
        if (index < 0) return;
        var count = _visibleThemes.Count;
        var step = sender == PreviousThemeButton ? -1 : 1;
        for (var offset = 1; offset < count; offset++)
        {
            var candidate = _visibleThemes[(index + step * offset + count) % count];
            if (!candidate.IsValid) continue;
            await PreviewThemeAsync(candidate);
            return;
        }
    }

    private async Task PreviewThemeAsync(ThemeCardModel theme)
    {
        SelectTheme(theme);
        if (!theme.IsValid || theme.ThemeId is not { } id || id == _lastChosenThemeId) return;
        var previous = _lastChosenThemeId;
        _lastChosenThemeId = id;
        try
        {
            await SavePreferencesAsync();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            if (_lastChosenThemeId == id) _lastChosenThemeId = previous;
            ShowToast("未能保存上次选择", warning: true);
            LocalLog.Write("Home theme preference failed.", ex);
        }
    }

    private async void FavoriteTheme_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ThemeCardModel theme } || theme.ThemeId is not { Length: > 0 } themeId)
        {
            return;
        }

        theme.IsFavorite = !theme.IsFavorite;
        if (theme.IsFavorite)
        {
            _favoriteThemeIds.Add(themeId);
        }
        else
        {
            _favoriteThemeIds.Remove(themeId);
        }

        try
        {
            await SavePreferencesAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            theme.IsFavorite = !theme.IsFavorite;
            if (theme.IsFavorite) _favoriteThemeIds.Add(themeId);
            else _favoriteThemeIds.Remove(themeId);
            SetStatus($"收藏未保存：{exception.Message}");
            return;
        }
        if (_showFavorites && !theme.IsFavorite)
        {
            ShowFavorites();
        }
        else
        {
            UpdateCategoryButtons();
        }

        StatusText.Text = theme.IsFavorite
            ? $"{theme.Name} 已加入我的收藏"
            : $"{theme.Name} 已移出我的收藏";
        ShowToast(theme.IsFavorite ? $"已收藏「{theme.Name}」" : $"已取消收藏「{theme.Name}」");
        RefreshQuickSwitchWindow();
    }

    private void SelectTheme(ThemeCardModel theme)
    {
        foreach (var item in _themes) item.IsSelected = ReferenceEquals(item, theme);
        _selectedTheme = theme;
        if (!_uiInitialized) return;

        var title = theme.Name.Split('·', 2, StringSplitOptions.TrimEntries);
        SelectedThemeText.Text = title[0];
        HeroSubtitle.Text = title.Length > 1 ? title[1] : "";
        HeroSubtitle.Visibility = title.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
        HeroLabel.Text = theme.ThemeId?.Split('.')[0].ToUpperInvariant() ?? "TESSALUME";
        RefreshHero();
        if (ThemeItems.ItemContainerGenerator.ContainerFromItem(theme) is FrameworkElement card)
            card.BringIntoView();
        ActivateButton.IsEnabled = theme.IsValid;
        DeleteButton.IsEnabled = theme.CanDelete;
        StatusText.Text = theme.IsValid
            ? string.Empty
            : string.Join("；", theme.CatalogItem.Validation.Issues.Select(issue => issue.Message));
        AnimateSelectionDock();
        UpdateVisualAdjustmentControls();
    }

    private async void ImportTheme_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "选择主题文件夹（manifest.json + theme.js）",
            Multiselect = false,
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            await ImportThemeSourceAsync(dialog.FolderName, "文件夹");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            LocalLog.Write("Theme import failed.", exception);
            ShowProductMessage("无法导入主题", exception.Message, ProductDialogKind.Error);
        }
    }

    private async void ImportArchive_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择 Tessalume ZIP 主题包",
            Filter = "Tessalume 主题包 (*.zip)|*.zip",
            CheckFileExists = true,
            Multiselect = false,
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            await ImportArchivePathAsync(dialog.FileName);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            LocalLog.Write("ZIP theme import failed.", exception);
            ShowProductMessage("无法导入 ZIP 主题包", exception.Message, ProductDialogKind.Error);
        }
    }

    private async Task ImportThemeSourceAsync(string sourceDirectory, string sourceKind)
    {
        var loader = new ThemePackageLoader();
        var result = await loader.LoadAsync(sourceDirectory);
        if (result.Package is null)
        {
            throw new InvalidDataException(string.Join(
                Environment.NewLine,
                result.Validation.Issues.Select(issue => $"• {issue.Message}")));
        }

        if (!result.Package.IsAdvanced)
        {
            throw new InvalidDataException("这个主题包不是受支持的沉浸式主题；主题必须包含 theme.js。");
        }

        var destinationDirectory = _layout.ThemesDirectory;
        var destination = Path.Combine(destinationDirectory, result.Package.Manifest.Id);
        var overwrite = false;
        if (Directory.Exists(destination) &&
            !string.Equals(Path.GetFullPath(sourceDirectory), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
        {
            overwrite = await ConfirmThemeOverwriteAsync(loader, destination, result.Package);
            if (!overwrite) return;
        }

        var imported = await new ThemeImporter(loader).ImportAsync(sourceDirectory, destinationDirectory, overwrite);
        _showFavorites = false;
        await ReloadThemesAsync(imported.Manifest.Id);
        StatusText.Text = $"{imported.Manifest.Name} 已加入主题库 · 来源：{sourceKind}";
        ShowToast($"{imported.Manifest.Name} 已加入主题库");
        LocalLog.Write($"Imported theme {imported.Manifest.Id} from {sourceKind}.");
    }

    private async void RefreshThemes_Click(object sender, RoutedEventArgs e)
    {
        await ReloadThemesAsync();
        StatusText.Text = $"本地主题库已刷新，共 {_themes.Count} 个主题";
        ShowToast($"主题库已刷新，共 {_themes.Count} 个主题");
    }

    private async void DeleteTheme_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedTheme is not { } theme)
        {
            return;
        }

        var package = theme.CatalogItem.Package;
        var themeId = package?.Manifest.Id;
        var themeName = theme.Name;
        var state = await _stateStore.LoadAsync();
        var isActive = state?.Enabled == true && themeId is not null &&
            string.Equals(state.ThemeId, themeId, StringComparison.OrdinalIgnoreCase);
        var message = isActive
            ? $"“{themeName}”当前正在使用。删除后将先恢复 Codex 默认外观。\n\n确定永久删除这个本地主题吗？"
            : $"确定永久删除本地主题“{themeName}”吗？\n\n此操作不会删除 Codex 数据，但主题文件夹将从本地库移除。";
        if (!ShowProductConfirmation("删除本地主题", message, "永久删除", dangerous: true))
        {
            return;
        }

        SetBusy(true, "正在删除本地主题…");
        try
        {
            EnsureDeletableThemePath(theme.CatalogItem.Directory);
            if (isActive && state is not null)
            {
                var port = _activePort ?? state.Port;
                if (port > 0 && await _launcher.IsDebugPortReadyAsync(port))
                {
                    await _runtime.RemoveAsync(port);
                }

                await _stateStore.SaveAsync(state with
                {
                    UpdatedAt = DateTimeOffset.Now,
                    Enabled = false,
                });
                SetEngineState("Codex 默认外观");
                _activeThemeId = null;
                UpdateAppliedThemeState();
            }

            Directory.Delete(theme.CatalogItem.Directory, recursive: true);
            if (theme.IsBuiltIn && themeId is not null)
            {
                BuiltInAssetInstaller.MarkDeleted(_layout, themeId);
            }
            var wasChosen = themeId is not null && string.Equals(themeId, _lastChosenThemeId, StringComparison.OrdinalIgnoreCase);
            if (wasChosen) _lastChosenThemeId = null;
            if (themeId is not null &&
                (_favoriteThemeIds.Remove(themeId) | _themeUsage.Remove(themeId) | wasChosen))
            {
                await SavePreferencesAsync();
            }
            _selectedTheme = null;
            await ReloadThemesAsync();
            StatusText.Text = $"{themeName} 已从本地主题库删除";
            ShowToast($"{themeName} 已从本地主题库删除", warning: true);
            LocalLog.Write($"Deleted theme {themeId ?? themeName}.");
            RefreshQuickSwitchWindow();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            LocalLog.Write("Theme deletion failed.", exception);
            StatusText.Text = exception.Message;
            ShowProductMessage("无法删除主题", exception.Message, ProductDialogKind.Error);
        }
        finally
        {
            SetBusy(false, null);
        }
    }

    private void EnsureDeletableThemePath(string themeDirectory)
    {
        var library = Path.GetFullPath(_layout.ThemesDirectory);
        var target = Path.GetFullPath(themeDirectory);
        var relative = Path.GetRelativePath(library, target);
        if (relative is "." or ".." ||
            relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
            Path.IsPathRooted(relative))
        {
            throw new InvalidDataException("主题路径不在本地主题库内，已拒绝删除。");
        }

        if ((File.GetAttributes(target) & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidDataException("符号链接或重解析目录不能通过 Studio 删除。");
        }
    }
}
