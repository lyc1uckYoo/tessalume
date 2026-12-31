using System.Windows.Threading;

internal static partial class TestSuite
{
    static async Task<int> VerifyDownloadsAsync(string output)
    {
        var catalog = ThemeDownload.ReadCatalog();
        Ensure(catalog.Length > 0, "The packaged theme catalog is missing.");
        var root = Path.Combine(output, $".download-test-{Guid.NewGuid():N}");
        var layout = new PortableLayout(root, Path.Combine(root, "themes"), Path.Combine(root, "data"));
        Directory.CreateDirectory(layout.DataDirectory);
        try
        {
            BuiltInAssetInstaller.EnsureInstalled(layout);
            Ensure(BuiltInAssetInstaller.ThemeIds.SetEquals(catalog.Where(t => t.Size == 0).Select(t => t.Id)),
                "The embedded theme must match the offline catalog.");
            foreach (var entry in catalog.Where(t => t.Size > 0))
                Ensure(File.Exists(Path.Combine(output, "theme-packs", entry.FileName)), entry.Name);
            await RenderDownloadsAsync(layout, output);
            var loader = new ThemePackageLoader();
            foreach (var entry in catalog)
            {
                if (entry.Size == 0) continue;
                var installed = Path.Combine(layout.ThemesDirectory, entry.Id);
                Ensure((await loader.LoadAsync(installed)).Validation.IsValid, entry.Name);
                Directory.Delete(installed, true);
                await entry.InstallAsync(layout, default);
            }
            var themes = await new ThemeCatalog(loader).ScanAsync(layout.ThemesDirectory);
            Ensure(themes.Count == catalog.Length && themes.All(t => t.Validation.IsValid), "Incomplete theme installation.");
            var starters = themes.Where(t => BuiltInAssetInstaller.IsBuiltInTheme(t.Package?.Manifest.Id)).ToList();
            foreach (var theme in starters)
            {
                BuiltInAssetInstaller.MarkDeleted(layout, theme.Package!.Manifest.Id);
                Directory.Delete(theme.Directory, true);
            }
            BuiltInAssetInstaller.EnsureInstalled(layout);
            Ensure(starters.All(t => !Directory.Exists(t.Directory)), "Deleted starter returned on launch.");
            if (starters.Count > 0)
            {
                var blocked = starters[0];
                await File.WriteAllTextAsync(blocked.Directory, "occupied");
                try
                {
                    BuiltInAssetInstaller.RestoreTheme(layout, blocked.Package!.Manifest.Id);
                    throw new InvalidOperationException("Restore must not replace a file.");
                }
                catch (IOException) { }
                File.Delete(blocked.Directory);
                BuiltInAssetInstaller.EnsureInstalled(layout);
                Ensure(!Directory.Exists(blocked.Directory), "Failed restore lost the deletion preference.");
            }
            string? sentinel = null;
            while (starters.Count > 0)
            {
                var theme = starters[^1];
                starters.RemoveAt(starters.Count - 1);
                var id = theme.Package!.Manifest.Id;
                await catalog.Single(t => t.Id == id).InstallAsync(layout, default);
                Ensure((await loader.LoadAsync(theme.Directory)).Validation.IsValid, "Offline restore failed.");
                Ensure(starters.All(t => !Directory.Exists(t.Directory)), "Restoring one starter restored others.");
                if (sentinel is not null)
                    Ensure(await File.ReadAllTextAsync(sentinel) == "local edit", "Restore overwrote another theme.");
                sentinel = Path.Combine(theme.Directory, "manifest.json");
                await File.WriteAllTextAsync(sentinel, "local edit");
            }
            Console.WriteLine($"Verified {themes.Count} themes including removal and reinstallation.");
            return 0;
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static Task RenderDownloadsAsync(PortableLayout layout, string output)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    var window = new MainWindow(layout);
                    InvokeMainWindowMethod(window, "EnsureMainUiInitialized");
                    await (Task)typeof(MainWindow).GetMethod("ReloadThemesAsync",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                        .Invoke(window, [null, true])!;
                    if (BuiltInAssetInstaller.IsBuiltInTheme("aemeath.star-voyage"))
                    {
                        var selected = typeof(MainWindow).GetField("_selectedTheme",
                            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(window);
                        Ensure(selected is Tessalume.App.Models.ThemeCardModel { ThemeId: "aemeath.star-voyage" },
                            "A fresh library must start on Aemeath.");
                    }
                    window.ImportGuideButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    CompletePageAnimation(window.InfoPage);
                    foreach (var dark in (bool[])[false, true])
                    {
                        SetStudioThemeForSnapshot(window, dark);
                        ArrangeMainSurface(window);
                        SaveWindowContent(window, Path.Combine(output, dark ? "dark.png" : "light.png"));
                    }
                    Ensure(window.DownloadList.Items.Count == ThemeDownload.ReadCatalog().Count(t => t.Size > 0),
                        "The download view must list every optional theme.");
                    if (window.DownloadList.Items.Count > 0)
                    {
                        window.DownloadAllButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(1));
                        while (!window.DownloadList.IsEnabled) await Task.Delay(50, timeout.Token);
                        Ensure(window.DownloadList.Items.Count == 0, window.DownloadSummary.Text);
                    }
                    await window.DisposeAsync();
                    completion.SetResult();
                }
                catch (Exception exception) { completion.SetException(exception); }
                finally
                {
                    app.Shutdown();
                    dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
                }
            });
            Dispatcher.Run();
        });
        thread.IsBackground = true;
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
}
