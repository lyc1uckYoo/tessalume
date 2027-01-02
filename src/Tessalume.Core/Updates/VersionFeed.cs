using System.Text.Json;
using System.Text.RegularExpressions;

namespace Tessalume.Core.Updates;

public sealed record VersionFeed(JsonElement Application, JsonElement Compatibility)
{
    public IReadOnlyList<JsonElement> History { get; init; } = [];

    private static readonly HttpClient Client = new() { MaxResponseContentBufferSize = 512 * 1024 };

    public static async Task<VersionFeed?> LoadAsync(
        string repository, string dataDirectory, bool automatic, HttpClient? http, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var path = Path.Combine(dataDirectory, "updates", "version.json");
        if (automatic)
        {
            try
            {
                var age = DateTime.UtcNow - File.GetLastWriteTimeUtc(path);
                if (age >= TimeSpan.Zero && age < TimeSpan.FromHours(4) &&
                    Parse(await File.ReadAllBytesAsync(path, token), repository) is { } cached)
                    return cached;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(6));
        try
        {
            var url = $"https://raw.githubusercontent.com/{repository}/main/version.json";
            var bytes = await (http ?? Client).GetByteArrayAsync(url, timeout.Token);
            var feed = Parse(bytes, repository);
            if (feed is null) return null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                await File.WriteAllBytesAsync(path + ".tmp", bytes, token);
                File.Move(path + ".tmp", path, true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return feed;
        }
        catch (Exception e) when (e is HttpRequestException or IOException or JsonException or OperationCanceledException)
        {
            token.ThrowIfCancellationRequested();
            return null;
        }
    }

    private static VersionFeed? Parse(byte[] bytes, string repository)
    {
        using var doc = JsonDocument.Parse(bytes);
        var root = doc.RootElement;
        var releases = $"https://github.com/{repository}/releases";
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("schemaVersion", out var schema) || schema.GetRawText() != "1" ||
            !root.TryGetProperty("application", out var app) ||
            !root.TryGetProperty("compatibility", out var pack) ||
            !Valid(app, "v", "Tessalume.exe") ||
            !Valid(pack, "compat-v", CompatibilityUpdateClient.ArchiveAssetName))
            return null;
        var history = new List<JsonElement>();
        if (root.TryGetProperty("history", out var items) && items.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in items.EnumerateArray())
                if (Valid(item, "v", "Tessalume.exe")) history.Add(item.Clone());
        }
        return new(app.Clone(), pack.Clone()) { History = history };

        bool Valid(JsonElement release, string prefix, string required)
        {
            var tag = Field(release, "tag_name");
            if (!tag.StartsWith(prefix, StringComparison.Ordinal) || !Version.TryParse(tag[prefix.Length..], out _) ||
                Field(release, "html_url") != $"{releases}/tag/{tag}" ||
                release.TryGetProperty("draft", out _) || release.TryGetProperty("prerelease", out _) ||
                !release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
                return false;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var asset in assets.EnumerateArray())
            {
                var name = Field(asset, "name");
                if (!names.Add(name) || !Regex.IsMatch(name, @"\A[A-Za-z0-9][A-Za-z0-9._-]*\z") ||
                    Field(asset, "browser_download_url") != $"{releases}/download/{tag}/{name}" ||
                    !Regex.IsMatch(Field(asset, "digest"), @"\Asha256:[a-fA-F0-9]{64}\z") ||
                    !asset.TryGetProperty("size", out var size) || size.ValueKind != JsonValueKind.Number ||
                    !size.TryGetInt64(out var length) || length <= 0)
                    return false;
            }
            return names.Contains(required);
        }

        static string Field(JsonElement item, string key) =>
            item.ValueKind == JsonValueKind.Object && item.TryGetProperty(key, out var value) &&
            value.ValueKind == JsonValueKind.String ? value.GetString()! : "";
    }
}
