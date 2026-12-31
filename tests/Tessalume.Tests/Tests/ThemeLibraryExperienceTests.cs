using System.Collections.ObjectModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tessalume.App.Models;
using Tessalume.Core.Themes;

internal static partial class TestSuite
{
    static Task ThemeLibraryStateIsNormalizedAsync()
    {
        var now = DateTimeOffset.Now;
        var normalized = ThemeLibraryState.NormalizeUsage(
        [
            new ThemeUsageRecord { ThemeId = " sample.theme ", LastUsedAt = now.AddDays(-2), UseCount = 3 },
            new ThemeUsageRecord { ThemeId = "SAMPLE.THEME", LastUsedAt = now, UseCount = 8 },
            new ThemeUsageRecord { ThemeId = "other.theme", LastUsedAt = now.AddHours(-1), UseCount = 0 },
            new ThemeUsageRecord { ThemeId = " ", LastUsedAt = now },
        ]);
        Ensure(normalized.Count == 2 &&
               normalized[0].ThemeId == "SAMPLE.THEME" &&
               normalized[0].UseCount == 8 &&
               normalized[1].UseCount == 1,
            "Recent theme usage must be unique, newest-first, trimmed, and safely bounded.");
        Ensure(ThemeLibraryState.NormalizeSort("RECENT") == ThemeLibraryState.RecentSort &&
               ThemeLibraryState.NormalizeSort("unsupported") == ThemeLibraryState.DefaultSort,
            "Theme sort preferences must accept known values and recover from unknown values.");

        var root = Path.Combine(Path.GetTempPath(), $"tessalume-import-policy-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var archive = Path.Combine(root, "theme.ZIP");
            var text = Path.Combine(root, "theme.txt");
            File.WriteAllBytes(archive, []);
            File.WriteAllText(text, "not a theme");
            Ensure(ThemeLibraryState.ClassifyImportSource(root) == ThemeImportSourceKind.Directory &&
                   ThemeLibraryState.ClassifyImportSource(archive) == ThemeImportSourceKind.ZipArchive &&
                   ThemeLibraryState.ClassifyImportSource(text) == ThemeImportSourceKind.Unsupported,
                "Drag-and-drop import must accept only directories and ZIP packages.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }

        return Task.CompletedTask;
    }

    static Task ThemeLibrarySelectionAndRecentSortingWorkAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), $"tessalume-library-experience-{Guid.NewGuid():N}");
        var themesDirectory = Path.Combine(root, "themes");
        var dataDirectory = Path.Combine(root, "data");
        Directory.CreateDirectory(themesDirectory);
        Directory.CreateDirectory(dataDirectory);
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            MainWindow? window = null;
            dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    window = new MainWindow(new PortableLayout(root, themesDirectory, dataDirectory));
                    InvokeMainWindowMethod(window, "EnsureMainUiInitialized");
                    var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                    var themes = (ObservableCollection<ThemeCardModel>)(
                        typeof(MainWindow).GetField("_themes", flags)?.GetValue(window)
                        ?? throw new MissingFieldException(nameof(MainWindow), "_themes"));
                    var usage = (Dictionary<string, ThemeUsageRecord>)(
                        typeof(MainWindow).GetField("_themeUsage", flags)?.GetValue(window)
                        ?? throw new MissingFieldException(nameof(MainWindow), "_themeUsage"));
                    var visible = (ObservableCollection<ThemeCardModel>)(
                        typeof(MainWindow).GetField("_visibleThemes", flags)?.GetValue(window)
                        ?? throw new MissingFieldException(nameof(MainWindow), "_visibleThemes"));

                    var older = CreateThemeCard(root, "older.theme", "旧主题");
                    var recent = CreateThemeCard(root, "recent.theme", "近期主题");
                    Ensure(older.PreviewAlignmentX == System.Windows.Media.AlignmentX.Right,
                        "Shared banners should keep the character side visible in narrow cards.");
                    themes.Add(older);
                    themes.Add(recent);
                    usage[recent.ThemeId!] = new ThemeUsageRecord
                    {
                        ThemeId = recent.ThemeId!,
                        LastUsedAt = DateTimeOffset.Now,
                        UseCount = 4,
                    };
                    typeof(MainWindow).GetField("_themeLibrarySort", flags)?.SetValue(
                        window,
                        ThemeLibraryState.RecentSort);
                    InvokeMainWindowMethod(window, "ApplyThemeLibraryFilter", new object[] { null! });
                    Ensure(visible.Count == 2 && ReferenceEquals(visible[0], recent),
                        "Recently used sorting must place the latest used theme first.");

                    InvokeMainWindowMethod(window, "SelectTheme", recent);
                    window.ThemeSortComboBox.SelectedValue = ThemeLibraryState.NameSort;
                    await Task.Delay(180);
                    using var store = new UiPreferencesStore(dataDirectory);
                    var saved = store.Load();
                    Ensure(saved.ThemeLibrarySort == ThemeLibraryState.NameSort,
                        "The selected theme library sort must persist in portable preferences.");

                    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    void ClickCard(ThemeCardModel theme)
                    {
                        ArrangeMainSurface(window);
                        var presenter = (ContentPresenter)window.ThemeItems.ItemContainerGenerator.ContainerFromItem(theme);
                        var card = (Button)window.ThemeItems.ItemTemplate.FindName("ThemeCardButton", presenter);
                        card.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Ensure(theme.IsSelected, "Clicking the rendered card must select its theme.");
                    }

                    ClickCard(recent);
                    while (store.Load().LastChosenThemeId != recent.ThemeId) await Task.Delay(10, timeout.Token);
                    InvokeMainWindowMethod(window, "SelectTheme", older);
                    window.ThemesButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    Ensure(recent.IsSelected && !recent.IsApplied, "Returning home must preview without applying.");
                    var active = typeof(MainWindow).GetField("_activeThemeId", flags)!;
                    active.SetValue(window, older.ThemeId);
                    window.NextThemeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Ensure(older.IsSelected && !older.IsApplied, "Next must only change the preview.");
                    window.PreviousThemeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Ensure(recent.IsSelected && !recent.IsApplied && Equals(active.GetValue(window), older.ThemeId),
                        "Previous must wrap without changing the applied theme.");
                    while (store.Load().LastChosenThemeId != recent.ThemeId) await Task.Delay(10, timeout.Token);
                    var restored = window.CreateDefaultState(null, 9229);
                    Ensure(!restored.Enabled && restored.ThemeId == older.ThemeId,
                        "Restoring default must remember the applied theme, not the selected preview.");
                    active.SetValue(window, null);
                    Ensure(window.CreateDefaultState(restored, 9229).ThemeId == older.ThemeId,
                        "Restoring again must retain the previously applied theme.");
                    ClickCard(older);
                    ClickCard(recent);
                    ClickCard(older);
                    while (store.Load().LastChosenThemeId != older.ThemeId) await Task.Delay(10, timeout.Token);
                    window.FavoritesButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    InvokeMainWindowMethod(window, "UpdateSettingsVisualHeader");
                    Ensure(visible.Count == 0 && window.SettingsCurrentThemeNameText.Text == older.Name,
                        "An empty favorites view must not leave the workbench without an installed theme.");
                    window.ThemesButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    Ensure(older.IsSelected && !older.IsApplied,
                        "Returning from favorites must preserve the last deliberate selection.");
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
                throw new InvalidOperationException("The theme library 2.0 interaction workflow failed.", failure);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
        return Task.CompletedTask;
    }

    static async Task ColdStartSettingsAreImmediatelyInteractiveAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), $"tessalume-cold-settings-{Guid.NewGuid():N}");
        var themesDirectory = Path.Combine(root, "themes");
        var dataDirectory = Path.Combine(root, "data");
        Directory.CreateDirectory(themesDirectory);
        Directory.CreateDirectory(dataDirectory);
        using var fixture = await ThemeFixture.CreateAsync(Path.Combine(themesDirectory, "sample.theme"));
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            MainWindow? window = null;
            dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    window = new MainWindow(new PortableLayout(root, themesDirectory, dataDirectory));
                    var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                    var reload = typeof(MainWindow).GetMethod("ReloadThemesAsync", flags)
                        ?? throw new MissingMethodException(nameof(MainWindow), "ReloadThemesAsync");
                    await ((Task?)reload.Invoke(window, [null, false])
                        ?? throw new InvalidOperationException("Cold theme scan did not return a task."));
                    InvokeMainWindowMethod(window, "EnsureMainUiInitialized");

                    Ensure(window.ArtworkWorkbench.IsEnabled &&
                           window.ArtworkWorkbench.HeroRegionButton.IsEnabled &&
                           window.ArtworkWorkbench.SidebarRegionButton.IsEnabled &&
                           window.ArtworkWorkbench.ChatRegionButton.IsEnabled &&
                           window.ArtworkWorkbench.InspectorScroller.IsEnabled &&
                           window.SettingsPreviousThemeButton.IsEnabled &&
                           window.SettingsNextThemeButton.IsEnabled,
                        "The first validated theme must enable Workbench 3.0 before preview hydration starts.");

                    var selected = typeof(MainWindow).GetField("_selectedTheme", flags)?.GetValue(window);
                    Ensure(selected is ThemeCardModel { ThemeId: "sample.theme" },
                        "Deferred main UI initialization must immediately select the lightweight cold-start catalog entry.");

                    var themeLibrarySource = await File.ReadAllTextAsync(Path.Combine(
                        FindRepositoryRoot(),
                        "src",
                        "Tessalume.App",
                        "MainWindow.ThemeLibrary.cs"));
                    Ensure(themeLibrarySource.Contains("var loadedThemes = await Task.Run", StringComparison.Ordinal) &&
                           themeLibrarySource.Contains("shouldLoadPreviews", StringComparison.Ordinal),
                        "Cold package validation and preview decoding must remain outside the UI dispatcher.");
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
                throw new InvalidOperationException(
                    "Cold-start Settings interactivity verification failed.",
                    failure);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    private static ThemeCardModel CreateThemeCard(
        string root,
        string id,
        string name)
    {
        var directory = Path.Combine(root, id);
        Directory.CreateDirectory(directory);
        var package = new ThemePackage(
            directory,
            Path.Combine(directory, "manifest.json"),
            new ThemeManifest
            {
                Id = id,
                Name = name,
                Description = $"{name}的完整主题说明。",
                Capabilities = new ThemeCapabilities { Light = true, Dark = true },
                Template = new ThemeTemplate { Id = "flagship", Version = "1.0", Style = "shared" },
            },
            null,
            Path.Combine(directory, "theme.js"),
            new Dictionary<string, string>(),
            null,
            null);
        return new ThemeCardModel(
            new ThemeCatalogItem(directory, package, new ThemeValidationResult()),
            loadPreview: false);
    }
}
