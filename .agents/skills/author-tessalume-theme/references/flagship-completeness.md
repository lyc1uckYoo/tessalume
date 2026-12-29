# Flagship first-pass completeness

This is a blocking production checklist, not optional polish. Apply it before
image generation, before the first build and again during runtime QA.

## Contents

1. Character research gate
2. Eleven-slot art matrix
3. Per-image identity checklist
4. Required visual surface coverage
5. First-build gate
6. Runtime QA matrix

## 1. Character research gate

Use current official or primary sources where available. Write a compact
identity sheet before prompting images:

- face shape, apparent age, body type and height/proportion;
- hair color, length, silhouette, fringe and ornaments;
- eye color and characteristic expression;
- costume silhouette, materials, dominant colors and non-negotiable details;
- weapon, ability language, symbols, motifs and environmental cues;
- personality, emotional range and characteristic posture;
- distinct forms, transformations and which details change or remain invariant.

The user may provide generated references. Treat them as composition/style
references only when they conflict with official identity, unless the user
explicitly declares them authoritative. Compare face, proportions, hair,
ornaments, costume and weapon after every generation. A beautiful image with
the wrong character is a failed asset.

Do not start image generation immediately after research. Present the identity
sheet and the complete eleven-slot matrix to the user and wait for explicit
approval. Approval of the character name alone is not approval of the art plan.

## 2. Eleven-slot art matrix

Finish all eleven standard slots. Do not reuse one crop everywhere.

| Slot | Required composition |
|---|---|
| `hero-light` | Wide home banner; character biased right; left copy-safe area |
| `hero-dark` | Distinct wide banner; character biased right; left copy-safe area |
| `sidebar-light` | Tall crop; character occupies roughly 3/5-4/5; readable navigation |
| `sidebar-dark` | Distinct tall crop; character occupies roughly 3/5-4/5 |
| `chat-light` | Wide task scene; character centered so the chat viewport retains the full subject |
| `chat-dark` | Distinct centered task scene; readable contrast without mandatory dimming |
| `task-left` | Portrait crop designed for `146x234`; clear face and silhouette |
| `task-right-secondary` | Portrait crop designed for `156x278` and `138x246`; distinct pose/form |
| `task-right-primary` | Portrait crop designed for `156x278` and `138x246`; distinct pose/form |
| `memory-light` | Distinct 3:2 light scene with a clear focal object in the top 75%, visible above the text |
| `memory-dark` | Independent 3:2 dark scene with a readable focal object above the text; a plain texture is insufficient |

When a character has multiple forms, distribute them across surfaces and both
color modes. “Alternate forms” means the mode does not permanently own one
form; it does not mean placing both characters into every image or animating
between two people.

For each row record: form, pose, crop, focal point, dominant color, negative
space and intended mode. Encode the six adjustable hero/sidebar/chat
recommendations in `artwork-defaults.json`. Reject identical poses, mirrored
duplicates, simple recolors and artwork that relies on CSS to repair a wrong
composition.

## 3. Per-image identity checklist

Evaluate every generated image against the approved reference and mark each
item pass or fail before accepting the asset:

1. face shape, apparent age, expression and eye color;
2. body type, height impression, limb proportions and anatomy;
3. hair color, length, fringe, silhouette and every required ornament;
4. costume silhouette, construction, material, palette and signature details;
5. weapon, accessory, symbol and form-specific changes;
6. approved form, pose, crop, focal point and slot-specific negative space;
7. distinction from the other ten images: no copied pose, mirror or recolor;
8. image integrity: hands, overlapping parts, edges, background artifacts and
   usable resolution.

Any failed identity item blocks the image. Regenerate or correct it instead of
planning to hide the error with CSS cropping, overlays or effects. Keep this
checklist in working notes, not in the publishable theme package.

## 4. Required visual surface coverage

### Home

- Both light and dark banners select the correct asset and copy treatment.
- Check computed home type sizes in both modes. Keep the kicker and note label
  at least 13px, subtitle 16px, note value 15px, identity name 13px and status
  11px. Check wrapping at laptop widths and keep the two identity lines inside
  the shared 38px badge. Preserve the shared narrow-window visibility rules.
- If the banner image itself breathes or drifts, encode only relative motion
  deltas in `artwork-defaults.json`; keep absolute crop and image keyframes out
  of CSS, and verify full/reduced/off behavior.
- Home motion has multiple character-specific layers and at least three visual
  rhythms (for example drift, pulse and orbit). A single scan line or a row of
  generic dots is incomplete.
- Suggestion cards, hover/focus states and native home surfaces belong to the
  same art direction.

### Sidebar

- Default both sidebar images to centered cover at scale 1. Do not bake a viewport-specific width into a new theme.

- Style `aside.app-shell-left-panel` itself in light and dark mode, not only its
  child rows.
- Never cover the navigation with a full-panel `::before` background. Test both modes with the sidebar overlay at zero and confirm that text and icons remain unobscured.
- Let the shared runtime own the sidebar artwork and veil layer. Use separate
  theme decoration layers for edge lighting, symbols and navigation treatment.
- Verify project rows, thread rows, active/hover states, section headings and
  icons against both artworks.
- Preserve a large, visible character without using an opaque wash to hide it.

### Stable task canvas

- Default chat gradient strength to 50 in light mode and 0 (disabled) in dark mode. Keep adjustable stops for both, without a second overlay.

- Let the shared runtime paint the resolved character on isolated `main::before`
  and the resolved readability veil on `main::after`.
- Never position or transform `main > *` globally.
- Center the subject for chat compositions. Encode size/position and veil
  independently for light and dark mode in `artwork-defaults.json`, not CSS.
- Review dark artwork together with text, task controls and transparent
  bubbles. Keep its brightness unchanged when the result is already balanced;
  tune the image, veil or filter only when the actual composition needs it.

### Task title and environment information

- Style the task-header shell and the task-title row, including its button,
  icon, title text, status/mode badge and hover/focus behavior.
- Style the environment panel shell plus its internal sections, section
  headers, separators, item buttons, icons, counters and expanded states.
- Do not stop at coloring the outer card; native inner gray bars or default
  list rows indicate an unfinished theme.

### Messages

- Assistant and user messages have distinct, visible directional frames.
- Message fills remain transparent when chat artwork exists.
- Both message types have deliberate inner padding and content spacing; border
  alone is insufficient.
- Headings, code, links, lists, edited-file summaries and diff/status surfaces
  remain legible in both modes.
- Tables, code blocks and display math retain the native full-width or inner
  scrolling behavior; character frames must never clip structured output.

### Composer

- Give the composer itself a character-specific edge motif and focus treatment.
  Replace the starter edge and its keyframes. Keep decoration in the empty trim,
  pointer-transparent, with reduced/off motion support. Verify it on home and
  task pages in both modes alongside placeholder text and multiline input.
- Style the footer row: add button, permission badge, model picker, context
  indicator, microphone and send button, including hover/active/disabled states.
- The accessory is a recognizable weapon, sigil or character object. A generic
  circle, crown, orb or letter inside a ring is a draft.

### Theme-owned flagship components

- Left card, both right cards, captions and crops are independently tuned.
- Memory card uses character-specific text, texture, meter/sigil and animation.
- Sync panel has a designed shell, copy hierarchy, core/instrument, meter and
  state. It must not be only a scanning border plus a small ball.
- Give home motion, memory, sync and accessory separate animation rhythms.
  Respect `prefers-reduced-motion`.

Keep the three portrait cards clipped to the shared asymmetric corners with an
inset frame. Preserve the left card float and opposite-phase right card floats
in full motion, and check reduced/off modes. Keep both memory illustrations at
their natural aspect ratio above the copy. Verify the actual rendered crop.

## 5. First-build gate

Before building, search for and remove:

- `data-theme-draft`, placeholder asset paths and starter sample copy;
- generic starter keyframes or starter component markup left unchanged;
- missing `.light-only`/`.dark-only` exclusivity;
- task-title, environment-panel or composer-footer selectors with no skin;
- message frames without padding;
- dark chat art whose real contrast and readability have not been reviewed;
- duplicated selectors or declarations appended outside sections 01-13.
- missing or invalid artwork defaults, or any adjustable image crop/effect/veil
  or image motion still hidden on the three CSS artwork layers.
- any direct CSS reference to `hero-*`, `sidebar-*` or `chat-*`, or a changed
  shipped recommendation whose `defaultsVersion` was not incremented.

The contract validator catches objective remnants. Qualitative checks still
require visual review. Use the live app when available or the local fixture below.
Never infer success from a manifest, CSS selector or screenshot file alone.

## 6. Runtime QA matrix

In a repository checkout, `scripts/preview_theme.py` runs the shared runtime in
a temporary browser context against synthetic page markup. Use Python Playwright
with local Chrome, Edge or Chromium. Save outputs outside the theme. Inspect the
four images plus the computed metrics. Use a second viewport for typography or
adaptive-layout changes. The fixture does not reproduce Codex itself, user
overrides, WPF resolution or all native editor states. Check these separately.
Never write personal settings or use Computer Use for these checks.

- Inspect actual rendered type sizes and wrapping, especially at 1366×768.
- Check the sidebar at two aspect ratios. Neutralize image effects in a fixture
  to distinguish an unwanted foreground wash from an intended artwork veil.
- Verify a short user bubble, long reply, code and file output. Empty backgrounds
  still need directional frames. Confirm both title and environment controls.
- Check each card at two animation phases. Ensure the meter has nonzero dimensions.
  Review both memory scenes at displayed size. Confirm the accessory and sync
  panel clear the editor and moving cards. Confirm motion-off and OS reduction.
- Test an empty editor, focused multiline input and active generation. Decorations
  must leave caret, text, controls, menus and click targets clear.

Check all four primary states: home light, home dark, task light and task dark.
Then test task-to-task, task-to-home and home-to-task navigation, environment
panel open/closed, composer focus/disabled states and adaptive card hiding.

Before judging screenshots, prove the current payload is active with a
build-specific class, SVG group, asset URL, keyframe name or computed style.
The full build does not refresh an already injected theme automatically.
