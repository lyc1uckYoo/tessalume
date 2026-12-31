using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Tessalume.App;

public enum ProductDialogKind
{
    Information,
    Warning,
    Error,
    Confirmation,
}

public partial class ProductDialogWindow : Window
{
    internal ProductDialogWindow(
        string title,
        string message,
        ProductDialogKind kind,
        bool darkMode,
        string confirmText,
        string? cancelText,
        bool dangerous)
    {
        InitializeComponent();
        ApplyTheme(Resources, darkMode);
        Title = title;
        DialogTitleText.Text = title;
        DialogMessageText.Text = message;
        var isLongMessage = message.Length > 360 || message.Count(character => character == '\n') > 7;
        Width = Math.Min(
            isLongMessage ? 520 : 440,
            Math.Max(360, SystemParameters.WorkArea.Width - 32));
        MaxHeight = Math.Min(620, Math.Max(320, SystemParameters.WorkArea.Height - 32));
        ConfirmButton.Content = confirmText;
        CancelButton.Content = cancelText ?? "取消";
        CancelButton.Visibility = cancelText is null ? Visibility.Collapsed : Visibility.Visible;

        var (symbol, color) = (dangerous ? ProductDialogKind.Warning : kind) switch
        {
            ProductDialogKind.Error => ("M13,13 L21,21 M21,13 L13,21", darkMode ? "#FF96A5" : "#B32A48"),
            ProductDialogKind.Warning => ("M17,10 V18 M17,22 V23", darkMode ? "#FFD28D" : "#995000"),
            ProductDialogKind.Information => ("M17,11 V12 M15,16 H17 V23 M15,23 H19", darkMode ? "#94D6FF" : "#185F91"),
            _ => ("M11,17 L15,21 23,13", darkMode ? "#89F5DF" : "#006B65"),
        };
        DialogIcon.Data = Geometry.Parse(symbol);
        Resources["DialogSymbolBrush"] = Brush(color);

        if (dangerous)
        {
            ConfirmButton.Background = Brush("#B52B48");
            ConfirmButton.Foreground = Brushes.White;
            ConfirmButton.IsDefault = false;
            CancelButton.IsDefault = true;
            Loaded += (_, _) => CancelButton.Focus();
        }
    }

    public static bool Confirm(
        Window? owner,
        string title,
        string message,
        string confirmText = "确认",
        string cancelText = "取消",
        bool dangerous = false,
        bool darkMode = false)
    {
        var dialog = new ProductDialogWindow(
            title,
            message,
            ProductDialogKind.Confirmation,
            darkMode,
            confirmText,
            cancelText,
            dangerous);
        AssignOwnerIfShown(dialog, owner);
        return dialog.ShowDialog() == true;
    }

    public static void ShowMessage(
        Window? owner,
        string title,
        string message,
        ProductDialogKind kind = ProductDialogKind.Information,
        bool darkMode = false)
    {
        var dialog = new ProductDialogWindow(
            title,
            message,
            kind,
            darkMode,
            "知道了",
            null,
            false);
        AssignOwnerIfShown(dialog, owner);
        dialog.ShowDialog();
    }

    internal static void AssignOwnerIfShown(Window dialog, Window? owner)
    {
        if (owner is not null && PresentationSource.FromVisual(owner) is not null)
        {
            dialog.Owner = owner;
        }
    }

    internal static void ApplyTheme(ResourceDictionary resources, bool darkMode)
    {
        resources["DialogSurfaceBrush"] = Brush(darkMode ? "#152332" : "#F9FBFD");
        resources["DialogSurfaceAltBrush"] = Brush(darkMode ? "#203244" : "#EDF2F6");
        resources["DialogBorderBrush"] = Brush(darkMode ? "#42586A" : "#CFDBE3");
        resources["DialogActionTextBrush"] = darkMode ? Brush("#092536") : Brushes.White;
        resources["DialogTextBrush"] = Brush(darkMode ? "#EFF8F8" : "#17262E");
        resources["DialogMutedBrush"] = Brush(darkMode ? "#C4D4E2" : "#405567");
        resources["DialogAccentBrush"] = Brush(darkMode ? "#89F5DF" : "#096C68");
        resources["DialogAccentSoftBrush"] = Brush(darkMode ? "#23394A" : "#E6F1F4");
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

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
