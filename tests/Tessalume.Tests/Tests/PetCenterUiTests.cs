using System.Reflection;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tessalume.App.Features.Navigation;
using Tessalume.App.Features.Pets;
using Tessalume.Core.Pets;

internal static partial class TestSuite
{
    private static readonly int[] CodexIdleDurations = [1680, 660, 660, 840, 840, 1920];
    private static readonly string[] RuntimeShowcaseKeys =
    [
        "idle", "move-right", "move-left", "wave-touch", "jump",
        "blocked", "needs-input", "running", "ready",
    ];

    static Task PetPreviewClockMatchesCurrentCodexDesktopAsync()
    {
        Ensure(PetCodexMotionSchedule.RuntimeContractId ==
               "codex-desktop-v2-2026-08-19",
            "The runtime clock must expose the audited Codex compatibility revision.");
        Ensure(PetCodexMotionSchedule.TryCreate("idle", out var idle) &&
               idle.MatchesCodexState &&
               idle.LoopStartIndex == 0 &&
               idle.ActionCycleCount == 0 &&
               idle.Frames.Select(frame => frame.Row).All(row => row == 0) &&
               idle.Frames.Select(frame => frame.Column).SequenceEqual(
                   Enumerable.Range(0, 6)) &&
               idle.Frames.Select(frame => frame.DurationMilliseconds).SequenceEqual(
                   CodexIdleDurations) &&
               idle.Frames.Sum(frame => frame.DurationMilliseconds) == 6600,
            "Idle must use Codex's six slow v2 cells and exact 6.6 second loop.");

        var actions = new[]
        {
            (Key: "move-right", Row: 1, Count: 8, Step: 120, Last: 220),
            (Key: "move-left", Row: 2, Count: 8, Step: 120, Last: 220),
            (Key: "wave-touch", Row: 3, Count: 4, Step: 140, Last: 280),
            (Key: "jump", Row: 4, Count: 5, Step: 140, Last: 280),
            (Key: "blocked", Row: 5, Count: 8, Step: 140, Last: 240),
            (Key: "needs-input", Row: 6, Count: 6, Step: 150, Last: 260),
            (Key: "running", Row: 7, Count: 6, Step: 120, Last: 220),
            (Key: "ready", Row: 8, Count: 6, Step: 150, Last: 280),
        };
        foreach (var expected in actions)
        {
            Ensure(PetCodexMotionSchedule.TryCreate(expected.Key, out var sequence) &&
                   sequence.MatchesCodexState &&
                   sequence.ReturnsToIdle &&
                   sequence.ActionCycleCount == 3 &&
                   sequence.LoopStartIndex == expected.Count * 3 &&
                   sequence.Frames.Count == expected.Count * 3 + idle.Frames.Count,
                $"{expected.Key} must play exactly three Codex action cycles before idle.");
            for (var cycle = 0; cycle < 3; cycle++)
            {
                var action = sequence.Frames
                    .Skip(cycle * expected.Count)
                    .Take(expected.Count)
                    .ToArray();
                Ensure(action.Select(frame => frame.Row).All(row => row == expected.Row) &&
                       action.Select(frame => frame.Column).SequenceEqual(
                           Enumerable.Range(0, expected.Count)) &&
                       action.Take(expected.Count - 1).All(frame =>
                           frame.DurationMilliseconds == expected.Step) &&
                       action[^1].DurationMilliseconds == expected.Last,
                    $"{expected.Key} cycle {cycle + 1} must keep Codex's row, order, and delays.");
            }
            Ensure(sequence.Frames.Skip(sequence.LoopStartIndex).SequenceEqual(idle.Frames),
                $"{expected.Key} must enter the exact slow idle tail after its third cycle.");
        }

        Ensure(PetCodexMotionSchedule.TryCreate("gaze-clockwise", out var gaze) &&
               !gaze.MatchesCodexState &&
               gaze.Frames.Count == 16 &&
               gaze.Frames.Take(8).Select(frame => frame.Row).All(row => row == 9) &&
               gaze.Frames.Skip(8).Select(frame => frame.Row).All(row => row == 10),
            "The 16-direction diagnostic must use the real two atlas rows without pretending to be a Codex status.");
        Ensure(PetCodexMotionSchedule.TryCreate("showcase", out var showcase) &&
               showcase.IsShowcase &&
               !showcase.MatchesCodexState &&
               showcase.Tracks.Count == 9 &&
               showcase.Tracks.Select(track => track.Key).SequenceEqual(RuntimeShowcaseKeys) &&
               showcase.Tracks.All(track => track.LoopStartIndex == 0) &&
               showcase.Tracks[0].Frames.SequenceEqual(idle.Frames) &&
               showcase.Tracks.Skip(1).All(track =>
                   track.Frames.Count > 1 &&
                   track.Frames.All(frame => frame.Row > 0)),
            "The nine-action showcase must render nine independent real-atlas tracks, including the live idle blink cell.");
        return Task.CompletedTask;
    }

    static Task PetCenterViewRendersAndAdaptsWithoutExternalEffectsAsync()
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            $"tessalume-pet-center-ui-{Guid.NewGuid():N}");
        var themesDirectory = Path.Combine(root, "themes");
        var dataDirectory = Path.Combine(root, "data");
        Directory.CreateDirectory(themesDirectory);
        Directory.CreateDirectory(dataDirectory);
        var portableLayout = new PortableLayout(root, themesDirectory, dataDirectory);
        BuiltInAssetInstaller.EnsurePetsInstalled(portableLayout);
        var corruptPreviewPath = Path.Combine(dataDirectory, "corrupt-preview.gif");
        File.WriteAllBytes(corruptPreviewPath, [0x47]);
        var petOptions = new PetApplicationServiceOptions(
            Path.Combine(root, "codex-pets"),
            Path.Combine(root, "pet-backups"),
            Path.Combine(dataDirectory, "pet-center-state.v1.json"));
        var publishedPetRoot = Path.Combine(
            FindRepositoryRoot(),
            "pets",
            PetApplicationService.BuiltInPetId);
        var unmanagedPetDirectory = Path.Combine(
            petOptions.CodexPetsRoot,
            "existing-user-snowfluff");
        Directory.CreateDirectory(unmanagedPetDirectory);
        var unmanagedManifestPath = Path.Combine(unmanagedPetDirectory, "pet.json");
        var unmanagedSpritesheetPath = Path.Combine(unmanagedPetDirectory, "spritesheet.webp");
        File.Copy(Path.Combine(publishedPetRoot, "pet.json"), unmanagedManifestPath);
        File.Copy(Path.Combine(publishedPetRoot, "spritesheet.webp"), unmanagedSpritesheetPath);
        const string invalidManagementStateContent = "{ invalid management state";
        File.WriteAllText(petOptions.StatePath, invalidManagementStateContent);
        var unmanagedManifestHash = ComputeFileSha256(unmanagedManifestPath);
        var unmanagedSpritesheetHash = ComputeFileSha256(unmanagedSpritesheetPath);
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
            MainWindow? window = null;
            PetCenterView? view = null;
            try
            {
                PetCenterPresentationState invalidManagementState;
                PetCenterPresentationState recoveredManagementState;
                using (var service = new PetApplicationService(
                           portableLayout,
                           petOptions))
                {
                    invalidManagementState = service.RefreshAsync()
                        .GetAwaiter()
                        .GetResult();
                    service.WaitForIdleAsync().GetAwaiter().GetResult();
                    Ensure(invalidManagementState.Status == PetCenterStatus.Damaged &&
                           invalidManagementState.StatusTitle == "管理状态损坏" &&
                           invalidManagementState.PrimaryAction == PetCenterAction.RecoverState &&
                           invalidManagementState.PrimaryActionText == "归档并重建管理状态" &&
                           !invalidManagementState.CanRestoreBackup &&
                           invalidManagementState.ProtocolSummary ==
                           "图集协议 v2 · 9 种动作 · 16 向转身 · 74 有效格" &&
                           invalidManagementState.PreviewFrames.Count == 11 &&
                           invalidManagementState.PreviewFrames.Any(frame =>
                               frame.Key == "showcase" &&
                               frame.Label == "动态九宫格" &&
                               frame.ExpectedFrameCount == 8 &&
                               frame.FilePath is not null &&
                               File.Exists(frame.FilePath)),
                        "A corrupt management schema must render recovery while preserving the actual package protocol and all product previews.");

                    VerifyPetServiceTracksActiveOperations(service);
                    recoveredManagementState = service.RecoverManagementStateAsync()
                        .GetAwaiter()
                        .GetResult();
                    service.WaitForIdleAsync().GetAwaiter().GetResult();
                }
                using var recoveredStateDocument = JsonDocument.Parse(
                    File.ReadAllText(petOptions.StatePath));
                var corruptStateArchives = Directory.GetFiles(
                    dataDirectory,
                    "pet-center-state.v1.json.corrupt-*.bak",
                    SearchOption.TopDirectoryOnly);
                Ensure(recoveredManagementState.Status == PetCenterStatus.DuplicateIdConflict &&
                       recoveredManagementState.PrimaryAction == PetCenterAction.ExplainConflict &&
                       ComputeFileSha256(unmanagedManifestPath) == unmanagedManifestHash &&
                       ComputeFileSha256(unmanagedSpritesheetPath) == unmanagedSpritesheetHash &&
                       corruptStateArchives.Length == 1 &&
                       File.ReadAllText(corruptStateArchives[0]) == invalidManagementStateContent &&
                       recoveredStateDocument.RootElement.GetProperty("schemaVersion").GetInt32() == 1,
                    "Recovering management state must archive the corrupt bytes, rebuild schema 1, leave Codex pet files unchanged, and rescan them as an unmanaged conflict.");

                window = new MainWindow(
                    portableLayout,
                    petOptions);
                InvokeMainWindowMethod(window, "EnsureMainUiInitialized");
                Ensure(window.PetCenterPageHost.Child is null && window.CreatorCenterHost.Child is null,
                    "Unused creator and pet views must stay unloaded on startup.");
                InvokeMainWindowMethod(window, "NavigateTo", AppRoute.Pets);
                CompleteInfoPageTransition(window);
                view = window.PetCenterPage;

                // The product shell owns installer and process actions. This test deliberately
                // removes those subscriptions and verifies only the view's intent events.
                ClearPetCenterEventHandlers(view);
                PetCenterAction? requestedAction = null;
                view.PrimaryActionRequested += (_, action) => requestedAction = action;
                view.Render(invalidManagementState);
                view.PreviewPlayer.SetActive(true);
                AwaitWithDispatcher(view.PreviewPlayer.WaitForCurrentLoadAsync());
                VerifyEveryAnimatedPetPreview(view, invalidManagementState.PreviewFrames);
                view.PrimaryActionButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Ensure(requestedAction == PetCenterAction.RecoverState &&
                       view.RestoreBackupButton.Visibility == Visibility.Visible &&
                       !view.RestoreBackupButton.IsEnabled &&
                       view.UninstallButton.Visibility == Visibility.Visible &&
                       !view.UninstallButton.IsEnabled,
                    "The corrupt-state UI must keep every management action visible while disabling unavailable mutations.");

                var state = invalidManagementState with
                {
                    Status = PetCenterStatus.UpdateAvailable,
                    StatusTitle = "有更新",
                    StatusDetail = "新版已完整校验；更新前会先备份当前受管文件。",
                    PrimaryAction = PetCenterAction.Update,
                    PrimaryActionText = "安全更新",
                    PrimaryActionEnabled = true,
                    CanUninstall = true,
                    CanAcknowledgeSelection = false,
                    CanRestoreBackup = true,
                    LatestBackupLabel = "测试备份 · 可恢复",
                };
                view.Render(state);

                Ensure(view.InstallationStatusTitle.Text == "有更新" &&
                       view.InstallationStatusDetail.Text.Contains("备份", StringComparison.Ordinal) &&
                       Equals(view.PrimaryActionButton.Content, "安全更新") &&
                       view.PrimaryActionButton.IsEnabled &&
                       view.UninstallButton.Visibility == Visibility.Visible &&
                       view.UninstallButton.IsEnabled &&
                       view.RefreshButton.Visibility == Visibility.Visible &&
                       view.RestoreBackupButton.Visibility == Visibility.Visible &&
                       view.RestoreBackupButton.IsEnabled &&
                       view.AcknowledgeSelectionButton.Visibility == Visibility.Collapsed &&
                       view.ActivationGuidePanel.Visibility == Visibility.Collapsed &&
                       Equals(view.RestoreBackupButton.ToolTip, "测试备份 · 可恢复") &&
                       view.ProductVersionText.Text == "1.0.0" &&
                       view.ProtocolText.Text.Contains("9 种动作", StringComparison.Ordinal) &&
                       view.InstallLocationText.Text.Contains('…') &&
                       view.InstallLocationText.ToolTip is string installLocationToolTip &&
                       installLocationToolTip.Contains(root, StringComparison.OrdinalIgnoreCase),
                    "Rendering must present one truthful status, one primary action, compact metadata, and visible management tools.");

                requestedAction = null;
                view.PrimaryActionButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Ensure(requestedAction == PetCenterAction.Update,
                    "The pet primary action must continue to emit its existing state-machine intent.");
                Ensure(view.PrimaryActionButton.Focusable &&
                       view.PrimaryActionButton.IsTabStop &&
                       AutomationProperties.GetName(view.PetPreviewImage) == "飞行雪绒动态动作预览",
                    "Primary and preview controls must remain keyboard and UI Automation reachable.");

                var awaitingState = state with
                {
                    Status = PetCenterStatus.AwaitingCodexSelection,
                    StatusTitle = "等待 Codex 中选择",
                    StatusDetail = "文件已安装；需要在 Codex 中刷新并选择。",
                    PrimaryAction = PetCenterAction.OpenCodex,
                    PrimaryActionText = "打开 Codex",
                    CanAcknowledgeSelection = true,
                };
                view.Render(awaitingState);
                Ensure(view.ActivationGuidePanel.Visibility == Visibility.Visible &&
                       view.AcknowledgeSelectionButton.Visibility == Visibility.Visible &&
                       CountVisibleButtonsWithContent(view, "打开 Codex") == 1 &&
                       Equals(view.PrimaryActionButton.Content, "打开 Codex"),
                    "Awaiting selection must show one Open Codex action and one concise activation guide without duplicate instructions.");

                Ensure(ReferenceEquals(window.PetCenterPageHost.Child, view),
                    "Only the active pet view should be attached to the lazy host.");
                window.PetCenterPageHost.Child = null;
                view.Resources.MergedDictionaries.Add(new ResourceDictionary
                {
                    Source = new Uri(
                        "pack://application:,,,/Tessalume;component/Styles/MainWindowResources.xaml",
                        UriKind.Absolute),
                });
                var host = new ScrollViewer
                {
                    Content = view,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    PanningMode = PanningMode.VerticalOnly,
                    Background = Brushes.Transparent,
                };

                var viewportProfiles = new (string Name, double Width, double Height)[]
                {
                    ("1600x900 content", 1310, 853),
                    ("1366x768 content", 1076, 721),
                    ("1266x813 content", 976, 766),
                    ("900x720 content", 610, 673),
                };
                foreach (var profile in viewportProfiles)
                {
                    ArrangePetCenter(host, profile.Width, profile.Height);
                    var previewButtons = view.DailyActionsPanel.Children.OfType<ToggleButton>()
                        .Concat(view.TaskActionsPanel.Children.OfType<ToggleButton>())
                        .Concat(view.ViewActionsPanel.Children.OfType<ToggleButton>())
                        .ToArray();
                    var themeViewButton = FindPetButton(view, "查看");
                    var themeApplyButton = FindPetButton(view, "应用");
                    var visibleEssentials = new FrameworkElement[]
                    {
                        view.PreviewStage,
                        view.InstallationStatusTitle,
                        view.PrimaryActionButton,
                        view.AcknowledgeSelectionButton,
                        view.ActivationGuidePanel,
                        view.ActionSelector,
                        themeViewButton,
                        themeApplyButton,
                        view.ProductVersionText,
                        view.ProtocolText,
                        view.AuthorLicenseText,
                        view.InstallLocationText,
                        view.RefreshButton,
                        view.RestoreBackupButton,
                        view.UninstallButton,
                    };
                    Ensure(Grid.GetColumn(view.PreviewStage) == 0 &&
                           Grid.GetRow(view.PreviewStage) == 0 &&
                           Grid.GetColumn(view.ControlPanelHost) == 2 &&
                           Grid.GetRow(view.ControlPanelHost) == 0 &&
                           Grid.GetRowSpan(view.ControlPanelHost) == 1 &&
                            Grid.GetRow(view.ActionSelector) == 1 &&
                            view.PreviewStage.ActualWidth >= view.WorkspaceGrid.ActualWidth * 0.32 &&
                            view.WorkspaceSurface.ActualHeight <= 650.5 &&
                           host.ScrollableWidth <= 0.5 &&
                           host.ScrollableHeight <= 0.5 &&
                           host.ComputedVerticalScrollBarVisibility == Visibility.Collapsed &&
                           view.ActualWidth <= host.ViewportWidth + 0.5 &&
                           view.ActualHeight <= host.ViewportHeight + 0.5 &&
                           previewButtons.Length == 11 &&
                           previewButtons.All(button => button.ActualWidth > 0 && button.ActualHeight >= 24) &&
                           visibleEssentials.All(element => IsInsidePetViewport(element, host)),
                        $"The {profile.Name} pet console must keep preview, 11 actions, metadata, theme, and management controls in one viewport without scrolling.");
                }
                Ensure(view.PrimaryActionButton.ActualWidth is >= 140 and <= 155 &&
                       view.PrimaryActionButton.ActualHeight is >= 38 and <= 40 &&
                       view.AcknowledgeSelectionButton.ActualWidth is >= 115 and <= 135 &&
                       view.AcknowledgeSelectionButton.ActualHeight is >= 38 and <= 40 &&
                       view.RefreshButton.ActualHeight is >= 35 and <= 38 &&
                       view.RestoreBackupButton.ActualHeight is >= 35 and <= 38 &&
                       view.UninstallButton.ActualHeight is >= 35 and <= 38,
                    "The one-screen console must use a coordinated primary/confirmation group and consistent always-visible tools.");

                var highDpiBitmap = new RenderTargetBitmap(
                    (int)Math.Ceiling(view.ActualWidth * 2),
                    (int)Math.Ceiling(Math.Min(view.ActualHeight, 720) * 2),
                    192,
                    192,
                    PixelFormats.Pbgra32);
                highDpiBitmap.Render(view);
                Ensure(highDpiBitmap.DpiX == 192 &&
                       highDpiBitmap.DpiY == 192 &&
                       highDpiBitmap.PixelWidth >= Math.Ceiling(view.ActualWidth * 2),
                    "The arranged pet center must remain renderable at 200% DPI without changing its DIP layout.");

                view.PreviewPlayer.Select("showcase");
                view.PreviewPlayer.SetActive(true);
                AwaitWithDispatcher(view.PreviewPlayer.WaitForCurrentLoadAsync());
                Ensure((view.PreviewPlayer.IsReducedMotion
                            ? !view.PreviewPlayer.IsAnimating &&
                              view.PreviewPlayer.DecodedFrameCount == 1
                            : view.PreviewPlayer.IsAnimating &&
                              view.PreviewPlayer.DecodedFrameCount == 8) &&
                       view.PreviewPlayer.EstimatedDecodedBytes <= 24L * 1024 * 1024,
                    "The dynamic nine-panel showcase must respect the system motion preference while staying bounded.");
                view.Visibility = Visibility.Collapsed;
                InvokePetVisibilityChanged(view);
                Ensure(!view.PreviewPlayer.IsAnimating &&
                       view.PreviewPlayer.DecodedFrameCount == 0 &&
                       view.PreviewPlayer.EstimatedDecodedBytes == 0 &&
                       view.PetPreviewImage.Source is null,
                    "Collapsing the pet page must stop playback and release the selected GIF frames immediately.");
                var hiddenFrameIndex = view.PreviewPlayer.CurrentFrameIndex;
                AwaitWithDispatcher(Task.Delay(260));
                Ensure(view.PreviewPlayer.CurrentFrameIndex == hiddenFrameIndex,
                    "A hidden pet page must not advance frames in the background.");
                view.Visibility = Visibility.Visible;
                InvokePetVisibilityChanged(view);
                view.PreviewPlayer.SetActive(true);
                AwaitWithDispatcher(view.PreviewPlayer.WaitForCurrentLoadAsync());
                Ensure(view.PreviewPlayer.IsReducedMotion
                        ? !view.PreviewPlayer.IsAnimating &&
                          view.PreviewPlayer.DecodedFrameCount == 1
                        : view.PreviewPlayer.IsAnimating &&
                          view.PreviewPlayer.DecodedFrameCount == 8,
                    "A later visible route activation should resume the preview according to the system motion preference.");
                view.SetPageActive(false);
                Ensure(!view.PreviewPlayer.IsAnimating &&
                       view.PreviewPlayer.DecodedFrameCount == 0,
                    "Leaving the route must stop playback and release frames even when the control remains visible.");

                VerifyReducedMotionAndCorruptPreviewFallback(
                    invalidManagementState.PreviewFrames,
                    corruptPreviewPath);

                host.Content = null;
            }
            catch (Exception exception)
            {
                failure = exception is TargetInvocationException invocation
                    ? invocation.InnerException ?? invocation
                    : exception;
            }
            finally
            {
                view?.Dispose();
                if (window is not null)
                {
                    AwaitWithDispatcher(window.DisposeAsync().AsTask());
                }
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        try
        {
            if (failure is not null)
            {
                throw new InvalidOperationException(
                    "The Codex Pets view render, accessibility, responsive, and preview lifecycle check failed.",
                    failure);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }

        return Task.CompletedTask;
    }

    private static void VerifyEveryAnimatedPetPreview(
        PetCenterView view,
        IReadOnlyList<PetPreviewFrame> previews)
    {
        var expected = new (string Key, string Label, int Frames)[]
        {
            ("idle", "待机", 6),
            ("move-right", "向右移动", 8),
            ("move-left", "向左移动", 8),
            ("wave-touch", "挥手互动", 4),
            ("jump", "跳跃", 5),
            ("blocked", "遇到阻塞", 8),
            ("needs-input", "等待输入", 6),
            ("running", "正在工作", 6),
            ("ready", "完成待看", 6),
            ("gaze-clockwise", "16 向转身", 16),
            ("showcase", "动态九宫格", 8),
        };
        Ensure(previews.Count == expected.Length,
            "The pet center must expose all 11 animated preview entries.");

        foreach (var (key, label, frameCount) in expected)
        {
            var toggle = FindPetPreviewToggle(view, label);
            toggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            AwaitWithDispatcher(view.PreviewPlayer.WaitForCurrentLoadAsync());
            var reducedMotion = view.PreviewPlayer.IsReducedMotion;
            Ensure(view.PreviewPlayer.CurrentKey == key &&
                   view.PreviewStateText.Text == label &&
                   view.PreviewPlayer.DecodedFrameCount == (reducedMotion ? 1 : frameCount) &&
                   view.PreviewPlayer.EstimatedDecodedBytes is > 0 and <= 24L * 1024 * 1024 &&
                   view.PreviewPlayer.IsAnimating == !reducedMotion &&
                   view.PetPreviewImage.Source is BitmapSource
                   {
                       PixelWidth: > 0 and <= 720,
                       PixelHeight: > 0 and <= 720,
                   } &&
                   (!reducedMotion ||
                    view.PreviewPlayer.PlaybackDescription.Contains("减少动态", StringComparison.Ordinal)),
                $"Animated preview '{label}' must follow the system motion preference within the runtime bounds " +
                $"(key={view.PreviewPlayer.CurrentKey}, frames={view.PreviewPlayer.DecodedFrameCount}, " +
                $"bytes={view.PreviewPlayer.EstimatedDecodedBytes}, animating={view.PreviewPlayer.IsAnimating}, " +
                $"source={view.PetPreviewImage.Source?.GetType().Name ?? "null"}, " +
                $"playback={view.PreviewPlayer.PlaybackDescription}).");
            var sourceBefore = view.PetPreviewImage.Source;
            var frameBefore = view.PreviewPlayer.CurrentFrameIndex;
            if (reducedMotion)
            {
                AwaitWithDispatcher(Task.Delay(180));
                Ensure(ReferenceEquals(sourceBefore, view.PetPreviewImage.Source) &&
                       view.PreviewPlayer.CurrentFrameIndex == frameBefore,
                    $"Reduced-motion preview '{label}' must remain on its representative frame.");
            }
            else
            {
                WaitForPetFrameAdvance(
                    view.PreviewPlayer,
                    view.PetPreviewImage,
                    sourceBefore,
                    frameBefore);
                Ensure(!ReferenceEquals(sourceBefore, view.PetPreviewImage.Source) ||
                       view.PreviewPlayer.CurrentFrameIndex != frameBefore,
                    $"Animated preview '{label}' must visibly advance to a different decoded frame.");
            }
        }

        VerifyFullMotionAnimatedPreviews(previews, expected);
    }

    private static void VerifyFullMotionAnimatedPreviews(
        IReadOnlyList<PetPreviewFrame> previews,
        IReadOnlyList<(string Key, string Label, int Frames)> expected)
    {
        var image = new Image();
        var label = new TextBlock();
        using var player = new PetPreviewPlayer(
            image,
            label,
            new FixedPetMotionPreference(isReducedMotion: false));
        player.Configure(previews);
        player.SetDisplayBounds(560, 500);
        player.SetActive(true);

        foreach (var (key, expectedLabel, frameCount) in expected)
        {
            player.Select(key);
            AwaitWithDispatcher(player.WaitForCurrentLoadAsync());
            Ensure(player.CurrentKey == key &&
                   label.Text == expectedLabel &&
                   !player.IsReducedMotion &&
                   player.DecodedFrameCount == frameCount &&
                   player.EstimatedDecodedBytes is > 0 and <= 24L * 1024 * 1024 &&
                   player.IsAnimating &&
                   image.Source is BitmapSource
                   {
                       PixelWidth: > 0 and <= 720,
                       PixelHeight: > 0 and <= 720,
                   },
                $"Full-motion preview '{expectedLabel}' must decode and animate all {frameCount} catalog frames.");
            var sourceBefore = image.Source;
            var frameBefore = player.CurrentFrameIndex;
            WaitForPetFrameAdvance(player, image, sourceBefore, frameBefore);
        }
    }

    private static void WaitForPetFrameAdvance(
        PetPreviewPlayer player,
        Image image,
        ImageSource? sourceBefore,
        int frameBefore)
    {
        for (var attempt = 0; attempt < 30; attempt++)
        {
            AwaitWithDispatcher(Task.Delay(70));
            if (!ReferenceEquals(sourceBefore, image.Source) ||
                player.CurrentFrameIndex != frameBefore)
            {
                return;
            }
        }

        throw new InvalidOperationException(
            $"Preview '{player.CurrentKey}' did not advance within the bounded wait.");
    }

    private static void VerifyReducedMotionAndCorruptPreviewFallback(
        IReadOnlyList<PetPreviewFrame> previews,
        string corruptPreviewPath)
    {
        var showcase = previews.Single(preview => preview.Key == "showcase");
        var reducedImage = new Image();
        var reducedLabel = new TextBlock();
        using (var reducedPlayer = new PetPreviewPlayer(
                   reducedImage,
                   reducedLabel,
                   new FixedPetMotionPreference(isReducedMotion: true)))
        {
            reducedPlayer.Configure([showcase]);
            reducedPlayer.SetDisplayBounds(420, 455);
            reducedPlayer.SetActive(true);
            AwaitWithDispatcher(reducedPlayer.WaitForCurrentLoadAsync());
            var reducedSource = reducedImage.Source;
            Ensure(reducedPlayer.IsReducedMotion &&
                   !reducedPlayer.IsAnimating &&
                   reducedPlayer.DecodedFrameCount == 1 &&
                   reducedSource is BitmapSource &&
                   reducedPlayer.PlaybackDescription.Contains("减少动态", StringComparison.Ordinal),
                "Reduced-motion mode must decode one representative frame and keep its timer stopped.");
            AwaitWithDispatcher(Task.Delay(260));
            Ensure(ReferenceEquals(reducedSource, reducedImage.Source) &&
                   reducedPlayer.CurrentFrameIndex == 0,
                "Reduced-motion mode must never advance in the background.");
        }

        var corruptImage = new Image();
        var corruptLabel = new TextBlock();
        using var corruptPlayer = new PetPreviewPlayer(
            corruptImage,
            corruptLabel,
            new FixedPetMotionPreference(isReducedMotion: false));
        corruptPlayer.Configure(
        [
            new PetPreviewFrame(
                "corrupt",
                "损坏预览",
                corruptPreviewPath,
                ExpectedFrameCount: 2,
                SourceWidth: 2,
                SourceHeight: 2),
        ]);
        corruptPlayer.SetActive(true);
        AwaitWithDispatcher(corruptPlayer.WaitForCurrentLoadAsync());
        Ensure(corruptImage.Source is null &&
               !corruptPlayer.IsAnimating &&
               corruptPlayer.DecodedFrameCount == 0 &&
               corruptPlayer.EstimatedDecodedBytes == 0 &&
               corruptPlayer.PlaybackDescription.Contains("暂不可用", StringComparison.Ordinal),
            "A damaged GIF must fail closed without blocking the UI or retaining decoded memory.");
    }

    private static void ArrangePetCenter(ScrollViewer host, double width, double height)
    {
        host.Width = width;
        host.Height = height;
        if (host.Content is FrameworkElement content)
        {
            content.SetCurrentValue(FrameworkElement.HeightProperty, height);
        }
        var size = new Size(width, height);
        for (var pass = 0; pass < 3; pass++)
        {
            host.Measure(size);
            host.Arrange(new Rect(size));
            host.UpdateLayout();
        }
    }

    private static bool IsInsidePetViewport(FrameworkElement element, ScrollViewer host)
    {
        if (element.Visibility != Visibility.Visible ||
            element.ActualWidth <= 0 ||
            element.ActualHeight <= 0)
        {
            return false;
        }

        var origin = element.TransformToAncestor(host).Transform(new Point());
        return origin.X >= -0.5 &&
               origin.Y >= -0.5 &&
               origin.X + element.ActualWidth <= host.ViewportWidth + 0.5 &&
               origin.Y + element.ActualHeight <= host.ViewportHeight + 0.5;
    }

    private static Button FindPetButton(DependencyObject root, string content)
    {
        foreach (var childValue in LogicalTreeHelper.GetChildren(root))
        {
            if (childValue is Button { Content: string text } button &&
                string.Equals(text, content, StringComparison.Ordinal))
            {
                return button;
            }

            if (childValue is not DependencyObject child)
            {
                continue;
            }

            try
            {
                return FindPetButton(child, content);
            }
            catch (InvalidOperationException)
            {
                // Continue searching siblings until the requested product action is found.
            }
        }

        throw new InvalidOperationException($"Unable to find pet action '{content}'.");
    }

    private static ToggleButton FindPetPreviewToggle(DependencyObject root, string content)
    {
        foreach (var childValue in LogicalTreeHelper.GetChildren(root))
        {
            if (childValue is ToggleButton { Content: string text } toggle &&
                string.Equals(text, content, StringComparison.Ordinal))
            {
                return toggle;
            }

            if (childValue is not DependencyObject child)
            {
                continue;
            }

            try
            {
                return FindPetPreviewToggle(child, content);
            }
            catch (InvalidOperationException)
            {
                // Continue searching siblings until the requested animated action is found.
            }
        }

        throw new InvalidOperationException($"Unable to find pet preview '{content}'.");
    }

    private static int CountVisibleButtonsWithContent(DependencyObject root, string content)
    {
        var count = root is Button
        {
            Content: string text,
            Visibility: Visibility.Visible,
        } && string.Equals(text, content, StringComparison.Ordinal)
            ? 1
            : 0;
        foreach (var childValue in LogicalTreeHelper.GetChildren(root))
        {
            if (childValue is DependencyObject child)
            {
                count += CountVisibleButtonsWithContent(child, content);
            }
        }
        return count;
    }

    private static void ClearPetCenterEventHandlers(PetCenterView view)
    {
        foreach (var name in new[]
                 {
                     "RefreshRequested",
                     "PrimaryActionRequested",
                     "OpenCodexRequested",
                     "RecommendedThemeRequested",
                     "ApplyRecommendedThemeRequested",
                     "UninstallRequested",
                     "RestoreBackupRequested",
                     "SelectionAcknowledgementRequested",
                 })
        {
            typeof(PetCenterView).GetField(
                    name,
                    BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(view, null);
        }
    }

    private static void InvokePetVisibilityChanged(PetCenterView view)
    {
        var method = typeof(PetCenterView).GetMethod(
            "PetCenterView_IsVisibleChanged",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingMethodException(
                nameof(PetCenterView),
                "PetCenterView_IsVisibleChanged");
        method.Invoke(view, [view, new DependencyPropertyChangedEventArgs()]);
    }

    private static string SliceSource(string source, string startMarker, string endMarker)
    {
        var start = source.IndexOf(startMarker, StringComparison.Ordinal);
        var end = start < 0
            ? -1
            : source.IndexOf(endMarker, start + startMarker.Length, StringComparison.Ordinal);
        return start >= 0 && end > start ? source[start..end] : string.Empty;
    }

    private static bool AppearsInOrder(string source, params string[] markers)
    {
        var position = -1;
        foreach (var marker in markers)
        {
            position = source.IndexOf(marker, position + 1, StringComparison.Ordinal);
            if (position < 0)
            {
                return false;
            }
        }

        return true;
    }

    private static bool PublicPetOperationUsesBackgroundWrapper(
        string source,
        string methodName)
    {
        var start = source.IndexOf($" {methodName}(", StringComparison.Ordinal);
        if (start < 0)
        {
            return false;
        }

        var end = source.IndexOf("\n    public ", start + methodName.Length, StringComparison.Ordinal);
        var body = end > start ? source[start..end] : source[start..];
        return body.Contains("RunInBackgroundAsync(", StringComparison.Ordinal);
    }

    private static string ComputeFileSha256(string path) =>
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    private static void VerifyPetServiceTracksActiveOperations(PetApplicationService service)
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var begin = typeof(PetApplicationService).GetMethod("BeginOperation", flags)
            ?? throw new MissingMethodException(nameof(PetApplicationService), "BeginOperation");
        var complete = typeof(PetApplicationService).GetMethod("CompleteOperation", flags)
            ?? throw new MissingMethodException(nameof(PetApplicationService), "CompleteOperation");
        begin.Invoke(service, null);
        var idle = service.WaitForIdleAsync();
        try
        {
            Ensure(!idle.IsCompleted,
                "WaitForIdleAsync must remain pending while a tracked pet operation is active.");
        }
        finally
        {
            complete.Invoke(service, null);
        }
        idle.GetAwaiter().GetResult();
        Ensure(idle.IsCompletedSuccessfully,
            "Completing the final tracked operation must release lifecycle shutdown waiters.");
    }

    private static void AwaitWithDispatcher(Task task)
    {
        if (!task.IsCompleted)
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var frame = new DispatcherFrame();
            _ = task.ContinueWith(
                _ => dispatcher.BeginInvoke(
                    DispatcherPriority.Background,
                    new Action(() => frame.Continue = false)),
                CancellationToken.None,
                TaskContinuationOptions.None,
                TaskScheduler.Default);
            Dispatcher.PushFrame(frame);
        }

        task.GetAwaiter().GetResult();
    }

    private sealed class FixedPetMotionPreference(bool isReducedMotion) : IPetMotionPreference
    {
        public bool IsReducedMotion { get; } = isReducedMotion;

        public event EventHandler? Changed
        {
            add { }
            remove { }
        }
    }
}
