using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media.Imaging;
using Tessalume.Core.Runtime;

namespace Tessalume.App.Features.Personalization;

internal sealed class PersonalImageStore
{
    public const long MaximumImageBytes = 32L * 1024 * 1024;

    internal const long MaximumImagePixels = 64_000_000;

    internal const int MaximumImageDimension = 32_768;

    private static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".png",
            ".jpg",
            ".jpeg",
            ".webp",
            ".gif",
            ".bmp",
        };

    private readonly string _dataDirectory;
    private readonly string _imagesDirectory;

    public PersonalImageStore(string dataDirectory)
    {
        _dataDirectory = Path.GetFullPath(dataDirectory);
        _imagesDirectory = Path.Combine(_dataDirectory, "personalization", "images");
    }

    public const string ImageFilter =
        "图片文件|*.png;*.jpg;*.jpeg;*.jfif;*.jpe;*.webp;*.gif;*.bmp|所有文件|*.*";

    public Task<string> ImportAsync(
        string sourcePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        return Task.Run(() => Import(sourcePath, cancellationToken), cancellationToken);
    }

    private string Import(string sourcePath, CancellationToken cancellationToken)
    {
        // Hold one read handle so the inspected, hashed and saved bytes agree.
        using var input = File.OpenRead(sourcePath);
        if (input.Length is <= 0 or > MaximumImageBytes)
            throw new InvalidDataException("个人图片必须大于 0 B 且不超过 32 MiB。");

        Span<byte> header = stackalloc byte[12];
        var count = input.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
        var extension = DetectExtension(header[..count]);
        input.Position = 0;
        var hash = Convert.ToHexString(SHA256.HashData(input))[..24].ToLowerInvariant();
        cancellationToken.ThrowIfCancellationRequested();
        var name = hash + extension;
        var destination = Path.Combine(_imagesDirectory, name);
        if (File.Exists(destination)) return $"personalization/images/{name}";
        if (extension == ".jpg" && File.Exists(Path.Combine(_imagesDirectory, hash + ".jpeg")))
            return $"personalization/images/{hash}.jpeg";

        input.Position = 0;
        ValidateImage(input, cancellationToken);
        input.Position = 0;
        Directory.CreateDirectory(_imagesDirectory);
        var temporary = destination + $".{Guid.NewGuid():N}.tmp";
        try
        {
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                input.CopyTo(output);
            cancellationToken.ThrowIfCancellationRequested();
            try { File.Move(temporary, destination); }
            catch (IOException) when (File.Exists(destination)) { /* Concurrent import of the same bytes. */ }
            return $"personalization/images/{name}";
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public string? ResolvePath(string? storedPath)
    {
        var value = (storedPath ?? string.Empty).Trim();
        if (value.Length == 0) return null;
        var candidate = Path.IsPathRooted(value)
            ? Path.GetFullPath(value)
            : Path.GetFullPath(Path.Combine(
                _dataDirectory,
                value.Replace('/', Path.DirectorySeparatorChar)));
        var relative = Path.GetRelativePath(_imagesDirectory, candidate);
        if (relative.Equals("..", StringComparison.Ordinal) ||
            relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
            Path.IsPathRooted(relative) ||
            !SupportedExtensions.Contains(Path.GetExtension(candidate)) ||
            !File.Exists(candidate))
        {
            return null;
        }
        return candidate;
    }

    public ThemeVisualSettings ResolveForRuntime(ThemeVisualSettings settings)
    {
        var normalized = settings.Normalize();
        return normalized with
        {
            Light = ResolveMode(normalized.Light),
            Dark = ResolveMode(normalized.Dark),
        };
    }

    private ThemeVisualModeSettings ResolveMode(ThemeVisualModeSettings mode) => mode with
    {
        Hero = ResolveAdjustment(mode.Hero),
        Sidebar = ResolveAdjustment(mode.Sidebar),
        Chat = ResolveAdjustment(mode.Chat),
        TaskLeft = ResolveAdjustment(mode.TaskLeft),
        Memory = ResolveAdjustment(mode.Memory),
        TaskRightSecondary = ResolveAdjustment(mode.TaskRightSecondary),
        TaskRightPrimary = ResolveAdjustment(mode.TaskRightPrimary),

    };

    private ThemeArtworkAdjustment ResolveAdjustment(ThemeArtworkAdjustment adjustment) =>
        adjustment with { CustomImagePath = ResolvePath(adjustment.CustomImagePath) };

    private static string DetectExtension(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return ".png";
        if (header.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })) return ".jpg";
        if (header.StartsWith("RIFF"u8) && header.Length >= 12 && header[8..].StartsWith("WEBP"u8)) return ".webp";
        if (header.StartsWith("GIF87a"u8) || header.StartsWith("GIF89a"u8)) return ".gif";
        if (header.StartsWith("BM"u8)) return ".bmp";
        throw new InvalidDataException("无法识别图片内容，请选择 PNG、JPEG、WebP、GIF 或 BMP 图片。");
    }

    private static void ValidateImage(Stream stream, CancellationToken cancellationToken)
    {
        try
        {
            ValidateDecodableImage(stream, cancellationToken);
        }
        catch (Exception exception) when (exception is
            FileFormatException or
            InvalidOperationException or
            NotSupportedException or
            COMException or
            OutOfMemoryException)
        {
            throw new InvalidDataException(
                "图片无法安全解码，请换用有效且尺寸合理的 PNG、JPG、WebP、GIF 或 BMP 图片。",
                exception);
        }
    }

    private static void ValidateDecodableImage(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var decoder = BitmapDecoder.Create(
            stream,
            BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.DelayCreation,
            BitmapCacheOption.OnDemand);
        if (decoder.Frames.Count == 0)
        {
            throw new InvalidDataException("图片不包含可解码的画面。");
        }

        var frame = decoder.Frames[0];
        var width = frame.PixelWidth;
        var height = frame.PixelHeight;
        if (width <= 0 || height <= 0 ||
            width > MaximumImageDimension || height > MaximumImageDimension ||
            (long)width * height > MaximumImagePixels)
        {
            throw new InvalidDataException(
                $"图片像素尺寸过大；单边不得超过 {MaximumImageDimension:N0} px，" +
                $"总像素不得超过 {MaximumImagePixels:N0}。"
            );
        }

        var bytesPerPixel = Math.Max(1, (frame.Format.BitsPerPixel + 7) / 8);
        var probe = new byte[bytesPerPixel];
        frame.CopyPixels(new Int32Rect(0, 0, 1, 1), probe, bytesPerPixel, 0);
        cancellationToken.ThrowIfCancellationRequested();
    }
}
