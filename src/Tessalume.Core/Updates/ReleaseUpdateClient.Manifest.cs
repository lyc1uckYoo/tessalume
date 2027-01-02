using System.Security.Cryptography;
using System.Text.Json;
using Tessalume.Core.Updates.Delta;

namespace Tessalume.Core.Updates;

public sealed partial class ReleaseUpdateClient
{
    // Traverse strictly decreasing versions. Each suffix is keyed by the exact EXE it needs.
    private async Task<ReleaseUpdate?> PlanUpdateAsync(
        JsonElement root, IReadOnlyList<JsonElement>? history, CancellationToken token)
    {
        var metadata = await ReadReleaseAsync(root, token);
        if (metadata is null) return null;
        var latest = metadata.Release;
        var current = _currentVersion.ToString();
        var paths = new Dictionary<(string Version, string Hash), DeltaStep[]>();
        var reason = "没有匹配当前版本且小于完整包的增量路径";
        await ExtendAsync(metadata, []);
        if ((history is null || history.Count == 0) && paths.Keys.Any(k => k.Version != current))
        {
            try
            {
                using var request = CreateRequest(new Uri(_latestReleaseUri, "../releases?per_page=100"));
                using var response = await _httpClient.SendAsync(request, token);
                response.EnsureSuccessStatusCode();
                using var list = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(token), cancellationToken: token);
                history = list.RootElement.EnumerateArray().Select(x => x.Clone()).ToArray();
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException or InvalidOperationException or OperationCanceledException)
            {
                token.ThrowIfCancellationRequested();
                reason = "无法获取历史版本清单";
            }
        }
        token.ThrowIfCancellationRequested();
        var candidates = new SortedDictionary<Version, JsonElement>();
        foreach (var item in history ?? [])
        {
            if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("tag_name", out var tag) &&
                tag.ValueKind == JsonValueKind.String && TryParseVersion(tag.GetString()!, out var v) &&
                v > _currentVersion && v < latest.Version &&
                (!item.TryGetProperty("prerelease", out var pre) || pre.ValueKind == JsonValueKind.False) &&
                (!item.TryGetProperty("draft", out var draft) || draft.ValueKind == JsonValueKind.False))
                candidates[v] = item;
        }
        foreach (var (version, item) in candidates.Reverse())
        {
            if (!paths.Keys.Any(k => k.Version == version.ToString())) continue;
            try
            {
                var previous = await ReadReleaseAsync(item, token);
                if (previous != null && paths.TryGetValue((version.ToString(), previous.Release.Sha256), out var suffix))
                    await ExtendAsync(previous, suffix);
            }
            catch (Exception ex) when (ex is InvalidDataException or HttpRequestException or InvalidOperationException or IOException or OperationCanceledException)
            {
                token.ThrowIfCancellationRequested();
                reason = $"历史版本 {version} 信息不可用";
            }
        }
        if (paths.Keys.Any(k => k.Version == current))
        {
            try
            {
                var hash = await BinaryDeltaCodec.ComputeSha256Async(_currentExecutablePath, token);
                if (paths.TryGetValue((current, hash), out var steps)) return latest with { Steps = steps };
                reason = "当前程序与官方版本的 SHA-256 不一致";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                reason = "无法读取当前程序的校验值";
            }
        }
        return latest with { FullDownloadReason = reason };

        async Task ExtendAsync(ReleaseMetadata source, DeltaStep[] suffix)
        {
            var (target, assets) = source;
            if (!assets.TryGetValue(UpdateDeltaManifest.FileName, out var manifest)) return;
            var tailSize = suffix.Sum(step => step.Asset.DownloadSize);
            try
            {
                var edges = await ReadDeltasAsync(target, manifest, assets, token);
                foreach (var edge in edges)
                {
                    var size = tailSize + edge.DownloadSize;
                    var key = (edge.FromVersion, edge.FromSha256);
                    if (size >= latest.DownloadSize ||
                        paths.TryGetValue(key, out var best) && best.Sum(step => step.Asset.DownloadSize) <= size)
                        continue;
                    paths[key] = [new DeltaStep(edge, target.Version.ToString(), target.DownloadSize, target.Sha256), .. suffix];
                }
            }
            catch (Exception ex) when (ex is JsonException or InvalidDataException or IOException or HttpRequestException or InvalidOperationException or OperationCanceledException)
            {
                token.ThrowIfCancellationRequested();
                reason = $"{target.VersionLabel} 增量清单获取或校验失败（{ex.GetType().Name}）";
            }
        }
    }

    private async Task<List<ReleaseDeltaAsset>> ReadDeltasAsync(
        ReleaseUpdate release, JsonElement manifestAsset, Dictionary<string, JsonElement> assetsByName,
        CancellationToken cancellationToken)
    {
        JsonElement? checksumAsset = assetsByName.TryGetValue("SHA256SUMS.txt", out var sums) ? sums : null;
        var manifestSize = ReadBoundedAssetSize(manifestAsset, MaximumManifestBytes, "增量更新清单");
        var manifestSha256 = await ResolveAssetSha256Async(
            manifestAsset,
            checksumAsset,
            UpdateDeltaManifest.FileName,
            cancellationToken);
        var manifestBytes = await DownloadSmallVerifiedAssetAsync(
            RequiredHttpsUri(manifestAsset, "browser_download_url"),
            manifestSize,
            manifestSha256,
            cancellationToken);
        var manifest = JsonSerializer.Deserialize<UpdateDeltaManifest>(
            manifestBytes,
            UpdateDeltaManifest.JsonOptions);
        if (manifest is null || string.IsNullOrEmpty(manifest.TargetVersion) || manifest.SchemaVersion != UpdateDeltaManifest.CurrentSchemaVersion ||
            !string.Equals(
                NormalizeVersionLabel(manifest.TargetVersion),
                NormalizeVersionLabel(release.VersionLabel),
                StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                manifest.TargetFileName,
                UpdateDeltaManifest.TargetExecutableName,
                StringComparison.Ordinal) ||
            manifest.TargetSize != release.DownloadSize ||
            !string.Equals(manifest.TargetSha256, release.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("增量清单与目标不一致。");
        }

        var results = new List<ReleaseDeltaAsset>();
        foreach (var match in manifest.Deltas ?? [])
        {
            if (match is null || string.IsNullOrEmpty(match.FromVersion) ||
                !TryParseVersion(match.FromVersion, out var from) || from < _currentVersion || from >= release.Version)
                continue;
            if (!string.Equals(match.Algorithm, UpdateDeltaEntry.SupportedAlgorithm, StringComparison.Ordinal) ||
                !IsValidSha256(match.FromSha256) ||
                !IsValidSha256(match.AssetSha256) ||
                match.AssetSize <= 0 ||
                match.AssetSize >= release.DownloadSize ||
                match.AssetSize > MaximumDeltaBytes ||
                !IsSafeAssetName(match.AssetName) ||
                !assetsByName.TryGetValue(match.AssetName, out var deltaAsset) ||
                ReadBoundedAssetSize(deltaAsset, MaximumDeltaBytes, "增量更新资产") != match.AssetSize)
            {
                continue;
            }
            var publishedDeltaHash = await ResolveAssetSha256Async(
                deltaAsset,
                checksumAsset,
                match.AssetName,
                cancellationToken);
            if (!string.Equals(publishedDeltaHash, match.AssetSha256, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            results.Add(new ReleaseDeltaAsset(
                NormalizeVersionLabel(match.FromVersion),
                match.FromSha256.ToUpperInvariant(),
                match.Algorithm,
                match.AssetName,
                RequiredHttpsUri(deltaAsset, "browser_download_url"),
                match.AssetSize,
                match.AssetSha256.ToUpperInvariant()));
        }
        return results;
    }

    private async Task<byte[]> DownloadSmallVerifiedAssetAsync(
        Uri uri,
        long declaredSize,
        string expectedSha256,
        CancellationToken cancellationToken)
    {
        using var request = CreateRequest(uri);
        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength is > MaximumManifestBytes)
        {
            throw new InvalidDataException("增量更新清单超出安全大小限制。");
        }
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var bytes = new byte[declaredSize];
        await stream.ReadExactlyAsync(bytes, cancellationToken);
        if (await stream.ReadAsync(new byte[1], cancellationToken) != 0 ||
            !string.Equals(
                Convert.ToHexString(SHA256.HashData(bytes)),
                expectedSha256,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("增量更新清单大小或 SHA-256 校验失败。");
        }
        return bytes;
    }

    private async Task<string> ResolveAssetSha256Async(
        JsonElement asset,
        JsonElement? checksumAsset,
        string assetName,
        CancellationToken cancellationToken)
    {
        var digest = TryReadAssetDigest(asset);
        if (digest is not null) return digest;
        if (checksumAsset is not { } checksum)
        {
            throw new InvalidDataException($"最新版本没有提供 {assetName} 的 SHA-256 校验信息。");
        }
        return await DownloadChecksumAsync(
            RequiredHttpsUri(checksum, "browser_download_url"),
            assetName,
            cancellationToken);
    }

    private async Task<string> DownloadChecksumAsync(
        Uri uri,
        string assetName,
        CancellationToken cancellationToken)
    {
        using var request = CreateRequest(uri);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > MaximumChecksumTextLength)
        {
            throw new InvalidDataException("SHA-256 校验文件超出安全大小限制。");
        }

        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (text.Length > MaximumChecksumTextLength)
        {
            throw new InvalidDataException("SHA-256 校验文件超出安全大小限制。");
        }

        foreach (var line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var match = ChecksumLine.Match(line);
            if (match.Success && string.Equals(
                    match.Groups["name"].Value,
                    assetName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return match.Groups["hash"].Value.ToUpperInvariant();
            }
        }

        throw new InvalidDataException($"SHA256SUMS.txt 中没有 {assetName} 的校验值。");
    }

    private static long ReadBoundedAssetSize(JsonElement asset, long maximumBytes, string displayName)
    {
        var size = asset.TryGetProperty("size", out var sizeElement) && sizeElement.TryGetInt64(out var value)
            ? value
            : 0;
        if (size <= 0 || size > maximumBytes)
        {
            throw new InvalidDataException($"{displayName}大小无效或超出安全限制。");
        }
        return size;
    }

    private static string? TryReadAssetDigest(JsonElement asset)
    {
        if (!asset.TryGetProperty("digest", out var digestElement) || digestElement.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var digest = digestElement.GetString();
        const string prefix = "sha256:";
        if (digest is null || !digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var hash = digest[prefix.Length..];
        return IsValidSha256(hash) ? hash.ToUpperInvariant() : null;
    }

    private static bool TryParseVersion(string value, out Version version) =>
        Version.TryParse(NormalizeVersionLabel(value), out version!);

    private static string NormalizeVersionLabel(string value)
    {
        var normalized = value.Trim();
        if (normalized.StartsWith("v", StringComparison.OrdinalIgnoreCase)) normalized = normalized[1..];
        var separator = normalized.IndexOfAny(['-', '+']);
        if (separator >= 0) normalized = normalized[..separator];
        if (!Version.TryParse(normalized, out var version)) return string.Empty;
        return $"{version.Major}.{version.Minor}.{Math.Max(0, version.Build)}";
    }

    private static bool IsSafeAssetName(string value) =>
        !string.IsNullOrWhiteSpace(value) &&
        string.Equals(Path.GetFileName(value), value, StringComparison.Ordinal) &&
        !value.Contains("..", StringComparison.Ordinal) &&
        value.EndsWith(".delta", StringComparison.OrdinalIgnoreCase);

    private static bool IsValidSha256(string value) =>
        value is { Length: 64 } && value.All(Uri.IsHexDigit);

    private static string RequiredString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(property.GetString()))
        {
            throw new InvalidDataException($"GitHub Release 缺少 {propertyName} 字段。");
        }
        return property.GetString()!;
    }

    private static Uri RequiredHttpsUri(JsonElement element, string propertyName)
    {
        var value = RequiredString(element, propertyName);
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"GitHub Release 的 {propertyName} 不是安全的 HTTPS 地址。");
        }
        return uri;
    }
}
