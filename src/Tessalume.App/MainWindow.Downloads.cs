using System.IO;
using System.Windows;
using System.Windows.Controls;
using Tessalume.App.Infrastructure;

namespace Tessalume.App;

public partial class MainWindow
{
    private ThemeDownload[]? _catalog;
    private CancellationTokenSource? _downloadCancellation;

    private void DownloadGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var grid = (System.Windows.Controls.Primitives.UniformGrid)sender;
        grid.Columns = Math.Max(1, (int)(e.NewSize.Width / 270));
    }

    private void RefreshDownloads()
    {
        if (_downloadCancellation != null) return;
        _catalog ??= ThemeDownload.ReadCatalog();
        DownloadPanel.Visibility = _catalog.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        var installed = _themes.Select(t => t.ThemeId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = _catalog.Where(t => !installed.Contains(t.Id)).ToArray();
        DownloadList.ItemsSource = missing;
        DownloadAllButton.Visibility = missing.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        DownloadsComplete.Visibility = missing.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        DownloadAllButton.IsEnabled = missing.Length != 0;
        DownloadSummary.Text = missing.Length == 0 ? "官方主题" :
            $"可下载 {missing.Length} 款 · 共 {missing.Sum(t => t.Size) / 1048576d:F1} MB";
    }

    private void StopDownloads_Click(object sender, RoutedEventArgs e) => _downloadCancellation?.Cancel();

    private async void Download_Click(object sender, RoutedEventArgs e)
    {
        if (_downloadCancellation != null) return;
        ThemeDownload[] queue = sender is Button { Tag: ThemeDownload item }
            ? [item] : (ThemeDownload[])DownloadList.ItemsSource;
        using var cancellation = _downloadCancellation = new();
        DownloadAllButton.Visibility = Visibility.Collapsed;
        StopDownloads.Visibility = Visibility.Visible;
        DownloadList.IsEnabled = DownloadAllButton.IsEnabled = false;
        var installed = 0;
        var failed = 0;
        string? firstFailure = null;
        var completed = 0;
        try
        {
            DownloadSummary.Text = $"正在下载并校验 · 0 / {queue.Length}";
            IProgress<int> progress = new Progress<int>(done =>
            {
                if (_downloadCancellation == cancellation)
                    DownloadSummary.Text = $"正在下载并校验 · {done} / {queue.Length}";
            });
            await Parallel.ForEachAsync(queue, new ParallelOptions
            {
                MaxDegreeOfParallelism = queue.Any(t => t.Size == 0) ? 1 : 2,
                CancellationToken = cancellation.Token,
            }, async (theme, token) =>
            {
                try
                {
                    await theme.InstallAsync(_layout, token);
                    Interlocked.Increment(ref installed);
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    LocalLog.Write($"Download failed: {theme.Id}", ex);
                    var reason = ex switch
                    {
                        InvalidDataException => ex.Message,
                        OperationCanceledException => "下载超时，请重试。",
                        System.Net.Http.HttpRequestException { StatusCode: { } code } => $"服务器返回 HTTP {(int)code}。",
                        System.Net.Http.HttpRequestException => "无法连接下载服务器。",
                        UnauthorizedAccessException => "没有主题目录的写入权限。",
                        _ => "安装失败，详情见日志。",
                    };
                    Interlocked.CompareExchange(ref firstFailure, $"{theme.Name}：{reason}", null);
                    Interlocked.Increment(ref failed);
                }
                progress.Report(Interlocked.Increment(ref completed));
            });
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        finally
        {
            try
            {
                if (_disposeStarted == 0 && (installed > 0 || cancellation.IsCancellationRequested))
                    await ReloadThemesAsync();
            }
            catch (Exception ex)
            {
                LocalLog.Write("Reload after download failed.", ex);
                ShowToast("请手动刷新主题库。");
            }
            _downloadCancellation = null;
            DownloadList.IsEnabled = true;
            StopDownloads.Visibility = Visibility.Collapsed;
            RefreshDownloads();
            if (failed > 0 || (cancellation.IsCancellationRequested && installed < queue.Length))
                DownloadSummary.Text = $"已安装 {installed} 款 · " + (failed > 0
                    ? $"{failed} 款失败。{firstFailure}"
                    : "已取消，其余主题可稍后继续下载。");
            else ShowToast($"已安装 {installed} 款主题");
        }
    }
}
