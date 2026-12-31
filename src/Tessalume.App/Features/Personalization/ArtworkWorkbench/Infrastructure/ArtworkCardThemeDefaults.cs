using Tessalume.App.Features.Personalization.ArtworkWorkbench.Domain;
using Tessalume.Core.Runtime;
using Tessalume.Core.Themes;

namespace Tessalume.App.Features.Personalization.ArtworkWorkbench.Infrastructure;

/// <summary>
/// Adapts existing native card assets without rewriting the six authored artwork
/// defaults. Theme composition leaves native runtime card CSS and motion intact;
/// these neutral recommendations are used when editing a replacement image.
/// </summary>
internal static class ArtworkCardThemeDefaults
{
    public static ThemeArtworkDefaultsDocument Adapt(ThemeArtworkDefaultsDocument document, ThemePackage package) =>
        document with
        {
            Slots = document.Slots with
            {
                TaskLeft = Modes(package, ArtworkRegion.TaskLeft, document.Slots.TaskLeft),
                Memory = Modes(package, ArtworkRegion.Memory, document.Slots.Memory),
                TaskRightSecondary = Modes(package, ArtworkRegion.TaskRightSecondary, document.Slots.TaskRightSecondary),
                TaskRightPrimary = Modes(package, ArtworkRegion.TaskRightPrimary, document.Slots.TaskRightPrimary),
            },
        };

    private static ThemeArtworkDefaultSlotModes Modes(
        ThemePackage package, ArtworkRegion region, ThemeArtworkDefaultSlotModes defaults) => new()
        {
            Light = Slot(defaults.Light, ArtworkColorMode.Light, package, region),
            Dark = Slot(defaults.Dark, ArtworkColorMode.Dark, package, region),
        };

    private static ThemeArtworkDefaultSlot Slot(
        ThemeArtworkDefaultSlot slot, ArtworkColorMode mode, ThemePackage package, ArtworkRegion region) => slot with
        {
            Asset = ArtworkImageSourceResolver.GetAssetKey(package, region, mode),
            Placement = slot.CustomPlacement ? slot.Placement : new ThemeArtworkCssPlacement
            {
                Position = new ThemeArtworkCssPosition { X = "center", Y = "center" },
            },
        };
}
