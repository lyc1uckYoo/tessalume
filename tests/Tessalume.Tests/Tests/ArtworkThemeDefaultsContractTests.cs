using Tessalume.App.Features.Personalization.ArtworkWorkbench.Application;
using Tessalume.App.Features.Personalization.ArtworkWorkbench.Domain;
using Tessalume.App.Features.Personalization.ArtworkWorkbench.Infrastructure;

internal static partial class TestSuite
{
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
