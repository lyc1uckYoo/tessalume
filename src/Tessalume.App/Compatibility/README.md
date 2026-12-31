# Tessalume compatibility packs

The embedded files in this directory are the permanent, last-known-good baseline used by the app.
Themes do not own Codex DOM selectors. `compatibility-profile-v3.json` maps stable semantic surface
names to the current Codex selectors. Runtime source lives in `Runtime/` and is split into bootstrap,
page recognition, adaptive layout, surface decoration, and cleanup/recovery responsibilities. The
fixed `runtime-bundle.json` order is assembled into `theme-runtime-v2.js` when built-in resources are
installed or an official compatibility pack is created.

Compatibility 3.0.18 clears native prompt fills on insertion, before row decoration. It uses scoped markers for composer and chat styling and ignores menu-only mutations.

Compatibility 3.0.16 removes the native top scroll gradient from themed chats.

Compatibility 3.0.15 recognizes the conversation title button in Codex 26.1218 while preserving native tab strips and adjacent actions.

Compatibility 3.0.14 restores message decoration, home composer styling and
transparent footer layers on Codex 26.1209. Layout tracking now ignores hidden
sidebars and navigation rails. Native appearance switching and updated artwork
defaults ship separately in the 2.2.3 application.

Small official compatibility releases use tags named `compat-vX.Y.Z` and contain:

- `Tessalume-Compatibility.zip`
- `SHA256SUMS.txt`

The ZIP still contains only `compatibility-pack.json`, assembled `theme-runtime-v2.js`, and
`compatibility-profile-v3.json`. Build it with:

```powershell
.\tools\New-CompatibilityPack.ps1 -Version 3.0.18 -MinimumAppVersion 2.2.2
```

Compatibility releases must be created with GitHub's “latest” flag disabled so they never replace
the latest application release. The app accepts a pack only after validating the GitHub asset hash,
every file hash, the fixed file list, the minimum app version, runtime contract, selector schema, and
archive boundaries. Installed packs live under `data/compatibility`; the embedded baseline is never
overwritten. A runtime injection failure automatically rolls back to the previous verified pack or
the embedded baseline.
