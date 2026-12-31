using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Tessalume.App.Features.Personalization.ArtworkWorkbench.Infrastructure;

namespace Tessalume.App;

public partial class MainWindow
{
    private readonly ArtworkPreviewImageCache _heroCache = new(2, 16 * 1024 * 1024);
    private CancellationTokenSource? _heroLoad;
    internal Task HeroReady { get; private set; } = Task.CompletedTask;

    private void RefreshHero()
    {
        _heroLoad?.Cancel();
        if (!_uiInitialized) return;
        var theme = _selectedTheme ?? GetVisualAdjustmentTheme();
        var brush = new ImageBrush
        {
            Stretch = Stretch.UniformToFill,
            AlignmentX = theme?.PreviewAlignmentX ?? AlignmentX.Center,
            AlignmentY = AlignmentY.Top,
        };
        if (theme is not null)
            BindingOperations.SetBinding(brush, ImageBrush.ImageSourceProperty,
                new Binding(nameof(Models.ThemeCardModel.Preview)) { Source = theme });
        HeroSurface.Fill = brush;
        HeroReady = Task.CompletedTask;
        var package = theme?.CatalogItem.Package;
        if (package is null || !package.AssetPaths.TryGetValue(_darkMode ? "chat-dark" : "chat-light", out var path))
            return;

        _heroLoad = new CancellationTokenSource();
        HeroReady = LoadHeroAsync(path, brush, _heroLoad);
    }

    private async Task LoadHeroAsync(string path, ImageBrush brush, CancellationTokenSource request)
    {
        try
        {
            var image = await _heroCache.LoadAsync(path, 1600, request.Token);
            if (!request.IsCancellationRequested && _disposeStarted == 0)
                brush.ImageSource = image;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or FormatException or NotSupportedException or ArgumentException or OperationCanceledException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            // Keep the catalog preview when the full artwork cannot be decoded.
        }
        finally
        {
            if (_heroLoad == request) _heroLoad = null;
            request.Dispose();
        }
    }

    private void MinimizeShell_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void CloseShell_Click(object sender, RoutedEventArgs e) => Close();

    public const double PreviewStep = 134;

    private void FilmstripHost_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var count = Math.Floor(e.NewSize.Width / PreviewStep);
        Filmstrip.Width = count > 0 ? count * PreviewStep : e.NewSize.Width;
    }

    private void PreviousPage_Click(object sender, RoutedEventArgs e) => Filmstrip.PageLeft();

    private void NextPage_Click(object sender, RoutedEventArgs e) => Filmstrip.PageRight();

    private void Filmstrip_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        PreviousPageButton.IsEnabled = e.HorizontalOffset > 0.5;
        NextPageButton.IsEnabled = e.HorizontalOffset + 0.5 < Filmstrip.ScrollableWidth;
        var available = FilmstripHost.ActualWidth + PreviousPageButton.DesiredSize.Width + NextPageButton.DesiredSize.Width;
        PreviousPageButton.Visibility = e.ExtentWidth > available + 0.5
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Filmstrip_Wheel(object sender, MouseWheelEventArgs e)
    {
        Filmstrip.ScrollToHorizontalOffset(Filmstrip.HorizontalOffset - Math.Sign(e.Delta) * PreviewStep);
        e.Handled = true;
    }
}
