internal static partial class TestSuite
{
    static async Task StaticUpdateFeedAsync()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var json = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "version.json"));
            var repository = $"{BrandInfo.RepositoryOwner}/{BrandInfo.RepositoryName}";
            var requests = 0;
            var api = 0;
            using var http = new HttpClient(new StubHttpHandler(request =>
            {
                var host = request.RequestUri!.Host;
                if (host == "raw.githubusercontent.com")
                {
                    requests++;
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) };
                }
                if (host == "api.github.com")
                {
                    api++;
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"draft\":true}") };
                }
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }));
            Task<VersionFeed?> Load(bool automatic) =>
                VersionFeed.LoadAsync(repository, dir, automatic, http, CancellationToken.None);
            var feed = await Load(true);
            var old = new Version(0, 0);
            using var app = new ReleaseUpdateClient(http, BrandInfo.RepositoryOwner, BrandInfo.RepositoryName, dir, old);
            using var pack = new CompatibilityUpdateClient(http, BrandInfo.RepositoryOwner, BrandInfo.RepositoryName, dir, old);
            Ensure(feed != null && await app.CheckLatestAsync(feed: feed) != null &&
                   await pack.CheckLatestAsync(old, feed: feed) != null && api == 0,
                "Both updates must resolve from the published feed without REST.");
            Ensure(await Load(true) != null && requests == 1, "Automatic checks should reuse the feed.");
            File.SetLastWriteTimeUtc(Path.Combine(dir, "updates", "version.json"), DateTime.UtcNow.AddDays(-1));
            Ensure(await Load(true) != null && requests == 2, "Expired feeds must refresh.");
            json = json.Replace("https://github.com/", "https://invalid.example/");
            Ensure(await Load(false) == null && requests == 3, "Manual checks must refresh and reject external assets.");
            json = "{";
            var missing = await Load(false);
            Ensure(missing == null && await app.CheckLatestAsync(feed: missing) == null && api == 1,
                "Malformed feeds should fall back to GitHub Releases.");
            try
            {
                await VersionFeed.LoadAsync(repository, dir, true, http, new CancellationToken(true));
                throw new InvalidOperationException("Cancelled checks must not return cached updates.");
            }
            catch (OperationCanceledException) { }
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
