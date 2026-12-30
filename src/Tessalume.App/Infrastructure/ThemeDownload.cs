using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Media.Imaging;
using Tessalume.Core.Themes;

namespace Tessalume.App.Infrastructure;

internal sealed record ThemeDownload(string Id, string Name, long Size, string Sha256)
{
    public string? Thumbnail { get; init; }
    public BitmapImage? Preview
    {
        get
        {
            if (string.IsNullOrEmpty(Thumbnail)) return null;
            using var stream = new MemoryStream(Convert.FromBase64String(Thumbnail));
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = stream;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            return image;
        }
    }

    public string FileName => $"theme-{Id}.zip";
    public string ActionLabel => Size == 0 ? "恢复" : "下载";
    public string DisplaySize => Size == 0 ? "内置 · 离线可用" : $"{Size / 1048576d:F1} MB";

    public static ThemeDownload[] ReadCatalog()
    {
        using var stream = typeof(ThemeDownload).Assembly.GetManifestResourceStream("Tessalume.ThemeCatalog.json");
        return stream is null ? [] : JsonSerializer.Deserialize<ThemeDownload[]>(stream) ?? [];
    }

    private static readonly HttpClient Client = new();

    public async Task InstallAsync(PortableLayout layout, CancellationToken token)
    {
        if (Size == 0)
        {
            token.ThrowIfCancellationRequested();
            await Task.Run(() => BuiltInAssetInstaller.RestoreTheme(layout, Id), token);
            return;
        }

        var local = Path.GetFullPath(Path.Combine(layout.RootDirectory, "..", "theme-packs", FileName));
#if DEBUG
        if (!File.Exists(local)) local = Path.Combine(layout.RootDirectory, "theme-packs", FileName);
#endif
        if (File.Exists(local))
        {
            await using var file = File.OpenRead(local);
            await InstallFromAsync(file, layout.ThemesDirectory, token);
            return;
        }

        var url = $"https://github.com/{BrandInfo.RepositoryOwner}/{BrandInfo.RepositoryName}/releases/download/{BrandInfo.VersionLabel}/{FileName}";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        await using var stream = await Client.GetStreamAsync(url, timeout.Token);
        await InstallFromAsync(stream, layout.ThemesDirectory, timeout.Token);
    }

    internal async Task InstallFromAsync(Stream source, string library, CancellationToken token)
    {
        var path = Path.Combine(Path.GetTempPath(), $"tessalume-{Guid.NewGuid():N}.zip");
        try
        {
            await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true))
            using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                var buffer = new byte[65536];
                int count;
                while ((count = await source.ReadAsync(buffer, token)) > 0)
                {
                    if (output.Position + count > Size) throw new InvalidDataException("主题包超出预期大小。");
                    hash.AppendData(buffer, 0, count);
                    await output.WriteAsync(buffer.AsMemory(0, count), token);
                }
                if (output.Position != Size || !Sha256.Equals(Convert.ToHexString(hash.GetHashAndReset()), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("主题包与当前版本的校验信息不符，请使用同一版本的程序和主题包。");
            }
            using var extraction = await ThemeArchiveExtractor.ExtractAsync(path, token);
            var loader = new ThemePackageLoader();
            var result = await loader.LoadAsync(extraction.ThemeDirectory, token);
            if (result.Package?.Manifest.Id != Id || !result.Validation.IsValid || !result.Package.IsAdvanced)
                throw new InvalidDataException("主题包与目录不匹配。");
            await new ThemeImporter(loader).ImportAsync(extraction.ThemeDirectory, library, false, token);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
