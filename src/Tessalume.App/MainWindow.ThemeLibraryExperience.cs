using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Tessalume.App.Infrastructure;
using Tessalume.App.Models;
using Tessalume.Core.Themes;

namespace Tessalume.App;

public partial class MainWindow
{
    private IEnumerable<ThemeCardModel> OrderThemeSource(IEnumerable<ThemeCardModel> source) =>
        _themeLibrarySort switch
        {
            ThemeLibraryState.RecentSort => source
                .OrderBy(theme => theme.ThemeId is not null && _themeUsage.ContainsKey(theme.ThemeId) ? 0 : 1)
                .ThenByDescending(theme => theme.ThemeId is not null && _themeUsage.TryGetValue(theme.ThemeId, out var usage)
                    ? usage.LastUsedAt
                    : DateTimeOffset.MinValue)
                .ThenBy(theme => theme.Name, StringComparer.CurrentCultureIgnoreCase),
            ThemeLibraryState.NameSort => source
                .OrderBy(theme => theme.Name, StringComparer.CurrentCultureIgnoreCase),
            _ => source,
        };

    private async void ThemeSortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_uiInitialized || ThemeSortComboBox.SelectedValue is not string selected) return;
        var normalized = ThemeLibraryState.NormalizeSort(selected);
        if (string.Equals(_themeLibrarySort, normalized, StringComparison.OrdinalIgnoreCase)) return;

        var previous = _themeLibrarySort;
        _themeLibrarySort = normalized;
        ApplyThemeLibraryFilter();
        try
        {
            await SavePreferencesAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            if (_themeLibrarySort != normalized) return;
            _themeLibrarySort = previous;
            ThemeSortComboBox.SelectedValue = previous;
            ApplyThemeLibraryFilter();
            SetStatus($"排序未保存：{exception.Message}");
        }
    }

    private async Task RecordThemeUsageAsync(string themeId)
    {
        if (string.IsNullOrWhiteSpace(themeId)) return;
        var normalizedId = themeId.Trim();
        var previousCount = _themeUsage.TryGetValue(normalizedId, out var current)
            ? current.UseCount
            : 0;
        _themeUsage[normalizedId] = new ThemeUsageRecord
        {
            ThemeId = normalizedId,
            LastUsedAt = DateTimeOffset.Now,
            UseCount = previousCount == int.MaxValue ? int.MaxValue : previousCount + 1,
        };

        foreach (var stale in _themeUsage.Values
                     .OrderByDescending(record => record.LastUsedAt)
                     .Skip(100)
                     .Select(record => record.ThemeId)
                     .ToArray())
        {
            _themeUsage.Remove(stale);
        }

        await SavePreferencesAsync();
        if (_uiInitialized &&
            _currentRoute == Features.Navigation.AppRoute.ThemeLibrary &&
            string.Equals(_themeLibrarySort, ThemeLibraryState.RecentSort, StringComparison.OrdinalIgnoreCase))
        {
            ApplyThemeLibraryFilter(themeId);
        }
    }

    private void ThemeLibraryPage_DragOver(object sender, DragEventArgs e)
    {
        var valid = TryGetSingleDropPath(e.Data, out _);
        e.Effects = valid ? DragDropEffects.Copy : DragDropEffects.None;
        ThemeDropOverlay.Visibility = valid ? Visibility.Visible : Visibility.Collapsed;
        e.Handled = true;
    }

    private void ThemeLibraryPage_DragLeave(object sender, DragEventArgs e)
    {
        ThemeDropOverlay.Visibility = Visibility.Collapsed;
        e.Handled = true;
    }

    private async void ThemeLibraryPage_Drop(object sender, DragEventArgs e)
    {
        ThemeDropOverlay.Visibility = Visibility.Collapsed;
        e.Handled = true;
        if (!TryGetSingleDropPath(e.Data, out var path))
        {
            ShowProductMessage(
                "无法识别拖入内容",
                "请一次拖入一个主题文件夹或 ZIP 压缩包。",
                ProductDialogKind.Warning);
            return;
        }

        try
        {
            switch (ThemeLibraryState.ClassifyImportSource(path))
            {
                case ThemeImportSourceKind.Directory:
                    await ImportThemeSourceAsync(path, "拖放文件夹");
                    break;
                case ThemeImportSourceKind.ZipArchive:
                    await ImportArchivePathAsync(path, "拖放 ZIP");
                    break;
                default:
                    ShowProductMessage(
                        "不支持这个文件",
                        "主题库只接受包含 manifest.json 的主题文件夹或 .zip 主题包。",
                        ProductDialogKind.Warning);
                    break;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            LocalLog.Write("Dropped theme import failed.", exception);
            ShowProductMessage("无法导入拖入的主题", exception.Message, ProductDialogKind.Error);
        }
    }

    private static bool TryGetSingleDropPath(IDataObject data, out string path)
    {
        path = string.Empty;
        if (!data.GetDataPresent(DataFormats.FileDrop) ||
            data.GetData(DataFormats.FileDrop) is not string[] { Length: 1 } paths ||
            string.IsNullOrWhiteSpace(paths[0]))
        {
            return false;
        }

        path = paths[0];
        return ThemeLibraryState.ClassifyImportSource(path) != ThemeImportSourceKind.Unsupported;
    }

    private async Task ImportArchivePathAsync(string archivePath, string sourceKind = "ZIP")
    {
        using var extraction = await ThemeArchiveExtractor.ExtractAsync(archivePath);
        await ImportThemeSourceAsync(extraction.ThemeDirectory, sourceKind);
    }

    private async Task<bool> ConfirmThemeOverwriteAsync(
        ThemePackageLoader loader,
        string destination,
        ThemePackage incoming)
    {
        var currentResult = await loader.LoadAsync(destination);
        var current = currentResult.Package?.Manifest;
        var currentName = current?.Name ?? Path.GetFileName(destination);
        var message = $"要用「{incoming.Manifest.Name}」替换本地的「{currentName}」吗？\n\n" +
                      "将覆盖该主题的文件，保留收藏和本地图像设置。";
        return ShowProductConfirmation("替换本地主题", message, "替换主题", true);
    }
}
