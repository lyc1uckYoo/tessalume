using Tessalume.App.Features.Personalization.ArtworkWorkbench.Application;
using Tessalume.App.Features.Personalization.ArtworkWorkbench.Domain;
using Tessalume.App.Features.Personalization.ArtworkWorkbench.Infrastructure;

internal static partial class TestSuite
{
    private static string ArtworkSampleDirectory() =>
        PublishedThemeDirectories().First(path => File.Exists(Path.Combine(path, "artwork-defaults.json")));

    private static async Task DeveloperArtworkDefaultsRoundTripAsync()
    {
        var source = ArtworkSampleDirectory();
        var package = (await new ThemePackageLoader().LoadAsync(source)).Package!;
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var folder = root.CreateSubdirectory("example").FullName;
            foreach (var file in new[] { "manifest.json", "artwork-defaults.json" })
                File.Copy(Path.Combine(source, file), Path.Combine(folder, file));
            var settings = Path.Combine(root.FullName, "ui-settings.json");
            var crop = new ThemeArtworkPlacementSpec
            {
                PositionX = ThemeArtworkPositionValue.Percent(32.75),
                PositionY = ThemeArtworkPositionValue.Pixels(-17),
                Geometry = new ThemeArtworkGeometry { MirrorX = true, Scale = 1.25 },
            };
            var edit = new ThemeArtworkOverride
            {
                CompositionMode = ThemeArtworkCompositionMode.Custom,
                Placement = crop,
                Opacity = 73,
            };
            var preferences = new UiPreferences();
            preferences.ThemeVisualOverrides[package.Manifest.Id] = new()
            {
                Dark = new() { Sidebar = edit, TaskLeft = edit with { CustomImagePath = "private.jpg" } },
                Display = new() { TextScale = "large" },
            };
            await File.WriteAllTextAsync(settings, JsonSerializer.Serialize(preferences));
            var path = Path.Combine(folder, "artwork-defaults.json");
            var options = ArtworkWebIndentedJsonOptions;
            var original = JsonSerializer.Deserialize<ThemeArtworkDefaultsDocument>(await File.ReadAllTextAsync(path), options)!;
            string? saved = null;
            for (var pass = 0; pass < 2; pass++)
            {
                using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("python.exe")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    ArgumentList = { Path.Combine(FindRepositoryRoot(), "tools", "sync_artwork_defaults.py"), root.FullName, settings },
                })!;
                await process.WaitForExitAsync();
                var json = await File.ReadAllTextAsync(path);
                Ensure(process.ExitCode == 0 && !json.Contains("private.jpg") && (saved is null || saved == json),
                    "Replaying a saved edit must be idempotent and exclude personal paths.");
                saved = json;
            }
            var copy = package with { RootDirectory = folder, ArtworkDefaultsPath = path };
            var loaded = await new ArtworkThemeDefaultsStore().LoadAsync(copy);
            Ensure(loaded.IsExact, loaded.Diagnostic ?? "Rebuilt recommendations must load without fallback.");
            var adapted = loaded.Defaults;
            var legacy = System.Text.Json.Nodes.JsonNode.Parse(saved!)!;
            legacy["defaultsVersion"] = "1.0.0";
            await File.WriteAllTextAsync(path, legacy.ToJsonString());
            var reloaded = await new ArtworkThemeDefaultsStore().LoadAsync(copy);
            Ensure(reloaded.IsExact && reloaded.Defaults.Slots.Sidebar.Dark.Placement == adapted.Slots.Sidebar.Dark.Placement,
                "Older artwork metadata must not trigger fallback or change the crop.");
            var result = ThemeArtworkSettingsResolver.Resolve(adapted, null).Settings;
            Ensure(result.Dark.Sidebar.Placement == crop && result.Dark.TaskLeft.Placement == crop &&
                   result.Dark.TaskLeft.CompositionMode == ThemeArtworkCompositionMode.Custom &&
                   result.Dark.Sidebar.Opacity == 73 && result.Display.TextScale == "large" &&
                   adapted.Slots.Sidebar.Light.Placement == original.Slots.Sidebar.Light.Placement &&
                   ThemeArtworkSettingsResolver.CreateSparseOverride(adapted, result).IsEmpty,
                "Saved artwork should load as defaults without changing the other mode or creating fresh overrides.");
        }
        finally
        {
            root.Delete(true);
        }
    }

    private static async Task VerifyPublishedArtworkAsync(ThemePackage package)
    {
        var id = package.Manifest.Id;
        var defaults = await new ArtworkThemeDefaultsStore().LoadAsync(package);
        Ensure(defaults.IsExact, $"{id}: {defaults.Diagnostic ?? "Could not load artwork defaults."}");
        ThemeArtworkDefaultsValidator.Validate(defaults.Defaults);
        var resolution = ThemeArtworkSettingsResolver.Resolve(defaults.Defaults, null);
        foreach (var (region, mode, slot, resolved) in EnumerateArtworkSlots(defaults.Defaults, resolution))
        {
            Ensure(package.AssetPaths.TryGetValue(slot.Asset, out var path) && File.Exists(path),
                $"{id} {region}/{mode} references missing artwork {slot.Asset}.");
            var placement = ThemeArtworkPlacementParser.Parse(slot.Placement);
            Ensure(resolved.AssetKey == slot.Asset && resolved.Adjustment.ThemeAssetKey == slot.Asset &&
                   resolved.Adjustment.Placement == placement && resolved.UserOverride is null,
                $"{id} {region}/{mode} did not resolve to the declared asset and placement.");
            var target = region switch
            {
                "sidebar" => new ArtworkSize(260d, 800d),
                "chat" => new ArtworkSize(1440d, 900d),
                _ => new ArtworkSize(1440d, 420d),
            };
            var projection = ArtworkPlacementMapper.Project(placement, new ArtworkSize(1200, 800), target);
            Ensure(projection.RenderedImage.IsValid && projection.SizeCss == placement.SizeCss &&
                   projection.PositionCss == placement.PositionCss,
                $"{id} {region}/{mode} cannot be projected consistently.");
        }
    }

    private static IEnumerable<(
        string Region,
        string Mode,
        ThemeArtworkDefaultSlot Slot,
        ThemeArtworkSlotResolution Resolution)> EnumerateArtworkSlots(
        ThemeArtworkDefaultsDocument defaults,
        ThemeVisualSettingsResolution resolution)
    {
        yield return ("hero", "light", defaults.Slots.Hero.Light, resolution.Light.Hero);
        yield return ("hero", "dark", defaults.Slots.Hero.Dark, resolution.Dark.Hero);
        yield return ("sidebar", "light", defaults.Slots.Sidebar.Light, resolution.Light.Sidebar);
        yield return ("sidebar", "dark", defaults.Slots.Sidebar.Dark, resolution.Dark.Sidebar);
        yield return ("chat", "light", defaults.Slots.Chat.Light, resolution.Light.Chat);
        yield return ("chat", "dark", defaults.Slots.Chat.Dark, resolution.Dark.Chat);
    }
}
