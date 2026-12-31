using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Tessalume.App;

public partial class FirstRunWindow : Window
{
    private FirstRunWindow(bool darkMode, bool codexInstalled)
    {
        InitializeComponent();
        ProductDialogWindow.ApplyTheme(Resources, darkMode);
        if (codexInstalled)
        {
            CodexStatusText.Text = "已检测到 Codex Desktop";
            CodexStatusHintText.Text = "首次应用时如需重启 Codex，会先请你确认。";
            CodexStatusDot.Fill = Brush(darkMode ? "#55D6A6" : "#24B987");
        }
        else
        {
            CodexStatusText.Text = "暂未检测到 Codex Desktop";
            CodexStatusHintText.Text = "你可以先浏览主题，安装 Windows 版 Codex 后再应用。";
            CodexStatusDot.Fill = Brush(darkMode ? "#F1B85B" : "#D88A24");
        }

        Loaded += (_, _) => ContinueButton.Focus();
    }

    public static bool Show(Window owner, bool darkMode, bool codexInstalled)
    {
        var window = new FirstRunWindow(darkMode, codexInstalled);
        ProductDialogWindow.AssignOwnerIfShown(window, owner);
        return window.ShowDialog() == true;
    }

    private static SolidColorBrush Brush(string color) =>
        new((Color)ColorConverter.ConvertFromString(color));

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            DragMove();
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
        }
    }

    private void Continue_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void Exit_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
