using System.Reflection;
using System.Windows.Threading;

internal static partial class TestSuite
{
    static Task<int> RenderThemeLibrarySnapshotsAsync(
        string librarySnapshotPath,
        string? libraryDarkSnapshotPath = null)
    {
        var repositoryRoot = FindRepositoryRoot();
        var data = Path.Combine(
            repositoryRoot,
            "docs",
            "qa",
            $".theme-library-snapshot-data-{Guid.NewGuid():N}");
        Directory.CreateDirectory(data);
        Exception? failure = null;

        using (var preferences = new UiPreferencesStore(data))
        {
            preferences.SaveAsync(new UiPreferences
            {
                OnboardingCompleted = true,
                ThemeLibrarySort = ThemeLibraryState.DefaultSort,
            }).GetAwaiter().GetResult();
        }

        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            MainWindow? window = null;
            dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    window = new MainWindow(new PortableLayout(
                        repositoryRoot,
                        Path.Combine(repositoryRoot, "themes"),
                        data));
                    InvokeMainWindowMethod(window, "EnsureMainUiInitialized");
                    var reload = typeof(MainWindow).GetMethod(
                        "ReloadThemesAsync",
                        BindingFlags.Instance | BindingFlags.NonPublic)
                        ?? throw new MissingMethodException(nameof(MainWindow), "ReloadThemesAsync");
                    await ((Task?)reload.Invoke(window, new object?[] { null, true })
                        ?? throw new InvalidOperationException("Theme library reload did not return a task."));

                    ArrangeMainSurface(window);
                    await window.HeroReady;
                    ArrangeMainSurface(window);
                    Ensure(window.ThemeItems.ActualHeight > 0 && window.HeroImage.Source is not null,
                        "The theme library cards and artwork must be visible in the product layout.");
                    SaveWindowContent(window, librarySnapshotPath);
                    ArrangeMainSurface(window, new Size(window.MinWidth, window.MinHeight));
                    Ensure(window.Filmstrip.ViewportWidth > 0 && window.ActivateButton.ActualWidth > 0,
                        "The compact launcher must keep browsing and activation available.");
                    ArrangeMainSurface(window);

                    if (!string.IsNullOrWhiteSpace(libraryDarkSnapshotPath))
                    {
                        SetStudioThemeForSnapshot(window, true);
                        await window.HeroReady;
                        ArrangeMainSurface(window);
                        SaveWindowContent(window, libraryDarkSnapshotPath);
                        SetStudioThemeForSnapshot(window, false);
                        ArrangeMainSurface(window);
                    }

                }
                catch (Exception exception)
                {
                    failure = exception is TargetInvocationException invocation
                        ? invocation.InnerException ?? invocation
                        : exception;
                }
                finally
                {
                    if (window is not null) await window.DisposeAsync();
                    application.Shutdown();
                    dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
                }
            });
            Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        try
        {
            if (failure is not null)
            {
                Console.Error.WriteLine(failure);
                return Task.FromResult(1);
            }
            Console.WriteLine($"Theme library snapshot: {Path.GetFullPath(librarySnapshotPath)}");
            if (!string.IsNullOrWhiteSpace(libraryDarkSnapshotPath))
            {
                Console.WriteLine($"Theme library dark snapshot: {Path.GetFullPath(libraryDarkSnapshotPath)}");
            }
            return Task.FromResult(0);
        }
        finally
        {
            if (Directory.Exists(data)) Directory.Delete(data, recursive: true);
        }
    }

    private static void SetStudioThemeForSnapshot(MainWindow window, bool dark)
    {
        var field = typeof(MainWindow).GetField("_darkMode", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(nameof(MainWindow), "_darkMode");
        field.SetValue(window, dark);
        InvokeMainWindowMethod(window, "ApplyStudioTheme", dark);
    }
}
