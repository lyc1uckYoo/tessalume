using System.Windows;
using System.Windows.Input;
using Tessalume.App.Infrastructure;

namespace Tessalume.App;

public partial class ThemeQuickSwitchWindow
{
    private void Home_Click(object sender, RoutedEventArgs e)
    {
        _showHome();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        _closeAndShowHome();
    }

    internal QuickBarPosition? SavedPosition { get; set; }
    internal event Action<QuickBarPosition>? DragCompleted;

    private void WindowDrag_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Buttons handle the press before it bubbles to the bar.
        if (e.LeftButton != MouseButtonState.Pressed || e.Source is System.Windows.Controls.Primitives.ButtonBase)
            return;

        e.Handled = true;
        var origin = new Point(Left, Top);
        DragMove();
        if (Left == origin.X && Top == origin.Y) return;
        SavedPosition = new QuickBarPosition(Left, Top);
        DragCompleted?.Invoke(SavedPosition);
    }

    private void RestorePosition()
    {
        if (SavedPosition is { } position)
        {
            var desktop = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
            var visible = Rect.Intersect(desktop, new Rect(position.Left, position.Top, ActualWidth, ActualHeight));
            if (visible.Width >= 80 && visible.Height >= 32)
            {
                Left = position.Left;
                Top = position.Top;
                return;
            }
        }

        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - ActualWidth) / 2;
        Top = area.Top + 18;
    }
}
