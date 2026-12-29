using Tessalume.App.Features.Diagnostics;
using Tessalume.App.Features.Personalization.ArtworkWorkbench.Domain;
using Tessalume.App.Features.Personalization.ArtworkWorkbench.Presentation;

internal static partial class TestSuite
{
    static Task ArtworkWorkbenchSupportsPreciseInputAndSourceActionsAsync()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var inspector = new ArtworkInspectorView();
                ArtworkParameterValueChangedEventArgs? changed = null;
                ArtworkParameterTextChangedEventArgs? optionChanged = null;
                var imageRequested = false;
                var imageCleared = false;
                var resetRequested = false;
                inspector.NumericValueChanged += (_, args) => changed = args;
                inspector.TextValueChanged += (_, args) => optionChanged = args;
                inspector.ChooseImageRequested += (_, _) => imageRequested = true;
                inspector.ClearImageRequested += (_, _) => imageCleared = true;
                inspector.ResetGroupRequested += (_, _) => resetRequested = true;

                inspector.SetAdjustment(new ThemeArtworkAdjustment
                {
                    Brightness = 91,
                    Blur = 2.5,
                    CustomImagePath = "personalization/images/probe.png",
                    OverlayColor = "#223344",
                    OverlayOpacity = 28,
                    GradientStrength = 42,
                    Vignette = 16,
                    BlendMode = "soft-light",
                });
                inspector.SetSourceSummary("本地图片 · probe.png", hasLocalImage: true);
                Ensure(inspector.BrightnessValue.Text == "91%" &&
                       inspector.BlurValue.Text == "2.5 px" &&
                       inspector.SourceBadgeText.Text.Contains("probe.png", StringComparison.Ordinal) &&
                       inspector.OverlayColorValue.Text == "#223344" &&
                       inspector.BlendModeComboBox.SelectedItem is System.Windows.Controls.ComboBoxItem
                       {
                           Tag: "soft-light",
                       },
                    "The workbench inspector must reflect precise values, image source, and advanced effects.");
                inspector.SetGroup(ArtworkParameterGroup.Effects);
                Ensure(Equals(inspector.ResetGroupButton.Content, "恢复效果组") &&
                       inspector.ResetParameterButton.IsEnabled,
                    "The workbench must name the exact parameter and group reset scopes.");
                var original = new ThemeArtworkAdjustment
                {
                    Brightness = 82,
                    Zoom = 143,
                    OffsetX = 17,
                    Vignette = 31,
                    CustomImagePath = "personalization/images/probe.png",
                };
                var resetSettings = ArtworkSettingsReducer.Reset(
                    new ThemeVisualSettings
                    {
                        Light = new ThemeVisualModeSettings { Hero = original },
                    },
                    ArtworkResetRequest.ForGroup(
                        ArtworkColorMode.Light,
                        ArtworkRegion.Hero,
                        ArtworkParameterGroup.Basic));
                var basicReset = ArtworkSettingsAccessor.GetAdjustment(
                    resetSettings,
                    ArtworkColorMode.Light,
                    ArtworkRegion.Hero);
                Ensure(basicReset.Brightness == 100 &&
                       basicReset.Zoom == 143 &&
                       basicReset.OffsetX == 17 &&
                       basicReset.Vignette == 31 &&
                       basicReset.CustomImagePath == original.CustomImagePath,
                    "Resetting basic adjustments must preserve composition, effects, and the selected image.");
                inspector.SetGroup(ArtworkParameterGroup.Basic);
                inspector.BrightnessValue.Text = "137%";
                var commit = typeof(ArtworkInspectorView).GetMethod(
                    "CommitValueEditor",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?? throw new MissingMethodException("ArtworkInspectorView.CommitValueEditor");
                commit.Invoke(inspector, [inspector.BrightnessValue]);
                Ensure(inspector.BrightnessSlider.Value == 137 &&
                       changed is { Parameter: ArtworkParameter.Brightness, Value: 137 } &&
                       inspector.ResetGroupButton.IsEnabled,
                    "Precise text input must update the same live adjustment pipeline as the slider.");

                inspector.ResetGroupButton.RaiseEvent(
                    new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                Ensure(resetRequested,
                    "The visible reset action must remain clickable after a live parameter edit.");

                inspector.BrightnessValue.Text = "NaN";
                commit.Invoke(inspector, [inspector.BrightnessValue]);
                Ensure(inspector.BrightnessSlider.Value == 137 && inspector.BrightnessValue.Text == "137%",
                    "Non-finite precise input must be rejected without reaching the WPF slider value.");

                inspector.ChooseImageButton.RaiseEvent(
                    new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                inspector.ClearImageButton.RaiseEvent(
                    new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                inspector.BlendModeComboBox.SelectedItem = inspector.BlendModeComboBox.Items
                    .OfType<System.Windows.Controls.ComboBoxItem>()
                    .Single(item => Equals(item.Tag, "screen"));
                Ensure(imageRequested && imageCleared &&
                       optionChanged is { Parameter: ArtworkParameter.BlendMode, Value: "screen" },
                    "Image-source actions and enumerated effect choices must remain available in the inspector.");
            }
            catch (System.Reflection.TargetInvocationException exception)
            {
                failure = exception.InnerException ?? exception;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            throw new InvalidOperationException(
                "The Artwork Workbench 3.0 precise-input workflow failed.",
                failure);
        }
        return Task.CompletedTask;
    }

    static Task ArtworkWorkbenchHistoryAndDisplaySettingsWorkAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), $"tessalume-artwork-workbench-{Guid.NewGuid():N}");
        var themesDirectory = Path.Combine(root, "themes");
        var dataDirectory = Path.Combine(root, "data");
        Directory.CreateDirectory(themesDirectory);
        Directory.CreateDirectory(dataDirectory);
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(
                new System.Windows.Threading.DispatcherSynchronizationContext(dispatcher));
            MainWindow? window = null;
            dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    window = new MainWindow(new PortableLayout(root, themesDirectory, dataDirectory));
                    var initialize = typeof(MainWindow).GetMethod(
                        "EnsureMainUiInitialized",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                        ?? throw new MissingMethodException(nameof(MainWindow), "EnsureMainUiInitialized");
                    initialize.Invoke(window, null);

                    var package = new ThemePackage(
                        root,
                        Path.Combine(root, "manifest.json"),
                        new ThemeManifest
                        {
                            Id = "editor.probe",
                            Name = "编辑器探针",
                            Version = "1.0.0",
                            Author = "Tessalume",
                            Capabilities = new ThemeCapabilities { Light = true, Dark = true },
                        },
                        null,
                        null,
                        new Dictionary<string, string>(),
                        null,
                        null);
                    var model = new Tessalume.App.Models.ThemeCardModel(
                        new ThemeCatalogItem(root, package, new ThemeValidationResult()),
                        loadPreview: false)
                    {
                        IsApplied = true,
                    };
                    var flags = System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.NonPublic;
                    var updateWorkbench = typeof(MainWindow).GetMethod(
                        "UpdateArtworkWorkbenchContext",
                        flags) ?? throw new MissingMethodException(
                            nameof(MainWindow),
                            "UpdateArtworkWorkbenchContext");
                    var themeItems = (System.Collections.ObjectModel.ObservableCollection<Tessalume.App.Models.ThemeCardModel>)(
                        typeof(MainWindow).GetField("_themes", flags)?.GetValue(window)
                        ?? throw new MissingFieldException(nameof(MainWindow), "_themes"));
                    themeItems.Add(model);
                    typeof(MainWindow).GetField("_selectedTheme", flags)?.SetValue(window, model);
                    typeof(MainWindow).GetField("_activeThemeId", flags)?.SetValue(window, "editor.probe");
                    updateWorkbench.Invoke(window, null);

                    Ensure(window.ArtworkWorkbench.HeroRegionButton.IsEnabled &&
                           window.ArtworkWorkbench.InspectorScroller.IsEnabled &&
                           Equals(window.ArtworkWorkbench.HeroRegionButton.Tag, "active") &&
                           window.ArtworkWorkbench.EditingRegion == ArtworkRegion.Hero,
                        "The focused artwork workflow must initially target the home banner canvas.");
                    window.ArtworkWorkbench.ChatRegionButton.RaiseEvent(
                        new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    Ensure(window.ArtworkWorkbench.EditingRegion == ArtworkRegion.Chat &&
                           Equals(window.ArtworkWorkbench.ChatRegionButton.Tag, "active") &&
                           Equals(window.ArtworkWorkbench.HeroRegionButton.Tag, "inactive") &&
                           window.ArtworkWorkbench.CanvasTitleText.Text.Contains("聊天背景", StringComparison.Ordinal),
                        "Selecting an artwork region must retarget the single canvas and inspector.");
                    window.ArtworkWorkbench.HeroRegionButton.RaiseEvent(
                        new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));

                    var settings = (Dictionary<string, ThemeVisualSettings>)(
                        typeof(MainWindow).GetField("_themeVisualSettings", flags)?.GetValue(window)
                        ?? throw new MissingFieldException(nameof(MainWindow), "_themeVisualSettings"));
                    window.ArtworkWorkbench.Inspector.BrightnessSlider.Value = 125;
                    Ensure(settings["editor.probe"].Light.Hero.Brightness == 125 &&
                           window.ArtworkWorkbench.UndoButton.IsEnabled,
                        "A live slider edit must enter the per-theme undo history.");

                    window.ArtworkWorkbench.UndoButton.RaiseEvent(
                        new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    Ensure(settings["editor.probe"].Light.Hero.Brightness == 100 &&
                           window.ArtworkWorkbench.RedoButton.IsEnabled,
                        "Undo must restore the previous complete theme settings snapshot.");
                    window.ArtworkWorkbench.RedoButton.RaiseEvent(
                        new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    Ensure(settings["editor.probe"].Light.Hero.Brightness == 125,
                        "Redo must restore the reverted image adjustment.");

                    window.ArtworkWorkbench.Inspector.BasicGroupButton.RaiseEvent(
                        new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    window.ArtworkWorkbench.Inspector.ResetGroupButton.RaiseEvent(
                        new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    Ensure(settings["editor.probe"].Light.Hero.Brightness == 100,
                        "The reset button must reset the visible parameter group through the main editor state.");
                    window.ArtworkWorkbench.UndoButton.RaiseEvent(
                        new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    Ensure(settings["editor.probe"].Light.Hero.Brightness == 125,
                        "A parameter-group reset must remain undoable.");

                    window.DisplayPreferencesPage.MotionComboBox.SelectedValue = "reduced";
                    window.DisplayPreferencesPage.TextScaleComboBox.SelectedValue = "large";
                    window.DisplayPreferencesPage.DensityComboBox.SelectedValue = "spacious";

                    await Task.Delay(220);
                    using var savedStore = new UiPreferencesStore(dataDirectory);
                    var saved = savedStore.Load();
                    Ensure(saved.SchemaVersion == UiPreferences.CurrentSchemaVersion &&
                           saved.ThemeVisualOverrides["editor.probe"].Display is
                           { MotionIntensity: "reduced", TextScale: "large", Density: "spacious" },
                        "Display preferences must persist with the current theme without a separate profile workflow.");
                }
                catch (System.Reflection.TargetInvocationException exception)
                {
                    failure = exception.InnerException ?? exception;
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
                finally
                {
                    if (window is not null) await window.DisposeAsync();
                    dispatcher.BeginInvokeShutdown(System.Windows.Threading.DispatcherPriority.Background);
                }
            });
            System.Windows.Threading.Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        try
        {
            if (failure is not null)
            {
                throw new InvalidOperationException(
                    "The Artwork Workbench 3.0 history and display-settings workflow failed.",
                    failure);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
        return Task.CompletedTask;
    }

    static async Task PersonalImagesAreStoredSafelyAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), $"tessalume-personal-images-{Guid.NewGuid():N}");
        var dataDirectory = Path.Combine(root, "data");
        Directory.CreateDirectory(dataDirectory);
        try
        {
            var sourcePath = Path.Combine(root, "background.png");
            await File.WriteAllBytesAsync(sourcePath, OnePixelPng);
            var store = new Tessalume.App.Features.Personalization.PersonalImageStore(dataDirectory);
            var storedPath = await store.ImportAsync(sourcePath);
            var duplicatePath = await store.ImportAsync(sourcePath);
            var renamed = Path.Combine(root, "download.webp");
            await File.WriteAllBytesAsync(renamed, OnePixelPng);
            var renamedPaths = await Task.WhenAll(store.ImportAsync(renamed), store.ImportAsync(renamed));
            Ensure(renamedPaths.All(path => path == storedPath) && storedPath.EndsWith(".png", StringComparison.Ordinal) &&
                   (await File.ReadAllBytesAsync(store.ResolvePath(storedPath)!)).SequenceEqual(OnePixelPng),
                "A renamed PNG must keep its original bytes and share the canonical PNG entry.");
            var absolutePath = store.ResolvePath(storedPath);
            var runtimeSettings = store.ResolveForRuntime(new ThemeVisualSettings
            {
                Light = new ThemeVisualModeSettings
                {
                    Hero = new ThemeArtworkAdjustment { CustomImagePath = storedPath },
                },
            });

            Ensure(storedPath == duplicatePath &&
                   storedPath.StartsWith("personalization/images/", StringComparison.Ordinal) &&
                   absolutePath is not null && File.Exists(absolutePath) &&
                   runtimeSettings.Light.Hero.CustomImagePath == absolutePath,
                "Personal images must be content-addressed inside the portable data directory and resolve only at runtime.");
            Ensure(store.ResolvePath("../outside.png") is null &&
                   store.ResolvePath(Path.Combine(root, "outside.png")) is null,
                "Personal image references must never escape the dedicated image store.");

            var unsupportedPath = Path.Combine(root, "background.txt");
            await File.WriteAllTextAsync(unsupportedPath, "not an image");
            var rejected = false;
            try
            {
                _ = await store.ImportAsync(unsupportedPath);
            }
            catch (InvalidDataException)
            {
                rejected = true;
            }
            Ensure(rejected, "Unsupported personal image extensions must be rejected before persistence.");

            var disguisedPath = Path.Combine(root, "disguised.png");
            await File.WriteAllTextAsync(disguisedPath, "not really a png");
            rejected = false;
            try
            {
                _ = await store.ImportAsync(disguisedPath);
            }
            catch (InvalidDataException)
            {
                rejected = true;
            }
            Ensure(rejected, "A supported extension must not allow non-image data.");

            var corruptPngPath = Path.Combine(root, "corrupt-frame.png");
            await File.WriteAllBytesAsync(corruptPngPath, OnePixelPng[..16]);
            rejected = false;
            try
            {
                _ = await store.ImportAsync(corruptPngPath);
            }
            catch (InvalidDataException)
            {
                rejected = true;
            }
            Ensure(rejected,
                "A signature-correct image with an undecodable frame must be rejected before persistence.");

            var truncatedPath = Path.Combine(root, "truncated.png");
            await File.WriteAllBytesAsync(
                truncatedPath,
                [137, 80, 78, 71, 13, 10, 26, 10]);
            rejected = false;
            try
            {
                _ = await store.ImportAsync(truncatedPath);
            }
            catch (InvalidDataException)
            {
                rejected = true;
            }
            Ensure(rejected,
                "A signature-correct but undecodable personal image must be rejected before persistence.");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    static Task WpfShellLoadsSplitResourcesAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), $"tessalume-wpf-shell-{Guid.NewGuid():N}");
        var themes = Path.Combine(root, "themes");
        var data = Path.Combine(root, "data");
        Directory.CreateDirectory(themes);
        Directory.CreateDirectory(data);
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            Application? application = null;
            MainWindow? window = null;
            try
            {
                application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                window = new MainWindow(new PortableLayout(root, themes, data));
                var initialize = typeof(MainWindow).GetMethod(
                    "EnsureMainUiInitialized",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?? throw new MissingMethodException(nameof(MainWindow), "EnsureMainUiInitialized");
                initialize.Invoke(window, null);
                Ensure(window.Content is not null,
                    "The compiled MainWindow visual tree did not load.");
            }
            catch (System.Reflection.TargetInvocationException exception)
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
                    window.DisposeAsync().AsTask().GetAwaiter().GetResult();
                }
                application?.Shutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        try
        {
            if (failure is not null)
            {
                throw new InvalidOperationException("The WPF shell failed to load split resources.", failure);
            }
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }

        return Task.CompletedTask;
    }

    static Task LongProductDialogUsesScrollableBodyAsync()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            ProductDialogWindow? dialog = null;
            ProductDialogWindow? compactDialog = null;
            try
            {
                var longMessage = string.Join(
                    "\n\n",
                    Enumerable.Repeat(
                        "这是一段用于验证更新说明排版和滚动区域的长文本，标题栏与关闭按钮必须保持固定。",
                        24));
                dialog = new ProductDialogWindow(
                    "发现 Tessalume v2.0.1",
                    longMessage,
                    ProductDialogKind.Confirmation,
                    darkMode: false,
                    confirmText: "下载并安装",
                    cancelText: "取消",
                    dangerous: false);

                var surface = dialog.Content as FrameworkElement
                    ?? throw new InvalidOperationException("The product dialog surface did not load.");
                surface.Measure(new Size(480, double.PositiveInfinity));
                surface.Arrange(new Rect(0, 0, 480, surface.DesiredSize.Height));
                surface.UpdateLayout();

                Ensure(
                    dialog.DialogMessageScrollViewer.VerticalScrollBarVisibility ==
                    System.Windows.Controls.ScrollBarVisibility.Auto,
                    "Long product messages must use an automatic vertical scrollbar.");
                Ensure(dialog.DialogMessageScrollViewer.ScrollableHeight > 0,
                    "Long product messages must retain scrollable content instead of clipping it.");
                Ensure(dialog.DialogMessageScrollViewer.ViewportHeight <= 340.5,
                    "The message viewport must stay bounded so the action buttons remain visible.");
                Ensure(dialog.CloseButton.VerticalAlignment == VerticalAlignment.Top &&
                       System.Windows.Controls.Grid.GetRow(dialog.CloseButton) == 0,
                    "The close button must stay pinned to the top-right header row.");
                Ensure(System.Windows.Controls.Grid.GetRow(dialog.DialogMessageScrollViewer) == 1,
                    "The dialog message must remain separate from the fixed title bar.");

                compactDialog = new ProductDialogWindow(
                    "当前已是最新版本",
                    "你正在使用 v2.0.0，暂时没有可安装的新版本。",
                    ProductDialogKind.Information,
                    darkMode: false,
                    confirmText: "知道了",
                    cancelText: null,
                    dangerous: false);
                var compactSurface = compactDialog.Content as FrameworkElement
                    ?? throw new InvalidOperationException("The compact product dialog surface did not load.");
                compactSurface.Measure(new Size(440, double.PositiveInfinity));
                compactSurface.Arrange(new Rect(0, 0, 440, compactSurface.DesiredSize.Height));
                compactSurface.UpdateLayout();
                Ensure(compactSurface.DesiredSize.Height <= 190,
                    "Short product messages must use a compact content-driven height without a blank lower panel.");
                Ensure(compactDialog.Width <= 440.5,
                    "Short product messages must keep a focused compact width.");

                var snapshotPath = Environment.GetEnvironmentVariable("TESSALUME_DIALOG_SNAPSHOT");
                if (!string.IsNullOrWhiteSpace(snapshotPath))
                {
                    var fullSnapshotPath = Path.GetFullPath(snapshotPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(fullSnapshotPath)!);
                    var width = Math.Max(1, (int)Math.Ceiling(surface.ActualWidth));
                    var height = Math.Max(1, (int)Math.Ceiling(surface.ActualHeight));
                    var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(
                        width,
                        height,
                        96,
                        96,
                        System.Windows.Media.PixelFormats.Pbgra32);
                    bitmap.Render(surface);
                    var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                    encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                    using var stream = File.Create(fullSnapshotPath);
                    encoder.Save(stream);
                }

                var compactSnapshotPath = Environment.GetEnvironmentVariable("TESSALUME_COMPACT_DIALOG_SNAPSHOT");
                if (!string.IsNullOrWhiteSpace(compactSnapshotPath))
                {
                    var fullSnapshotPath = Path.GetFullPath(compactSnapshotPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(fullSnapshotPath)!);
                    var width = Math.Max(1, (int)Math.Ceiling(compactSurface.ActualWidth));
                    var height = Math.Max(1, (int)Math.Ceiling(compactSurface.ActualHeight));
                    var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(
                        width,
                        height,
                        96,
                        96,
                        System.Windows.Media.PixelFormats.Pbgra32);
                    bitmap.Render(compactSurface);
                    var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                    encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                    using var stream = File.Create(fullSnapshotPath);
                    encoder.Save(stream);
                }
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                compactDialog?.Close();
                dialog?.Close();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            throw new InvalidOperationException(
                "The long product dialog layout did not preserve scrolling and fixed controls.",
                failure);
        }

        return Task.CompletedTask;
    }

    static Task ArtworkAdjustmentsAreRuntimeOwnedAsync()
    {
        var normalized = new ThemeVisualSettings
        {
            Light = new ThemeVisualModeSettings
            {
                Hero = new ThemeArtworkAdjustment
                {
                    Brightness = -1,
                    Contrast = 900,
                    Saturation = -5,
                    Opacity = 400,
                    Zoom = 900,
                    OffsetX = -900,
                    OffsetY = 900,
                    Grayscale = 400,
                    HueRotation = -900,
                    Blur = 900,
                    OverlayColor = "invalid",
                    OverlayOpacity = 900,
                    GradientStrength = -50,
                    Vignette = 900,
                    BlendMode = "unsupported",
                },
            },
            Display = new ThemeDisplayPreferences
            {
                MotionIntensity = "unknown",
                TextScale = "LARGE",
                Density = "spacious",
            },
        }.Normalize();
        Ensure(normalized.Light.Hero.Brightness == 20 &&
               normalized.Light.Hero.Contrast == 180 &&
               normalized.Light.Hero.Saturation == 0 &&
               normalized.Light.Hero.Opacity == 100 &&
               normalized.Light.Hero.Zoom == 200 &&
               normalized.Light.Hero.OffsetX == -200 &&
               normalized.Light.Hero.OffsetY == 200 &&
               normalized.Light.Hero.Grayscale == 100 &&
               normalized.Light.Hero.HueRotation == -180 &&
               normalized.Light.Hero.Blur == 20 &&
               normalized.Light.Hero.OverlayColor == "#000000" &&
               normalized.Light.Hero.OverlayOpacity == 100 &&
               normalized.Light.Hero.GradientStrength == 0 &&
               normalized.Light.Hero.Vignette == 100 &&
               normalized.Light.Hero.BlendMode == "normal" &&
               normalized.Display is
               { MotionIntensity: "full", TextScale: "large", Density: "spacious" },
            "Persisted artwork values must be normalized before entering the renderer.");
        var finiteFallback = new ThemeArtworkAdjustment
        {
            Brightness = double.NaN,
            Zoom = double.PositiveInfinity,
            Blur = double.NegativeInfinity,
        }.Normalize();
        Ensure(finiteFallback.Brightness == 100 &&
               finiteFallback.Zoom == 100 &&
               finiteFallback.Blur == 0,
            "Non-finite artwork values must fall back to safe renderer defaults.");
        return Task.CompletedTask;
    }

    static Task DiagnosticsRecoveryIsAvailableAsync()
    {
        VerifyDiagnosticsPortPreferenceInteraction();
        return Task.CompletedTask;
    }

    private static void VerifyDiagnosticsPortPreferenceInteraction()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var view = new DiagnosticsView();
                var requestedPorts = new List<int?>();
                view.DebugPortPreferenceSaveRequested += (_, args) =>
                    requestedPorts.Add(args.PreferredPort);

                view.PreferredDebugPortTextBox.Text = "9229";
                view.SaveDebugPortPreferenceButton.RaiseEvent(
                    new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Ensure(requestedPorts.SequenceEqual([CodexDebugPortPolicy.CodexPlusPlusPort]),
                    "The diagnostics port editor must submit Codex++ port 9229 as a persisted preference.");

                view.PreferredDebugPortTextBox.Text = "80";
                view.SaveDebugPortPreferenceButton.RaiseEvent(
                    new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Ensure(requestedPorts.Count == 1 &&
                       view.DiagnosticPortPreferenceText.Text.Contains("1024–65535", StringComparison.Ordinal),
                    "Unsafe or malformed manual debug ports must be rejected before persistence.");

                view.PreferredDebugPortTextBox.Text = string.Empty;
                view.SaveDebugPortPreferenceButton.RaiseEvent(
                    new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Ensure(requestedPorts.Count == 2 && requestedPorts[1] is null,
                    "Clearing the diagnostics port editor must restore automatic discovery.");

                view.Render(new DiagnosticsSnapshot(
                    "C:\\Tessalume",
                    "C:\\Tessalume\\themes",
                    true,
                    CodexDebugPortPolicy.CodexPlusPlusPort,
                    true,
                    null,
                    12,
                    12,
                    true,
                    "测试主题",
                    new CompatibilityHealthSnapshot(
                        "26.810.7004.0",
                        ThemeRuntime.ContractVersion,
                        "3.0.4",
                        true,
                        false,
                        false,
                        false,
                        DateTimeOffset.Now,
                        ThemeRuntimeFailureStage.None,
                        null,
                        null),
                    DateTimeOffset.Now));
                Ensure(view.DiagnosticPortText.Text == "9229 · Codex++" &&
                       view.DiagnosticPortPreferenceText.Text.Contains("已自动连接 Codex++", StringComparison.Ordinal),
                    "A live Codex++ endpoint must be identified clearly without requiring a manual override.");
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            throw new InvalidOperationException(
                "The diagnostics debug-port preference interaction failed.",
                failure);
        }
    }

}
