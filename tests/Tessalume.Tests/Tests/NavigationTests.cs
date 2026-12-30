using System.Reflection;
using System.Windows.Threading;
using Tessalume.App.Features.Pets;

internal static partial class TestSuite
{
    static async Task NavigationRoutesKeepDenseWorkflowsSeparatedAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var portableRoot = Path.Combine(
            Path.GetTempPath(),
            $"tessalume-navigation-test-{Guid.NewGuid():N}");
        var themes = Path.Combine(portableRoot, "themes");
        var data = Path.Combine(portableRoot, "data");
        Directory.CreateDirectory(themes);
        Directory.CreateDirectory(data);
        Exception? failure = null;

        using (var preferences = new UiPreferencesStore(data))
        {
            await preferences.SaveAsync(new UiPreferences { OnboardingCompleted = true });
        }

        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherSynchronizationContext(dispatcher));
            dispatcher.BeginInvoke(async () =>
            {
                MainWindow? window = null;
                try
                {
                    var layout = new PortableLayout(portableRoot, themes, data);
                    PetCopyDirectory(Path.Combine(repositoryRoot, "pets", "flying-snowfluff"),
                        Path.Combine(layout.PetsDirectory, "flying-snowfluff"));
                    window = new MainWindow(layout, new PetApplicationServiceOptions(
                        Path.Combine(portableRoot, "codex-pets"), Path.Combine(portableRoot, "pet-backups"),
                        Path.Combine(data, "pet-center-state.v1.json")));
                    InvokeMainWindowMethod(window, "SetEngineState", "test-state");
                    typeof(MainWindow).GetMethod(
                        "EnsureMainUiInitialized",
                        BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(window, null);

                    Ensure(window.EngineStateText.Text == "test-state",
                        "Opening the main window must replay the engine state received during quick startup.");
                    Ensure(window.PetCenterPageHost.Child is null && window.ArtworkLibraryHost.Child is null,
                        "Opening the shell should not construct pet and image library views.");
                    await InvokeMainWindowTaskAsync(window, "ShowPetGalleryAsync");
                    var snapshot = typeof(MainWindow).GetField("_petGallerySnapshot",
                        BindingFlags.Instance | BindingFlags.NonPublic)!;
                    var loaded = snapshot.GetValue(window);
                    await InvokeMainWindowTaskAsync(window, "ShowPetGalleryAsync");
                    Ensure(loaded is not null && ReferenceEquals(loaded, snapshot.GetValue(window)),
                        "Reopening an unchanged gallery must reuse its decoded covers.");
                    var gallery = (Tessalume.App.Features.Pets.PetGallerySnapshot)loaded!;
                    var opening = InvokeMainWindowTaskAsync(window, "OpenPetGalleryEntryAsync", gallery.Entries[0]);
                    Ensure(!window.PetCenterPage.IsShowingGallery,
                        "Selecting a gallery entry should open pet details.");
                    await InvokeMainWindowTaskAsync(window, "ShowPetGalleryAsync");
                    await opening;
                    Ensure(window.PetCenterPage.IsShowingGallery,
                        "A late pet detail result must not take over the gallery after returning.");

                    var quick = new ThemeQuickSwitchWindow(
                        _ => Task.FromResult(true), () => Task.FromResult(true),
                        () => Task.FromResult<bool?>(false), () => Task.FromResult<bool?>(false),
                        () => { }, () => { }, () => Task.FromResult<CodexUsageSnapshot?>(null))
                    {
                        ShowActivated = false,
                        Opacity = 0,
                        ShowInTaskbar = false,
                        Topmost = false,
                        SavedPosition = new QuickBarPosition(40, 60),
                    };
                    try
                    {
                        quick.Show();
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        Ensure(Math.Abs(quick.Left - 40) < 2 && Math.Abs(quick.Top - 60) < 2,
                            "Quick switch must restore its saved location.");
                        quick.Left = 72;
                        quick.Top = 125;
                        quick.Refresh("theme", "Updated name", false, []);
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        Ensure(Math.Abs(quick.Left - 72) < 2 && Math.Abs(quick.Top - 125) < 2,
                            "Refreshing the theme must not move the quick switch window.");
                    }
                    finally
                    {
                        quick.Close();
                    }

                    window.SettingsButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    Ensure(window.PersonalizationInfoPanel.Visibility == Visibility.Visible &&
                           window.PersonalizationPageTitleText.Text == "图像工作台" &&
                           window.SettingsInfoPanel.Visibility == Visibility.Visible &&
                           window.DisplayPreferencesInfoPanel.Visibility == Visibility.Collapsed,
                        "Image adjustments must open in their own workspace route.");

                    window.DisplayPreferencesButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    Ensure(window.PersonalizationInfoPanel.Visibility == Visibility.Visible &&
                           window.PersonalizationPageTitleText.Text == "显示偏好" &&
                           window.SettingsInfoPanel.Visibility == Visibility.Collapsed &&
                           window.DisplayPreferencesInfoPanel.Visibility == Visibility.Visible &&
                           Equals(window.DisplayPreferencesButton.Tag, "active"),
                        "Display preferences must open on a separate active route.");

                    window.DataButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    Ensure(window.AboutPage.Visibility == Visibility.Visible &&
                           window.AboutPage.IdentityCard.Visibility == Visibility.Collapsed &&
                           window.AboutPage.DataManagementCard.Visibility == Visibility.Visible &&
                           Equals(window.DataButton.Tag, "active"),
                        "Update and local data management must have a dedicated sidebar destination.");

                    window.AboutButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    Ensure(window.AboutPage.IdentityCard.Visibility == Visibility.Visible &&
                           window.AboutPage.DataManagementCard.Visibility == Visibility.Collapsed &&
                           Equals(window.AboutButton.Tag, "active"),
                        "Product information must remain a focused About destination.");
                }
                catch (TargetInvocationException exception)
                {
                    failure = exception.InnerException ?? exception;
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
                finally
                {
                    if (window is not null)
                    {
                        await window.DisposeAsync();
                        await window.DisposeAsync();
                    }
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
                    "The application route separation workflow failed.",
                    failure);
            }
        }
        finally
        {
            if (Directory.Exists(portableRoot))
            {
                Directory.Delete(portableRoot, recursive: true);
            }
        }
    }
}
