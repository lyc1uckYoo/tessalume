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
            Ensure(!Directory.Exists(layout.PetsDirectory), "Theme startup must not extract pet packages.");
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
            foreach (var theme in themes.Where(t => BuiltInAssetInstaller.IsBuiltInTheme(t.Package?.Manifest.Id)))
            {
                var id = theme.Package!.Manifest.Id;
                BuiltInAssetInstaller.MarkDeleted(layout, id);
                Directory.Delete(theme.Directory, true);
                BuiltInAssetInstaller.EnsureInstalled(layout);
                Ensure(!Directory.Exists(theme.Directory), "Deleted starter returned on launch.");
                await catalog.Single(t => t.Id == id).InstallAsync(layout, default);
                Ensure((await loader.LoadAsync(theme.Directory)).Validation.IsValid, "Offline restore failed.");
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
