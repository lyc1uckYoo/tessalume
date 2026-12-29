// TESSALUME_RUNTIME_FRAGMENT: payload bootstrap, assets, and Template 1.0 rendering
(async () => {
  const RUNTIME_KEY = "__TESSALUME_RUNTIME__";
  const themeId = __TESSALUME_PAYLOAD_THEME_ID_JSON__;
  const templateCssText = __TESSALUME_PAYLOAD_TEMPLATE_CSS_JSON__;
  const cssText = __TESSALUME_PAYLOAD_CSS_JSON__;
  const hasThemeScript = __TESSALUME_PAYLOAD_HAS_SCRIPT__;
  const stagedAssetDataUrls = window.__TESSALUME_STAGED_ASSETS__;
  const stagedVisualSettings = window.__TESSALUME_STAGED_VISUAL_SETTINGS__;
  const stagedVisualImages = window.__TESSALUME_STAGED_VISUAL_IMAGES__;
  delete window.__TESSALUME_STAGED_ASSETS__;
  delete window.__TESSALUME_STAGED_VISUAL_SETTINGS__;
  delete window.__TESSALUME_STAGED_VISUAL_IMAGES__;
  const assetDataUrls = stagedAssetDataUrls || __TESSALUME_PAYLOAD_ASSETS_JSON__;
  const config = __TESSALUME_PAYLOAD_CONFIG_JSON__;
  const allowPetOverlay = __TESSALUME_PAYLOAD_ALLOW_PET_OVERLAY__;
  const fingerprint = __TESSALUME_PAYLOAD_FINGERPRINT_JSON__;
  const compatibilityProfile = __TESSALUME_PAYLOAD_COMPATIBILITY_PROFILE_JSON__;
  const compatibilitySelectors = compatibilityProfile?.selectors || {};
  const isPetOverlay = new URLSearchParams(location.search).get("initialRoute") === "/avatar-overlay";

  const selectorList = (name, fallback = []) => {
    const configured = compatibilitySelectors[name];
    return Array.isArray(configured) && configured.length
      ? configured.filter((selector) => typeof selector === "string" && selector.trim())
      : fallback;
  };
  const queryFirst = (scope, name, fallback = []) => {
    if (!scope?.querySelector) return null;
    for (const selector of selectorList(name, fallback)) {
      try {
        const match = scope.querySelector(selector);
        if (match) return match;
      } catch { }
    }
    return null;
  };
  const queryAll = (scope, name, fallback = []) => {
    if (!scope?.querySelectorAll) return [];
    const matches = new Set();
    for (const selector of selectorList(name, fallback)) {
      try {
        scope.querySelectorAll(selector).forEach((node) => matches.add(node));
      } catch { }
    }
    return Array.from(matches);
  };
  const closestFirst = (node, name, fallback = []) => {
    if (!node?.closest) return null;
    for (const selector of selectorList(name, fallback)) {
      try {
        const match = node.closest(selector);
        if (match) return match;
      } catch { }
    }
    return null;
  };

  const disposeCompatibleRuntime = async (preserveSharedAppearance = false) => {
    if (window[RUNTIME_KEY]?.dispose) {
      await window[RUNTIME_KEY].dispose({ preserveSharedAppearance });
      return true;
    }
    for (const key of Object.getOwnPropertyNames(window)) {
      if (key === RUNTIME_KEY) continue;
      try {
        const descriptor = Object.getOwnPropertyDescriptor(window, key);
        const candidate = descriptor && "value" in descriptor ? descriptor.value : null;
        if (
          candidate &&
          typeof candidate === "object" &&
          typeof candidate.dispose === "function" &&
          typeof candidate.themeId === "string" &&
          typeof candidate.fingerprint === "string" &&
          candidate.context &&
          typeof candidate.context.mountCanonicalTheme === "function"
        ) {
          await candidate.dispose({ preserveSharedAppearance });
          return true;
        }
      } catch { continue; }
    }
    return false;
  };

  if (isPetOverlay && !allowPetOverlay) {
    if (!(await disposeCompatibleRuntime()) && window.__CODEX_DREAM_SKIN_STATE__?.cleanup) {
      window.__CODEX_DREAM_SKIN_STATE__.cleanup();
    }
    // This target was intentionally handled. Keep the marker so the desktop
    // watcher does not resend the (potentially very large) asset payload on
    // every health check just because this compact window has no theme UI.
    window.__TESSALUME_THEME_ID__ = themeId;
    return { installed: false, skipped: "pet-overlay" };
  }

  const safeThemeId = themeId.replace(/[^a-z0-9_-]/gi, "-");
  const style = document.createElement("style");
  style.id = "tessalume-theme-style";
  style.dataset.themeId = themeId;
  // Codex 26.924 inserted display:contents wrappers around the home hero.
  // Translate the historical home-only chains at injection time so existing
  // character CSS and the frozen Template 1.0 geometry keep their meaning.
  const retargetHomeCss = (source) => source.replace(
    /(\[data-tessalume-surface="home"\]|\.[a-z][a-z0-9]*-home)((?:\s*>\s*div(?::first-child|:nth-child\(2\)))+)/g,
    (selector, home, chain) => {
      const steps = Array.from(chain.matchAll(/div(:first-child|:nth-child\(2\))/g),
        (match) => match[1]);
      const part = steps.at(-1) === ":nth-child(2)" && steps.length === 4
        ? "composer-carrier"
        : steps.every((step) => step === ":first-child")
          ? ["", "layout", "hero-region", "banner", "banner-inner", "native-title"][steps.length]
          : null;
      return part ? `${home} [data-tessalume-home-part="${part}"]` : selector;
    },
  );
  // React rewrites the native composer's className while submitting. Match its
  // stable attribute as well, at the same specificity, so the editor and its
  // surrounding fade never fall back to native colors between repair passes.
  const retargetComposerCss = (source) => source.replace(
    /\.composer-surface-chrome(?![\w-])/g,
    ':is(.composer-surface-chrome,[data-composer-surface-variant])',
  );
  style.textContent = retargetComposerCss(retargetHomeCss(`${templateCssText}\n${cssText}`));
  const compatibilityStyle = document.createElement("style");
  compatibilityStyle.id = "tessalume-runtime-compatibility-style";
  compatibilityStyle.dataset.themeId = themeId;
  compatibilityStyle.textContent = retargetComposerCss(`
/* Keep compatibility packs self-contained: older app builds do not have the
   Codex 26.1016 home toolbar rule in their embedded Template 1.0 stylesheet. */
html.tessalume-theme-active.tessalume-is-home [data-tessalume-home-part="mode-toggle"]:not(:has(button,a,input,select,[role="button"],[role="tab"])) {
  display:none!important;
}
html.tessalume-theme-active.tessalume-is-home [data-tessalume-surface="home"] [data-tessalume-home-part="composer-carrier"] {
  top:0!important;
  left:auto!important;
  right:auto!important;
}
html.tessalume-theme-active :is(main,[role="main"]):has(.composer-surface-chrome) .thread-scroll-container .sticky.bottom-0.tessalume-composer-fade-carrier {
  pointer-events:none!important;
  z-index:0!important;
}
/* Home no longer sets data-composer-utility-bar-variant. Only clear the
   body paint inside the active home shell, preserving buttons and controls. */
html.tessalume-theme-active.tessalume-is-home [data-tessalume-surface="home"] .composer-surface-chrome > [data-composer-body] {
  background:transparent!important;
  box-shadow:none!important;
}
/* The native scroll fade paints a surface-colored band below the task toolbar. */
html.tessalume-theme-active.tessalume-task-backdrop main[data-tessalume-surface="main"] [data-app-shell-fade="true"][aria-hidden="true"].top-0 {
  background-image:none!important;
}
/* Codex 26.1209 moved both backdrop layers onto the footer wrapper. */
html.tessalume-theme-active .thread-scroll-container .pointer-events-none:has(> [data-thread-scroll-footer="true"])::before,
html.tessalume-theme-active .thread-scroll-container .pointer-events-none:has(> [data-thread-scroll-footer="true"])::after {
  background:transparent!important;
}
/* The solid footer backdrop can be replaced independently of the composer.
   Clear only its empty decoration from its first paint, without a JS marker. */
html.tessalume-theme-active .thread-scroll-container [data-thread-scroll-footer="true"] > [aria-hidden="true"].pointer-events-none.absolute:empty {
  background:transparent!important;
  background-color:transparent!important;
  background-image:none!important;
}
html.tessalume-theme-active:is(.tessalume-is-task,.tessalume-task-backdrop) main[data-tessalume-surface="main"]::before,
html.tessalume-theme-active:is(.tessalume-is-task,.tessalume-task-backdrop) main[data-tessalume-surface="main"]::after {
  left:var(--tessalume-chat-canvas-left,0px)!important;
  right:auto!important;
  width:var(--tessalume-chat-canvas-width,100%)!important;
}
html.tessalume-theme-active.tessalume-is-task body button.conversation-header-control[data-tessalume-surface="task-title"] {
  max-width:min(100%,var(--tessalume-task-title-primary-width,100%))!important;
}
html.tessalume-theme-active.tessalume-is-task body button.conversation-header-control[data-tessalume-surface="task-title"] > span:not(.truncate) {
  flex:none!important;
}
html.tessalume-theme-active.tessalume-is-task body [data-tessalume-surface="task-title"][data-app-shell-titlebar-content="true"] {
  max-width:var(--tessalume-task-title-primary-width,calc(100vw - 24px))!important;
}
/* Codex moved the fixed titlebar outside main. Keep its painted task header
   below the canonical stage (9), so it cannot cover the centered identity. */
html.tessalume-theme-active.tessalume-is-task header[data-app-shell-titlebar="true"]:has([data-tessalume-surface="task-header"]) {
  z-index:8!important;
}
html.tessalume-theme-active #tessalume-theme-root:is([data-tessalume-page-kind="other"],[data-tessalume-page-kind="settings"]) > *,
html.tessalume-theme-active #tessalume-theme-root[data-tessalume-native-tab-strip="true"] [data-theme-role="identity"] {
  display:none!important;
}`);
  const visualMotionStyle = document.createElement("style");
  visualMotionStyle.id = "tessalume-artwork-motion-style";
  visualMotionStyle.dataset.themeId = themeId;

  const root = document.createElement("div");
  root.id = "tessalume-theme-root";
  root.dataset.themeId = themeId;

  const managedCleanups = [];
  const assetVariables = [];
  const assetAssignments = [];
  const assetObjectUrls = [];
  const customImageObjectUrls = new Map();
  const customSlotImageKeys = new Map();
  const visualSettingVariables = new Set();
  const visualSlotStates = new Map();
  const visualImageDimensions = new Map();
  let visualSettingsTarget = document.createElement("div");
  let appearanceCommitted = false;
  let visualPlacementRevision = 0;
  let visualSurfaceResizeObserver = null;
  let definition = null;
  let disposed = false;
  let syncDisplayPreferences = () => {};

  const addCleanup = (cleanup) => {
    if (typeof cleanup !== "function") throw new TypeError("cleanup must be a function");
    managedCleanups.push(cleanup);
    return cleanup;
  };

  const assetDataUrl = (name) => {
    const value = assetDataUrls[name];
    if (!value) throw new Error(`Theme asset not found: ${name}`);
    return value;
  };

  const createObjectUrl = (dataUrl) => {
    const comma = dataUrl.indexOf(",");
    if (comma < 0 || !dataUrl.slice(0, comma).endsWith(";base64")) {
      throw new Error("Theme asset is not a base64 data URL");
    }

    const mimeType = dataUrl.slice(5, comma).split(";", 1)[0] || "application/octet-stream";
    const binary = atob(dataUrl.slice(comma + 1));
    const bytes = new Uint8Array(binary.length);
    for (let index = 0; index < binary.length; index += 1) {
      bytes[index] = binary.charCodeAt(index);
    }

    return URL.createObjectURL(new Blob([bytes], { type: mimeType }));
  };

  const createAssetObjectUrl = (dataUrl) => {
    const objectUrl = createObjectUrl(dataUrl);
    assetObjectUrls.push(objectUrl);
    return objectUrl;
  };

  try {
    for (const [name, dataUrl] of Object.entries(assetDataUrls)) {
      const variable = `--tessalume-asset-${name.replace(/[^a-z0-9_-]/gi, "-")}`;
      const objectUrl = createAssetObjectUrl(dataUrl);
      assetAssignments.push([variable, objectUrl]);
    }
  } catch (error) {
    for (const objectUrl of assetObjectUrls) URL.revokeObjectURL(objectUrl);
    throw error;
  }

  const renderTemplateV1 = (spec) => {
    if (!spec || typeof spec !== "object") {
      throw new TypeError("renderTemplateV1 expects a slot specification");
    }
    const createSlot = (slotName, role, part, priority, defaultTag) => {
      const slot = spec[slotName];
      if (!slot || typeof slot !== "object") {
        throw new TypeError(`Template 1.0 requires the ${slotName} slot`);
      }
      const tagName = String(slot.tag || defaultTag);
      if (!/^[a-z][a-z0-9-]*$/i.test(tagName)) {
        throw new TypeError(`Invalid Template 1.0 slot tag: ${tagName}`);
      }
      const element = document.createElement(tagName);
      if (slot.className) element.className = String(slot.className);
      element.setAttribute("data-theme-role", role);
      element.setAttribute("data-theme-part", part);
      if (priority) element.setAttribute("data-theme-priority", priority);
      for (const [name, value] of Object.entries(slot.attributes || {})) {
        if (/^(?:class|data-theme-(?:role|part|priority))$/i.test(name)) continue;
        element.setAttribute(name, String(value));
      }
      element.innerHTML = String(slot.html || "");
      return element;
    };
    const appendDecorations = (parent, html) => {
      if (!html) return;
      const template = document.createElement("template");
      template.innerHTML = String(html);
      parent.append(...template.content.childNodes);
    };

    const stage = document.createElement("div");
    stage.className = String(spec.stageClass || "");
    stage.setAttribute("data-theme-stage", "");
    const hero = createSlot("hero", "hero", "hero-copy", null, "section");
    const identity = createSlot("identity", "identity", "identity", null, "div");
    const taskLeft = createSlot("taskLeft", "task-left", "task-card-left", null, "aside");
    const taskSecondary = createSlot(
      "taskSecondary", "task-right", "task-card-right-secondary", "secondary", "aside");
    const taskPrimary = createSlot(
      "taskPrimary", "task-right", "task-card-right-primary", "primary", "aside");
    const memory = createSlot("memory", "memory", "memory-card", null, "aside");
    const syncPanel = createSlot("syncPanel", "sync-panel", "sync-panel", "secondary", "section");
    const composerAccessory = createSlot(
      "composerAccessory", "composer-accessory", "composer-accessory", null, "div");
    stage.append(hero, identity, taskLeft, taskSecondary, taskPrimary, memory);
    appendDecorations(stage, spec.stageDecorations);
    root.replaceChildren(stage);
    appendDecorations(root, spec.rootDecorations);
    root.append(syncPanel, composerAccessory);
    return Object.freeze({
      stage,
      hero,
      identity,
      taskLeft,
      taskSecondary,
      taskPrimary,
      memory,
      syncPanel,
      composerAccessory,
    });
  };

  let context;
// TESSALUME_STANDALONE_ENVELOPE_START
})()
// TESSALUME_STANDALONE_ENVELOPE_END
