internal static partial class TestSuite
{
    static async Task ThemeAssetsUseBlobUrlsAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var package = await LoadRepresentativePackageAsync(repositoryRoot);

        var payload = await BuildPayloadAsync(repositoryRoot, package);
        Ensure(payload.Contains("URL.createObjectURL", StringComparison.Ordinal),
            "Large theme assets must be converted to short blob URLs before entering CSS values.");
        Ensure(payload.Contains("URL.revokeObjectURL", StringComparison.Ordinal),
            "Theme blob URLs must be released when the theme is removed.");
        Ensure(!payload.Contains("setProperty(variable, `url(\"${dataUrl}\")`)", StringComparison.Ordinal),
            "Raw data URLs must not be assigned directly to CSS custom properties.");
    }

    static async Task RuntimePayloadStagesLargeAssetsSeparatelyAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var package = await LoadRepresentativePackageAsync(repositoryRoot);
        var builder = new ThemePayloadBuilder(new Dictionary<string, string>
        {
            [ThemePayloadBuilder.OpenRuntimeAdapterKey] = GetSourceRuntimeAssets(repositoryRoot).RuntimePath,
        });
        var payload = await builder.BuildRuntimeAsync(package);
        Ensure(payload.Contains("__TESSALUME_STAGED_ASSETS__", StringComparison.Ordinal),
            "Runtime payload must consume separately staged assets.");
        Ensure(payload.Length < 512 * 1024,
            $"Runtime payload unexpectedly embeds large assets ({payload.Length} characters).");
    }

    static async Task SkippedPetOverlaysRetainProcessedMarkerAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var runtime = await ReadCompatibilityRuntimeSourceAsync(repositoryRoot);
        var skippedBranchStart = runtime.IndexOf(
            "if (isPetOverlay && !allowPetOverlay)",
            StringComparison.Ordinal);
        Ensure(skippedBranchStart >= 0, "The pet-overlay skip branch is missing.");
        var skippedBranch = runtime.Substring(
            skippedBranchStart,
            Math.Min(600, runtime.Length - skippedBranchStart));
        Ensure(
            skippedBranch.Contains("window.__TESSALUME_THEME_ID__ = themeId", StringComparison.Ordinal),
            "Skipped pet overlays must be marked as processed to prevent repeated large-payload injection.");
    }

    static async Task RuntimeDisposesCompatiblePredecessorInjectionAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var runtime = await ReadCompatibilityRuntimeSourceAsync(repositoryRoot);
        Ensure(runtime.Contains("Object.getOwnPropertyNames(window)", StringComparison.Ordinal),
            "The runtime must discover an already injected compatible predecessor without retaining its brand key.");
        Ensure(runtime.Contains("} catch { continue; }", StringComparison.Ordinal),
            "Predecessor discovery must skip cross-origin Window proxies exposed by Codex.");
        Ensure(runtime.Contains("typeof candidate.context.mountCanonicalTheme === \"function\"", StringComparison.Ordinal),
            "Predecessor discovery must require the canonical Tessalume runtime shape.");
        Ensure(runtime.Contains(
                "await candidate.dispose({ preserveSharedAppearance });",
                StringComparison.Ordinal),
            "A compatible predecessor runtime must preserve the prepared successor shell during handoff.");
    }

    static async Task RuntimePreflightsAssetsBeforeReplacementAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var runtime = await ReadCompatibilityRuntimeSourceAsync(repositoryRoot);
        var scratchIndex = runtime.IndexOf(
            "let visualSettingsTarget = document.createElement(\"div\");",
            StringComparison.Ordinal);
        var prepareIndex = scratchIndex < 0
            ? -1
            : runtime.IndexOf(
                "await setVisualSettings(stagedVisualSettings || {}, stagedVisualImages || Object.create(null));",
                scratchIndex,
                StringComparison.Ordinal);
        var replacementIndex = prepareIndex < 0
            ? -1
            : runtime.IndexOf(
                "if (!(await disposeCompatibleRuntime())",
                prepareIndex,
                StringComparison.Ordinal);
        var attachIndex = replacementIndex < 0
            ? -1
            : runtime.IndexOf(
                "appendChild(style);",
                replacementIndex,
                StringComparison.Ordinal);
        var commitIndex = attachIndex < 0
            ? -1
            : runtime.IndexOf(
                "appearanceCommitted = true;",
                attachIndex,
                StringComparison.Ordinal);
        Ensure(scratchIndex >= 0 &&
               prepareIndex > scratchIndex &&
               replacementIndex > prepareIndex &&
               attachIndex > replacementIndex &&
               commitIndex > attachIndex,
            "The successor theme must prepare on a detached target before replacing and atomically committing its visible shell.");
        Ensure(!runtime.Contains("preloadAssetObjectUrl", StringComparison.Ordinal),
            "Theme switching must not synchronously decode every package asset before committing the visible shell.");
        Ensure(runtime.Contains(
                "for (const objectUrl of assetObjectUrls) URL.revokeObjectURL(objectUrl);",
                StringComparison.Ordinal),
            "Failed theme preflight must release every prepared object URL.");
    }

    static async Task RuntimeFailuresAreClassifiedAndRolledBackAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var runtimeAdapterPath = GetSourceRuntimeAssets(repositoryRoot).RuntimePath;
        var runtimeRoot = Path.Combine(repositoryRoot, "src", "Tessalume.Core", "Runtime");
        var runtimeSource = string.Concat(
            await File.ReadAllTextAsync(Path.Combine(runtimeRoot, "ThemeRuntime.cs")),
            await File.ReadAllTextAsync(Path.Combine(runtimeRoot, "ThemeRuntime.Reconciliation.cs")));
        var adapterSource = await File.ReadAllTextAsync(runtimeAdapterPath);
        Ensure(ThemeRuntime.ContractVersion == 4 &&
               adapterSource.Contains("TESSALUME_THEME_SCRIPT:", StringComparison.Ordinal) &&
               adapterSource.Contains("__TESSALUME_PAYLOAD_SCRIPT_BODY__", StringComparison.Ordinal) &&
               !adapterSource.Contains("eval(scriptText)", StringComparison.Ordinal),
            "The compatibility contract must inline theme lifecycle code without requiring CSP-blocked unsafe-eval, while retaining classified failures.");
        Ensure(runtimeSource.Contains("await CleanupTargetsAsync(targets);", StringComparison.Ordinal) &&
               runtimeSource.Contains("ThemeRuntimeFailureStage.ThemeScriptFailed", StringComparison.Ordinal),
            "Any partial multi-page application must roll every target back with a classified failure.");

        using var fixture = await ThemeFixture.CreateAsync();
        var package = (await new ThemePackageLoader().LoadAsync(fixture.Root)).Package
            ?? throw new InvalidOperationException("Runtime fixture did not load.");
        File.Delete(package.AssetPaths["hero"]);
        await using var runtime = new ThemeRuntime(
            new LoopbackCdpDiscovery(),
            new ThemePayloadBuilder(new Dictionary<string, string>
            {
                [ThemePayloadBuilder.OpenRuntimeAdapterKey] = runtimeAdapterPath,
            }));
        ThemeRuntimeException? resourceFailure = null;
        try
        {
            await runtime.PreflightAsync(CodexPackageLauncher.FindFreePort(), package);
        }
        catch (ThemeRuntimeException exception)
        {
            resourceFailure = exception;
        }
        Ensure(resourceFailure?.Stage == ThemeRuntimeFailureStage.ResourcePreflightFailed,
            "Unreadable local assets must fail before any Codex page is changed.");

        using var validFixture = await ThemeFixture.CreateAsync();
        var validPackage = (await new ThemePackageLoader().LoadAsync(validFixture.Root)).Package
            ?? throw new InvalidOperationException("Valid runtime fixture did not load.");
        ThemeRuntimeException? pageFailure = null;
        try
        {
            await runtime.PreflightAsync(CodexPackageLauncher.FindFreePort(), validPackage);
        }
        catch (ThemeRuntimeException exception)
        {
            pageFailure = exception;
        }
        Ensure(pageFailure?.Stage == ThemeRuntimeFailureStage.PageTargetsMissing,
            "A reachable test port without Codex pages must report the page-discovery stage.");
    }

    static async Task RuntimeReconcilesLateCodexTargetsAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var runtimeRoot = Path.Combine(repositoryRoot, "src", "Tessalume.Core", "Runtime");
        var source = string.Concat(
            await File.ReadAllTextAsync(Path.Combine(runtimeRoot, "ThemeRuntime.cs")),
            await File.ReadAllTextAsync(Path.Combine(runtimeRoot, "ThemeRuntime.Reconciliation.cs")));

        Ensure(source.Contains("ReconcileTargetsLoopAsync(", StringComparison.Ordinal) &&
               source.Contains("TargetReconciliationInterval", StringComparison.Ordinal) &&
               source.Contains("processedTargets.IntersectWith(currentTargetKeys);", StringComparison.Ordinal),
            "The active theme must keep discovering Codex renderer targets created after startup.");
        Ensure(source.Contains("verifyKnownTargets: iteration % KnownTargetVerificationInterval == 0", StringComparison.Ordinal) &&
               source.Contains("window.__TESSALUME_RUNTIME__?.themeId === window.__TESSALUME_THEME_ID__", StringComparison.Ordinal) &&
               source.Contains("classList.contains('tessalume-theme-active')", StringComparison.Ordinal),
            "Known renderer targets must be checked periodically and repaired if their runtime marker disappears.");
        Ensure(source.Contains("await StopWatcherCoreAsync();", StringComparison.Ordinal) &&
               source.Contains("_watcherCancellation = null;", StringComparison.Ordinal) &&
               source.Contains("_watcherTask = null;", StringComparison.Ordinal),
            "Theme replacement, restore, and shutdown must stop the previous target watcher before continuing.");
        var reconciliationStart = source.IndexOf("private async Task ReconcileTargetsAsync(", StringComparison.Ordinal);
        var reconciliationEnd = source.IndexOf("private async Task StopWatcherCoreAsync()", reconciliationStart, StringComparison.Ordinal);
        Ensure(reconciliationStart >= 0 && reconciliationEnd > reconciliationStart,
            "The late-target reconciliation routine is missing.");
        var reconciliationSource = source[reconciliationStart..reconciliationEnd];
        Ensure(!reconciliationSource.Contains("CleanupTargetsAsync", StringComparison.Ordinal) &&
               reconciliationSource.Contains("processedTargets.Remove(targetKey);", StringComparison.Ordinal),
            "A transient renderer replacement must be retried without rolling healthy Codex pages back.");
    }

    static async Task RuntimeUsesCurrentCodexSettingsServiceAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var source = await File.ReadAllTextAsync(Path.Combine(
            repositoryRoot,
            "src",
            "Tessalume.Core",
            "Runtime",
            "ThemeRuntime.cs"));

        var serviceLookup = source.IndexOf("const findSettingsService = async () =>", StringComparison.Ordinal);
        var serviceWrite = source.IndexOf("await settings.write('appearanceTheme', next);", StringComparison.Ordinal);
        var legacyWrite = source.IndexOf("await writeWithLegacyBridge();", StringComparison.Ordinal);
        Ensure(serviceLookup >= 0 &&
               source.Contains("entry?.__webpack_require__", StringComparison.Ordinal) &&
               source.Contains("cachedModule?.exports?.appServices?.settings", StringComparison.Ordinal) &&
               serviceWrite > serviceLookup,
            "Appearance switching must discover and use Codex's current renderer settings service.");
        Ensure(legacyWrite > serviceWrite &&
               source.Contains("bridge.sendMessageFromView({", StringComparison.Ordinal) &&
               source.Contains("Codex builds before the settings service", StringComparison.Ordinal),
            "The deprecated message-from-view fetch route must remain fallback-only for older Codex builds.");
    }

    static async Task RestoreRemovesPredecessorRuntimeBrandsAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var source = await File.ReadAllTextAsync(Path.Combine(
            repositoryRoot,
            "src",
            "Tessalume.Core",
            "Runtime",
            "ThemeRuntime.cs"));
        Ensure(source.Contains("window.__CODEX_THEME_STUDIO_RUNTIME__", StringComparison.Ordinal) &&
               source.Contains("delete window.__CODEX_THEME_STUDIO_THEME_ID__", StringComparison.Ordinal),
            "Restore must remove the predecessor runtime and marker after a brand migration.");
        Ensure(source.Contains("Object.getOwnPropertyNames(window)", StringComparison.Ordinal) &&
               source.Contains("candidate.context.mountCanonicalTheme", StringComparison.Ordinal) &&
               source.Contains("} catch { continue; }", StringComparison.Ordinal),
            "Restore must also discover compatible runtime brands by canonical shape.");
        Ensure(source.Contains("await _applyLock.WaitAsync(cancellationToken);", StringComparison.Ordinal),
            "Restore must serialize with live theme application.");
    }

    static async Task RuntimeDiagnosticsUseTessalumeMarkersAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var source = await File.ReadAllTextAsync(Path.Combine(
            repositoryRoot,
            "tests",
            "Tessalume.Tests",
            "RuntimeProbeCommands.cs"));
        Ensure(source.Contains(
                "window.__TESSALUME_RUNTIME__ && document.documentElement.classList.contains('tessalume-theme-active')",
                StringComparison.Ordinal),
            "Runtime mode diagnostics must select the active Tessalume runtime.");
        var predecessorClassCheck =
            "document.documentElement.classList.contains('codex-" + "dream-skin')";
        Ensure(!source.Contains(predecessorClassCheck, StringComparison.Ordinal),
            "Runtime mode diagnostics must not depend on the predecessor skin class.");
    }


    static async Task DisplayPreferencesChangeEffectiveRuntimeStylesAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var runtime = await ReadCompatibilityRuntimeSourceAsync(repositoryRoot);
        var sharedCss = await File.ReadAllTextAsync(Path.Combine(
            repositoryRoot,
            "src",
            "Tessalume.App",
            "Compatibility",
            ThemePayloadBuilder.SharedTemplateStyleFileName));

        Ensure(!sharedCss.Contains("animation-duration:.8s!important", StringComparison.Ordinal) &&
               runtime.Contains("MotionReductionFactor = .55", StringComparison.Ordinal) &&
               runtime.Contains("removeLegacyReducedMotionRule", StringComparison.Ordinal) &&
               runtime.Contains("sheet.deleteRule(index)", StringComparison.Ordinal) &&
               runtime.Contains("root.getAnimations({ subtree:true })", StringComparison.Ordinal) &&
               runtime.Contains("softenKeyframes", StringComparison.Ordinal) &&
               runtime.Contains("new DOMMatrixReadOnly", StringComparison.Ordinal) &&
               runtime.Contains("effect.setKeyframes(reduced ? softenKeyframes(frames) : frames)", StringComparison.Ordinal) &&
               runtime.Contains("animation.updatePlaybackRate(targetRate)", StringComparison.Ordinal),
            "Reduced motion must slow and soften the theme's real animations instead of forcing every animation to 0.8 seconds.");
        Ensure(runtime.Contains("collectTextTargets", StringComparison.Ordinal) &&
               runtime.Contains("getComputedStyle(node)", StringComparison.Ordinal) &&
               runtime.Contains("setManagedStyle(textStyles, node, \"font-size\"", StringComparison.Ordinal) &&
               runtime.Contains("setManagedStyle(textStyles, node, \"line-height\"", StringComparison.Ordinal),
            "Text scale must change computed native text sizes, including fixed-pixel descendants.");
        Ensure(runtime.Contains("[data-tessalume-message]", StringComparison.Ordinal) &&
               runtime.Contains("data-app-action-sidebar-thread-row", StringComparison.Ordinal) &&
               runtime.Contains("setManagedStyle(densityStyles, node, \"padding-top\"", StringComparison.Ordinal) &&
               runtime.Contains("setManagedStyle(densityStyles, node, \"height\"", StringComparison.Ordinal) &&
               runtime.Contains("setManagedStyle(densityStyles, node, \"min-height\"", StringComparison.Ordinal),
            "Density must affect both message rhythm and native sidebar rows.");
        Ensure(runtime.Contains("new MutationObserver(scheduleDisplayPreferences)", StringComparison.Ordinal) &&
               runtime.Contains("restoreManagedStyles(textStyles)", StringComparison.Ordinal) &&
               runtime.Contains("restoreManagedStyles(densityStyles)", StringComparison.Ordinal),
            "Display preferences must follow React DOM updates and restore every managed inline style on cleanup.");
        Ensure(sharedCss.Contains("data-tessalume-text-scale=\"large\"", StringComparison.Ordinal) &&
               sharedCss.Contains("data-tessalume-density=\"spacious\"", StringComparison.Ordinal),
            "Display preferences must retain immediate CSS fallbacks while semantic surfaces are discovered.");
    }

    static async Task BundledAdapterBuildsPayloadAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var package = await LoadRepresentativePackageAsync(repositoryRoot);
        var payload = await new ThemePayloadBuilder(new Dictionary<string, string>
        {
            [ThemePayloadBuilder.OpenRuntimeAdapterKey] = GetSourceRuntimeAssets(repositoryRoot).RuntimePath,
        }).BuildAsync(package);
        Ensure(!payload.Contains("__DREAM_", StringComparison.Ordinal), "A dream placeholder remained in the payload.");
        Ensure(!payload.Contains("__TESSALUME_PAYLOAD_", StringComparison.Ordinal), "A Tessalume payload placeholder remained unresolved.");
        Ensure(package.Manifest.Config.TryGetValue("title", out var titleElement), "Theme title config is missing.");
        var title = titleElement.GetString();
        Ensure(!string.IsNullOrWhiteSpace(title), "Theme title config is empty.");
        var encodedTitle = JsonSerializer.Serialize(title).Trim('"');
        Ensure(package.IsAdvanced, "The representative theme should use the open advanced lifecycle.");
        Ensure(payload.Contains("registerTheme", StringComparison.Ordinal), "Advanced theme lifecycle is missing.");
        Ensure(payload.Contains(encodedTitle, StringComparison.Ordinal), "Theme config is missing.");
    }

}
