using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Tessalume.Core.Pets;

namespace Tessalume.App.Features.Pets;

public partial class PetGalleryView : UserControl
{
    private IReadOnlyList<PetGalleryCardViewModel> _cards = [];

    internal static PetGalleryCardViewModel[] PrepareCards(
        IReadOnlyList<PetGalleryEntry> entries, CancellationToken token)
    {
        var cards = new PetGalleryCardViewModel[entries.Count];
        for (var index = 0; index < entries.Count; index++)
        {
            token.ThrowIfCancellationRequested();
            cards[index] = PetGalleryCardViewModel.Create(entries[index]);
        }
        return cards;
    }

    public PetGalleryView()
    {
        InitializeComponent();
    }

    internal event EventHandler<PetGalleryEntry>? EntryRequested;

    internal event EventHandler? RefreshRequested;

    internal void ShowLoading()
    {
        GalleryCountText.Text = "正在扫描…";
        GalleryItems.ItemsSource = null;
        GallerySection.Visibility = Visibility.Collapsed;
        EmptyState.Visibility = Visibility.Collapsed;
    }

    internal void Render(PetGallerySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _cards = snapshot.Cards ?? PrepareCards(snapshot.Entries, CancellationToken.None);
        GalleryCountText.Text = $"{_cards.Count} 个角色伙伴";
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var query = SearchBox.Text.Trim();
        var cards = query.Length == 0 ? _cards : _cards.Where(card =>
            card.DisplayName.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
            card.Entry.PetId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            card.Description.Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToArray();

        GalleryItems.ItemsSource = cards;
        GallerySectionTitle.Text = query.Length == 0 ? "全部伙伴" : "搜索结果";
        ClearSearchButton.Visibility = SearchBox.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        EmptyTitle.Text = _cards.Count == 0 ? "还没有宠物" : "没有匹配的宠物";
        EmptyHint.Text = _cards.Count == 0
            ? "将宠物包放入应用的 pets 目录，然后点击刷新资源。"
            : "清除搜索内容后查看全部角色伙伴。";
        FilteredCountText.Text = $"{cards.Count} 个结果";
        GallerySection.Visibility = cards.Count == 0
            ? Visibility.Collapsed
            : Visibility.Visible;
        EmptyState.Visibility = cards.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void GalleryGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged && sender is System.Windows.Controls.Primitives.UniformGrid grid)
            grid.Columns = e.NewSize.Width switch { < 660 => 1, < 1000 => 2, _ => 3 };
    }

    private void PetCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: PetGalleryEntry entry } && entry.CanOpen)
        {
            EntryRequested?.Invoke(this, entry);
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
        ApplyFilter();
    }

    private void ClearSearch_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Clear();
        SearchBox.Focus();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) =>
        RefreshRequested?.Invoke(this, EventArgs.Empty);
}

internal sealed record PetGalleryCardViewModel(
    PetGalleryEntry Entry,
    BitmapImage? CoverImage)
{
    public string DisplayName => Entry.DisplayName;

    public string Description => Entry.Description;

    public string SourceBadge => Entry.SourceBadge;

    public string VersionText => $"v{Entry.Version}";

    public string ActionSummary => $"{Entry.PreviewFrames.Count} 个动作";

    public string ValidationText => Entry.UsesLastGoodPreview
        ? "资源更新中，暂时显示上一组完整预览"
        : Entry.IsValid
            ? "资源完整，已通过本机校验"
            : Entry.HealthMessage;

    public string FooterText => Entry.UsesLastGoodPreview
        ? "等待资源写入完成"
        : $"更新于 {Entry.LastUpdated.ToLocalTime():MM-dd HH:mm}";

    public string ActionText => Entry.CanOpen ? "查看并安装" : "资源不可用";

    public string AutomationName => $"查看{Entry.DisplayName}{Entry.SourceBadge}";

    public bool CanOpen => Entry.CanOpen;

    public static PetGalleryCardViewModel Create(PetGalleryEntry entry) =>
        new(entry, LoadCover(entry.CoverPreview?.RuntimeSpritesheetPath, atlas: true)
                   ?? LoadCover(entry.CoverPreview?.FilePath, atlas: false));

    private static BitmapImage? LoadCover(string? path, bool atlas)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            // The first idle cell carries real alpha; preview GIFs may have a baked background.
            if (atlas)
                image.SourceRect = new Int32Rect(0, 0, PetPackageContract.CellWidth, PetPackageContract.CellHeight);
            else
                image.DecodePixelWidth = 320;
            using var stream = File.OpenRead(path);
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or NotSupportedException or
            ArgumentException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }
}
