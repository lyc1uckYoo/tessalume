using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
internal static partial class TestSuite
{
    private static void ArrangeMainSurface(MainWindow window, Size? requestedSize = null)
    {
        var surface = window.Content as FrameworkElement
            ?? throw new InvalidOperationException("Main window content is unavailable.");
        var size = requestedSize ?? new Size(1280, 820);
        surface.Measure(size);
        surface.Arrange(new Rect(size));
        surface.UpdateLayout();
    }

    private static void EnsureButtonContentFits(
        System.Windows.Controls.Button button,
        double minimumHeight,
        string surface)
    {
        if (button.ActualHeight < minimumHeight || button.ActualWidth <= 0)
        {
            throw new InvalidOperationException(
                $"{surface} action '{button.Name}' has no usable layout at the minimum product width.");
        }

        FrameworkElement content = button.Content switch
        {
            FrameworkElement element => element,
            string text => new TextBlock
            {
                Text = text,
                FontFamily = button.FontFamily,
                FontSize = button.FontSize,
                FontWeight = button.FontWeight,
            },
            _ => new Border(),
        };
        content.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var available = button.ActualWidth - button.Padding.Left - button.Padding.Right -
            button.BorderThickness.Left - button.BorderThickness.Right - 4;
        if (content.DesiredSize.Width > available + 0.5)
        {
            throw new InvalidOperationException(
                $"{surface} action '{button.Name}' clips {content.DesiredSize.Width:0.#} DIPs of content " +
                $"into {available:0.#} available DIPs.");
        }
    }

    private static void CompletePageAnimation(FrameworkElement page)
    {
        page.BeginAnimation(UIElement.OpacityProperty, null);
        page.Opacity = 1;
        if (page.RenderTransform is System.Windows.Media.TranslateTransform translate)
        {
            translate.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, null);
            translate.Y = 0;
        }
    }

    private static void SaveWindowContent(MainWindow window, string path)
    {
        var surface = window.Content as FrameworkElement
            ?? throw new InvalidOperationException("Main window content is unavailable.");
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        var width = Math.Max(1, (int)Math.Ceiling(surface.ActualWidth));
        var height = Math.Max(1, (int)Math.Ceiling(surface.ActualHeight));
        var bitmap = new RenderTargetBitmap(
            width,
            height,
            96,
            96,
            System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(surface);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(fullPath);
        encoder.Save(stream);
    }
}
