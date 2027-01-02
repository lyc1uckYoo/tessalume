internal static partial class TestSuite
{
    private sealed class DeltaProgressLog : IProgress<UpdateDownloadProgress>
    {
        public List<UpdateDownloadProgress> Items { get; } = [];
        public void Report(UpdateDownloadProgress value) => Items.Add(value);
    }

    static async Task CrossVersionDeltasAsync()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data));
            var files = new Dictionary<string, byte[]>();
            var basis = new byte[1024 * 1024];
            new Random(19).NextBytes(basis);
            var middle = basis.ToArray();
            middle[4096]++;
            var target = middle.ToArray();
            target[500000]++;
            var basisPath = Path.Combine(root.FullName, "basis.exe");
            var middlePath = Path.Combine(root.FullName, "middle.exe");
            var targetPath = Path.Combine(root.FullName, "target.exe");
            await File.WriteAllBytesAsync(basisPath, basis);
            await File.WriteAllBytesAsync(middlePath, middle);
            await File.WriteAllBytesAsync(targetPath, target);

            async Task<UpdateDeltaEntry> Patch(string from, string to, string source, string output)
            {
                var name = $"{from}-{to}.delta";
                var path = Path.Combine(root.FullName, name);
                await BinaryDeltaCodec.CreateAsync(source, output, path);
                var bytes = await File.ReadAllBytesAsync(path);
                files[$"/{to}/{name}"] = bytes;
                return new UpdateDeltaEntry
                {
                    FromVersion = from,
                    FromSha256 = await BinaryDeltaCodec.ComputeSha256Async(source),
                    Algorithm = UpdateDeltaEntry.SupportedAlgorithm,
                    AssetName = name,
                    AssetSize = bytes.Length,
                    AssetSha256 = Hash(bytes),
                };
            }

            JsonElement Release(string version, byte[] exe, params UpdateDeltaEntry[] entries)
            {
                var prefix = $"/{version}/";
                files[prefix + "Tessalume.exe"] = exe;
                files[prefix + UpdateDeltaManifest.FileName] = JsonSerializer.SerializeToUtf8Bytes(
                    new UpdateDeltaManifest
                    {
                        SchemaVersion = UpdateDeltaManifest.CurrentSchemaVersion,
                        TargetVersion = version,
                        TargetFileName = UpdateDeltaManifest.TargetExecutableName,
                        TargetSize = exe.Length,
                        TargetSha256 = Hash(exe),
                        Deltas = entries,
                    }, UpdateDeltaManifest.JsonOptions);
                return JsonSerializer.SerializeToElement(new
                {
                    tag_name = $"v{version}",
                    html_url = $"https://example.test/{version}",
                    assets = files.Where(x => x.Key.StartsWith(prefix, StringComparison.Ordinal)).Select(x => new
                    {
                        name = Path.GetFileName(x.Key),
                        browser_download_url = "https://example.test" + x.Key,
                        size = x.Value.Length,
                        digest = "sha256:" + Hash(x.Value),
                    }),
                });
            }

            var first = await Patch("1.0.0", "1.1.0", basisPath, middlePath);
            var last = await Patch("1.1.0", "1.2.0", middlePath, targetPath);
            var prior = Release("1.1.0", middle, first);
            var feed = new VersionFeed(Release("1.2.0", target, last), default) { History = [prior] };
            var requests = new List<string>();
            using var cancel = new CancellationTokenSource();
            var cancelLast = false;
            using var http = new HttpClient(new StubHttpHandler(request =>
            {
                var path = request.RequestUri!.AbsolutePath;
                requests.Add(path);
                if (cancelLast && path.EndsWith(last.AssetName, StringComparison.Ordinal)) cancel.Cancel();
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(files[path]) };
            }));
            using var client = new ReleaseUpdateClient(http, "owner", "repo", root.FullName, new Version(1, 0, 0, 0), basisPath);
            var plan = await client.CheckLatestAsync(feed) ?? throw new InvalidOperationException();
            Ensure(plan.Steps.Count == 2 && plan.PreferredDownloadSize == first.AssetSize + last.AssetSize,
                "Skipped versions require a verified chain with a cumulative transfer size.");
            var progress = new DeltaProgressLog();
            var result = await client.DownloadAsync(plan, progress);
            Ensure(File.ReadAllBytes(result).SequenceEqual(target) && !requests.Any(x => x.EndsWith(".exe", StringComparison.Ordinal)) &&
                   progress.Items.All(x => x.TotalBytes == plan.PreferredDownloadSize) &&
                   progress.Items[^1].BytesReceived == plan.PreferredDownloadSize,
                "Only the patches should be downloaded and progress must span both steps.");
            File.Delete(result);
            var direct = await Patch("1.0.0", "1.2.0", basisPath, targetPath);
            var both = feed with { Application = Release("1.2.0", target, direct, last) };
            var cheapest = await client.CheckLatestAsync(both);
            Ensure(cheapest?.PreferredDownloadSize == Math.Min(plan.PreferredDownloadSize, direct.AssetSize),
                "Select the lowest byte cost among direct and chained paths.");
            cancelLast = true;
            try
            {
                await client.DownloadAsync(plan, cancellationToken: cancel.Token);
                throw new InvalidOperationException("Cancellation was ignored.");
            }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
            Ensure(!requests.Any(x => x.EndsWith(".exe", StringComparison.Ordinal)) &&
                   !Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(result)!).Any(),
                "Cancellation must clean intermediate files without starting a full download.");
            cancelLast = false;
            files["/1.2.0/" + last.AssetName][0] ^= 1;
            var fallback = await client.DownloadAsync(plan, progress);
            Ensure(File.ReadAllBytes(fallback).SequenceEqual(target) && File.ReadAllBytes(basisPath).SequenceEqual(basis) &&
                   requests.Count(x => x.EndsWith(".exe", StringComparison.Ordinal)) == 1 &&
                   progress.Items.Any(x => x.Phase == UpdateDownloadPhase.FallingBackToFull && x.Reason != null),
                "A corrupt second patch must leave the installed EXE untouched and explain the verified fallback.");
        }
        finally
        {
            root.Delete(true);
        }
    }
}
