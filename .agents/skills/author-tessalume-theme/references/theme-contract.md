# Tessalume canonical theme contract

## Ownership boundary

The Studio runtime owns:

- route detection and the `*-is-home` / `*-is-task` state;
- the persistent main, sidebar, home, window-bar, chat, message, output, and task-header bindings;
- mutation observation, resize handling, debounce timing, periodic repair, data cleanup, and unmount cleanup;
- stage geometry, composer-accessory placement, and optional panel-above-cards placement.
- resolution of original assets, theme recommendations and sparse
  per-user light/dark artwork overrides for the home hero, sidebar artwork and
  stable chat background;
- the single final background size/position, effects and veil applied to those
  three artwork layers;
- optional image-layer motion composed only from relative translation, scale
  and opacity deltas after the final static placement is resolved.

The theme package owns:

- manifest metadata and declared local assets;
- light/dark color variables and the six original artwork assets plus their
  recommendations; the shared runtime performs final asset selection;
- the original hero/sidebar/chat assets and an `artwork-defaults.json`
  recommendation for all three regions in light and dark mode;
- markup inside `#tessalume-theme-root`;
- character-specific home effects, sidebar art, cards, message frames, memory
  display, sync instrument, composer accessory, internal SVG, copy, symbols,
  and CSS-only animation;
- only the small `onEnsure` callback needed to position or reparent theme-owned elements.

Do not move runtime-owned work back into a theme.
Do not move character-owned visual identity into a generic template skin.

The three user-adjustable artwork layers must not declare their image,
background size/position, static transform, animation, filter, opacity, blend
mode or readability veil in theme CSS. `artwork-defaults.json` references the
six original manifest assets and owns the complete recommended placement and
effects plus any optional relative motion. Tessalume resolves that recommendation
with sparse user overrides and paints one final result. Decorative borders,
symbols and character animation belong on separate identity layers so user
correction never changes text, controls or card surfaces.

The repository build promotes saved developer adjustments only. Keep personal files and paths out of themes.

## Artwork motion invariant

Image motion is slot-level optional data. Use `motion.mode: "none"` when the
recommended image is static. A looping recommendation declares duration,
easing, direction and ordered keyframes from `at: 0` through `at: 100`.
Keyframes may contain only `translateX`/`translateY` px or percentage deltas,
unitless `scaleDelta` and percentage-point `opacityDelta`. `scaleDelta` is a
relative multiplier increment: the motion layer uses `1 + scaleDelta` after
the final static placement has been resolved. It never changes persisted crop,
size, position or the user's custom composition.

Do not encode absolute background size/position in motion, and do not restore
image keyframes to `skin.css`. The shared runtime owns full/reduced/off motion;
operating-system reduced-motion disables image motion. Theme-owned DOM/SVG
decoration may still use character-specific CSS keyframes on its own layers.

Flagship Template 1.0 additionally freezes shared DOM parts, sizes, positions,
alignment and adaptive priorities. Read
[template-v1.md](template-v1.md) before creating a flagship theme.

## Required lifecycle shape

Each `theme.js` must:

1. Call `registerTheme({ mount, unmount })`.
2. Call `context.renderTemplateV1(...)` once. The runtime creates the stage and roles.
3. Supply canonical slots and inner parts. Do not create role wrappers manually.
4. Call `context.mountCanonicalTheme(...)` exactly once with:
   - `namespace`;
   - `themeClass`;
   - `templateVersion: "1.0"` for flagship themes;
   - `preserveRoot: true` when markup is rendered before the call;
   - `adaptiveLayout: true` for Template 1.0;
   - optional `sidebar` data;
   - optional `onEnsure` for theme-owned geometry.
5. Keep `unmount` empty. The canonical host performs cleanup.

Forbidden in theme packages:

- `MutationObserver`, `context.observe`, route polling, custom route classes, or lifecycle timers;
- direct Codex DOM cleanup loops;
- background artwork on `.*-chat-paper::before`;
- remote assets, network fetching, or undeclared files;
- hard-coded local paths, usernames, repository paths, build output paths, or ports.

## Required semantic roles

Use these attributes even when class names and artwork differ:

| Role | Cardinality | Purpose |
|---|---:|---|
| `data-theme-stage` | 1 | Persistent overlay stage |
| `data-theme-role="hero"` | 1 | Home hero copy/effects host |
| `data-theme-role="identity"` | 1 | Top-center theme identity |
| `data-theme-role="task-left"` | 1 | Left task portrait |
| `data-theme-role="task-right"` | 2 | Primary and secondary right task portraits |
| `data-theme-role="memory"` | 1 | Left memory card |
| `data-theme-role="composer-accessory"` | 1 | Composer-side themed object |
| `data-theme-role="sync-panel"` | 1 | Secondary canonical panel above right cards |

Template 1.0 requires exactly two right cards, one primary and one secondary,
plus one secondary sync panel. Its baseline is: identity at top center, left
portrait at `4px/72px` with `146×234`, memory at `4px/334px` with `146px`
width, and two `156×278` right portraits at the bottom-right. The complete
geometry and stable `data-theme-part` names live in
[template-v1.md](template-v1.md).

## Route and background invariant

The route class changes immediately in the canonical host, so the shared runtime
paints the resolved chat asset on the stable isolated `main::before` layer without
waiting for task-message DOM. It paints the resolved gradient/readability veil on
`main::after`. Placement, mirroring, filter, opacity and both veils come only from
`artwork-defaults.json` plus user overrides; theme CSS must not redeclare them.

The shared negative artwork layers stay inside the isolated `main` stacking context
and therefore sit behind native content without changing its geometry. Never apply
`position: relative` (or any other positioning override) to `main > *`: Codex
uses fixed and absolute direct children for its title bar and work panels, and a
blanket override will stretch or displace those native surfaces.

The chat paper may keep borders and shadows, but its background remains transparent. This prevents black flashes when React replaces the conversation subtree.

Transparency applies to the message fill, not to the message identity. Both
assistant and user messages keep a visible border, directional accent or
equivalent theme-specific frame. Edited-file summaries and diff containers may
also be transparent, but their state text and boundaries remain legible.

## Manifest and package rules

- `schemaVersion`: `2`
- `engineVersion`: `2`
- `type`: `advanced`
- omit theme author and version fields. Keep the shared template declaration.
- every asset and preview must be relative, declared, present, and inside the package
- `entryPoints.artworkDefaults` must be `artwork-defaults.json`; it must validate
  against `theme-artwork-defaults-v1.schema.json`, match the manifest theme id,
  and define all six hero/sidebar/chat light/dark slots using their original
  manifest asset keys
- legacy imported themes may still receive an application fallback at runtime,
  but authored themes require the six base recommendations. Additional task card,
  memory, and display settings are optional. Asset keys identify slots independently of filenames
- every `var(--tessalume-asset-<name>)` reference in CSS must map to a manifest asset
  key `<name>`; when preserving legacy CSS, keep its old asset keys as aliases
  or deliberately rename every CSS reference
- only direct children of `themes/` are publishable packages; the build embeds only files declared by the root manifest
- keep design sources and historical alternates under ignored `.sources/`, `.references/`, or `.legacy/`
- do not publish theme-local changelogs or process notes

## Verification

Follow [the workflow](../SKILL.md) and [visual checklist](flagship-completeness.md). For runtime, C#, XAML or build-script changes run targeted tests in addition to the full build.
