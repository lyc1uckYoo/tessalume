// TESSALUME_RUNTIME_FRAGMENT: semantic page recognition, route state, and stable surface discovery
// TESSALUME_STANDALONE_ENVELOPE_START
(async () => {
// TESSALUME_STANDALONE_ENVELOPE_END
  const mountCanonicalTheme = (spec) => {
    if (!spec || typeof spec !== "object") {
      throw new TypeError("mountCanonicalTheme expects a theme specification");
    }
    const namespace = String(spec.namespace || "");
    const themeClass = String(spec.themeClass || "");
    const templateVersion = spec.templateVersion == null
      ? ""
      : String(spec.templateVersion);
    if (!/^[a-z][a-z0-9]*$/.test(namespace) || !themeClass) {
      throw new TypeError("Canonical themes require a lowercase namespace and themeClass");
    }
    if (templateVersion && templateVersion !== "1.0") {
      throw new TypeError(`Unsupported canonical theme template: ${templateVersion}`);
    }

    const html = document.documentElement;
    const marked = [];
    const surfaced = [];
    let themeDisposed = false;
    let ensureTimer = 0;
    let layoutResizeObserver = null;
    let layoutObserved = new Set();
    let layoutFrame = 0;
    let layoutTrackingStartedAt = 0;
    let layoutLastSignature = "";
    let layoutStableFrames = 0;
    let taskTitleWidthManaged = false;
    let taskTitleWidthPrevious = "";
    const chatCanvasStyles = new Map();
    const adaptiveLayout = spec.adaptiveLayout === true ||
      (spec.adaptiveLayout && typeof spec.adaptiveLayout === "object");
    const roleClass = (role) => `${namespace}-${role}`;
    const dataName = (name) => `data-${namespace}-${name}`;
    const validateTemplateStructure = () => {
      if (templateVersion !== "1.0") return;
      const stage = root.querySelectorAll("[data-theme-stage]");
      const role = (name) =>
        Array.from(root.querySelectorAll(`[data-theme-role="${name}"]`));
      const exactlyOne = [
        "hero",
        "identity",
        "task-left",
        "memory",
        "sync-panel",
        "composer-accessory",
      ];
      if (stage.length !== 1 || stage[0].parentElement !== root) {
        throw new TypeError("Template 1.0 requires one root-level data-theme-stage");
      }
      for (const name of exactlyOne) {
        const nodes = role(name);
        if (nodes.length !== 1) {
          throw new TypeError(`Template 1.0 requires exactly one ${name} role`);
        }
      }
      const rightCards = role("task-right");
      const primary = rightCards.filter(
        (node) => node.getAttribute("data-theme-priority") === "primary",
      );
      const secondary = rightCards.filter(
        (node) => node.getAttribute("data-theme-priority") === "secondary",
      );
      if (rightCards.length !== 2 || primary.length !== 1 || secondary.length !== 1) {
        throw new TypeError(
          "Template 1.0 requires one primary and one secondary task-right card",
        );
      }
      const stageNode = stage[0];
      for (const name of ["hero", "identity", "task-left", "task-right", "memory"]) {
        if (role(name).some((node) => !stageNode.contains(node))) {
          throw new TypeError(`Template 1.0 requires ${name} inside data-theme-stage`);
        }
      }
      for (const name of ["sync-panel", "composer-accessory"]) {
        if (role(name)[0].parentElement !== root) {
          throw new TypeError(`Template 1.0 requires root-level ${name}`);
        }
      }
      if (role("sync-panel")[0].getAttribute("data-theme-priority") !== "secondary") {
        throw new TypeError(
          "Template 1.0 sync-panel must hide with the secondary task card",
        );
      }
      root.setAttribute("data-tessalume-template-version", templateVersion);
    };
// TESSALUME_STANDALONE_ENVELOPE_START
  };
})()
// TESSALUME_STANDALONE_ENVELOPE_END
    const mark = (node, className) => {
      if (!node || node.classList.contains(className)) return node;
      node.classList.add(className);
      marked.push([node, className]);
      return node;
    };
    const markSurface = (node, surface) => {
      if (!node) return node;
      const previous = node.getAttribute("data-tessalume-surface");
      if (previous === surface) return node;
      node.setAttribute("data-tessalume-surface", surface);
      surfaced.push([node, previous]);
      return node;
    };
    const markMessage = (node, role) => {
      if (!node) return node;
      const previous = node.getAttribute("data-tessalume-message");
      if (previous === role) return node;
      node.setAttribute("data-tessalume-message", role);
      surfaced.push([node, previous, "data-tessalume-message"]);
      return node;
    };
    const setData = (node, name, value) => {
      if (!node) return;
      node.setAttribute(dataName(name), String(value));
    };
    // Full-view file tabs retain the chat DOM offscreen. Size alone is not a
    // visibility signal: that hidden chat can still have a 792px-wide editor.
    const isVisibleSurface = (node, options = null) => {
      if (!node?.isConnected || node.closest('[hidden],[aria-hidden="true"]')) return false;
      const inertScope = options?.allowSelfInert === true ? node.parentElement : node;
      if (inertScope?.closest('[inert]')) return false;
      const box = node.getBoundingClientRect();
      const style = getComputedStyle(node);
      const pane = node.closest('[data-app-shell-main-content-layout]');
      if (pane && pane !== node) {
        const clip = pane.getBoundingClientRect();
        if (Math.min(box.right, clip.right) - Math.max(box.left, clip.left) <= 1 ||
            Math.min(box.bottom, clip.bottom) - Math.max(box.top, clip.top) <= 1) return false;
      }
      return box.width > 0 && box.height > 0 && box.right > 0 && box.bottom > 0 &&
        box.left < window.innerWidth && box.top < window.innerHeight &&
        style.display !== "none" && style.visibility !== "hidden" && style.visibility !== "collapse";
    };
    // Submission disables the native shell with inert; it remains visible and
    // still defines the space available for cards. Inert page ancestors still
    // exclude offscreen/hidden tabs, as do all the usual visibility checks.
    const isVisibleComposerSurface = (node) => isVisibleSurface(node, { allowSelfInert: true });
    const findHome = () => {
      // The native home icon is decorative and now carries aria-hidden itself.
      // Only hidden ancestors exclude its page; the icon remains a route marker.
      const icon = queryAll(findMain(), "homeIcon", ['[data-testid="home-icon"]']).find((node) =>
        !node.closest('[hidden],[inert]') &&
        !node.parentElement?.closest('[aria-hidden="true"]') &&
        isVisibleSurface(closestFirst(node, "homeAncestor", ['[role="main"]', "main"])));
      const home = closestFirst(icon, "homeAncestor", ['[role="main"]', "main"]);
      if (!isVisibleSurface(home)) return null;
      const markHomePart = (node, part) => {
        if (!node || node.getAttribute("data-tessalume-home-part") === part) return;
        const previous = node.getAttribute("data-tessalume-home-part");
        node.setAttribute("data-tessalume-home-part", part);
        surfaced.push([node, previous, "data-tessalume-home-part"]);
      };
      const banner = icon.parentElement?.parentElement?.parentElement?.parentElement;
      if (banner && home.contains(banner)) {
        markHomePart(home.firstElementChild, "layout");
        markHomePart(banner.parentElement, "hero-region");
        markHomePart(banner, "banner");
        markHomePart(banner.firstElementChild, "banner-inner");
        markHomePart(banner.firstElementChild?.firstElementChild, "native-title");
      }
      const editor = queryFirst(home, "composerEditor", ['[data-codex-composer="true"]']);
      const composerCarrier = editor?.closest('[class*="z-20"][class*="pb-4"]');
      markHomePart(composerCarrier, "composer-carrier");
      // Mark Codex 26.1016's empty 46px toolbar without hiding future controls.
      const modeToggle = queryFirst(findMain(), "homeModeToggle", ['[class*="home-mode-toggle"]']);
      if (modeToggle && modeToggle.parentElement?.contains(home)) {
        markHomePart(modeToggle, "mode-toggle");
      }
      return home;
    };
    const findMain = () => queryAll(
      document,
      "main",
      [
        'main[data-app-shell-main-surface="default"]',
        'main[class*="MainContentSurface"]',
        "main.main-surface",
        "main",
      ],
    ).find(isVisibleSurface) || null;
    const findTaskWorkspace = (main = findMain()) =>
      queryAll(main, "workspace", [".thread-scroll-container"]).find(isVisibleSurface) || null;
    const composerAliases = new Set();
    const findComposerSurface = () => {
      const scope = findTaskWorkspace() || findHome();
      if (!scope) return null;
      // The native shell survives submission and read-only previews. The
      // editor's data-codex-composer flag is assigned later by a React effect
      // and can disappear while the shell still occupies the same space.
      const nativeSurface = queryAll(
        scope,
        "composerNativeSurface",
        ['[data-composer-surface-variant]'],
      ).find(isVisibleComposerSurface);
      const legacySurface = queryAll(
        scope,
        "composerLegacySurface",
        [".composer-surface-chrome"],
      ).find(isVisibleComposerSurface);
      const editor = queryAll(
        scope,
        "composerEditor",
        ['[data-codex-composer="true"]'],
      ).find(isVisibleSurface);
      const surface = nativeSurface || legacySurface ||
        closestFirst(editor, "composerRootAncestor", ['[class*="ComposerLayoutRoot"]']) ||
        closestFirst(editor, "composerBodyAncestor", ['[class*="ComposerLayoutBody"]'])?.parentElement ||
        null;
      if (!surface || !scope.contains(surface) || !isVisibleComposerSurface(surface)) return null;

      // Codex renamed both the composer root and footer CSS-module classes in
      // mid-2026. Keep the stable Tessalume aliases at the compatibility layer
      // so every existing theme can continue styling the native composer.
      if (!surface.classList.contains("composer-surface-chrome")) {
        surface.classList.add("composer-surface-chrome");
        composerAliases.add(surface);
      }
      // Newer Codex footers split the backdrop into a short gradient and a
      // solid floor. Only clear the empty, noninteractive decoration beside
      // this composer; the editor and status/control surfaces keep their skin.
      const surfaceBox = surface.getBoundingClientRect();
      const scrollFooter = surface.closest('[data-thread-scroll-footer="true"]');
      if (scrollFooter && scope.contains(scrollFooter)) {
        for (const backdrop of scrollFooter.children) {
          if (backdrop.getAttribute("aria-hidden") !== "true" ||
              backdrop.childNodes.length !== 0) continue;
          const backdropStyle = getComputedStyle(backdrop);
          if (backdropStyle.position === "absolute" &&
              backdropStyle.pointerEvents === "none") {
            mark(backdrop, "tessalume-composer-native-fade");
          }
        }
        // Codex 26.1016 moved the short footer fade to an absolute sibling.
        // Discover it by geometry and behavior, not a generated class name.
        const footerBox = scrollFooter.getBoundingClientRect();
        for (const candidate of scrollFooter.parentElement?.querySelectorAll('[aria-hidden="true"],[class*="fade"],[class*="from-surface"],[style*="gradient"]') || []) {
          if (candidate === scrollFooter || scrollFooter.contains(candidate)) continue;
          const style = getComputedStyle(candidate);
          const classes = typeof candidate.className === "string" ? candidate.className : "";
          const hasFadePaint = style.backgroundImage.includes("gradient") ||
            classes.includes("from-surface") || classes.includes("fade");
          if (style.position !== "absolute" || style.pointerEvents !== "none" || !hasFadePaint) continue;
          const box = candidate.getBoundingClientRect();
          const alignsWithLegacyFooter = Math.abs(box.bottom - footerBox.top) < 2, alignsWithCurrentFooter = Math.abs(box.top - footerBox.top) < 2 && box.bottom <= surfaceBox.top + 2;
          if (box.height > 0 && box.width >= footerBox.width * .8 &&
              box.right > footerBox.left && box.left < footerBox.right &&
              (alignsWithLegacyFooter || alignsWithCurrentFooter)) {
            mark(candidate, "tessalume-composer-native-fade");
          }
        }
      }
      let bottomCarrier = surface.parentElement;
      while (bottomCarrier && bottomCarrier !== document.body) {
        const carrierStyle = getComputedStyle(bottomCarrier);
        const carrierBottom = parseFloat(carrierStyle.bottom);
        const carrierBox = bottomCarrier.getBoundingClientRect();
        const isBottomPositioned = carrierStyle.position === "sticky" ||
          carrierStyle.position === "absolute" ||
          carrierStyle.position === "fixed";
        if (isBottomPositioned &&
            Number.isFinite(carrierBottom) &&
            Math.abs(carrierBottom) < .5 &&
            carrierBox.width >= surfaceBox.width) {
          break;
        }
        bottomCarrier = bottomCarrier.parentElement;
      }
      if (bottomCarrier && bottomCarrier !== document.body) {
        const carrierBox = bottomCarrier.getBoundingClientRect();
        // Current Codex builds place the native fade outside the composer
        // carrier in a sibling sticky spacer. Search their nearest shared
        // layout parent so both the legacy nested and current sibling shapes work.
        const fadeSearchRoot = bottomCarrier.parentElement || bottomCarrier;
        const nativeFade = Array.from(fadeSearchRoot.querySelectorAll(
          '[class*="gradient"],[class*="from-surface"],[style*="gradient"]',
        ))
          .find((node) => {
            if (node === surface || node.contains(surface) || surface.contains(node)) return false;
            const style = getComputedStyle(node);
            if (style.pointerEvents !== "none" || style.position !== "absolute") return false;
            const className = typeof node.className === "string" ? node.className : "";
            if (!style.backgroundImage.includes("linear-gradient") &&
                !className.includes("bg-gradient")) return false;
            const box = node.getBoundingClientRect();
            return box.width >= carrierBox.width * .8 &&
              box.height >= surfaceBox.height &&
              Math.abs(box.bottom - carrierBox.bottom) < 2;
          });
        mark(nativeFade, "tessalume-composer-native-fade");
        const nativeFadeCarrier = nativeFade?.parentElement;
        if (nativeFadeCarrier && !nativeFadeCarrier.contains(surface)) {
          mark(nativeFadeCarrier, "tessalume-composer-fade-carrier");
        }
      }
      const footer = queryFirst(
        surface,
        "composerFooter",
        ['[class*="ComposerLayoutFooter"]', '[class*="_footer_"]'],
      );
      if (footer && !footer.matches('[class*="_footer_"]')) mark(footer, "_footer_");
      return surface;
    };
    const findSettingsSurface = (main = findMain()) => {
      if (!main) return null;
      const configuredSurface = queryAll(
        main,
        "settingsSurface",
        [".main-surface.flex.h-full.min-h-0.flex-col"],
      ).find((surface) => queryFirst(
        surface,
        "settingsScrollChild",
        [":scope > .scrollbar-stable.flex-1.overflow-y-auto.p-panel"],
      ));
      if (configuredSurface) return configuredSurface;

      // Codex 26.810 removed the legacy main-surface token from the settings
      // carrier but retained its dedicated panel scroll viewport. Resolve the
      // carrier from that stable child instead of binding route recognition to
      // utility classes on the replaceable outer element.
      const settingsScrollChild = queryFirst(
        main,
        "settingsScrollChild",
        [
          ".scrollbar-stable.flex-1.overflow-y-auto.p-panel",
          '[data-app-shell-main-content-layout="full-bleed"] .flex-1.scrollbar-stable.overflow-y-auto:has([class*="_shell_"])',
        ],
      );
      return settingsScrollChild?.parentElement || null;
    };
    const syncRouteState = () => {
      const home = findHome();
      const isHome = Boolean(home);
      const settingsSurface = findSettingsSurface();
      const isSettings = isVisibleSurface(settingsSurface);
      const workspace = !isHome && !isSettings ? findTaskWorkspace() : null;
      const isTask = Boolean(workspace);
      const scope = workspace || home;
      for (const node of composerAliases) {
        if (scope?.contains(node) && isVisibleComposerSurface(node)) continue;
        node.classList.remove("composer-surface-chrome");
        composerAliases.delete(node);
        if (node.getAttribute("data-tessalume-surface") === "composer")
          node.removeAttribute("data-tessalume-surface");
      }
      mark(settingsSurface, roleClass("settings-surface"));
      markSurface(settingsSurface, "settings");
      html.classList.toggle(roleClass("is-home"), isHome);
      html.classList.toggle(roleClass("is-task"), isTask);
      html.classList.toggle(roleClass("is-settings"), isSettings);
      html.classList.toggle("tessalume-is-home", isHome);
      html.classList.toggle("tessalume-is-task", isTask);
      html.classList.toggle("tessalume-is-settings", isSettings);
      if (isTask || isHome || isSettings) html.classList.toggle("tessalume-task-backdrop", isTask);
      const pageKind = isHome ? "home" : isTask ? "task" : isSettings ? "settings" : "other";
      if (root.getAttribute("data-tessalume-page-kind") !== pageKind)
        root.setAttribute("data-tessalume-page-kind", pageKind);
      const nativeTabs = queryAll(document, "nativeTabStrip", ['[data-app-shell-tab-row="true"]'])
        .some((row) => isVisibleSurface(row) &&
          Boolean(row.querySelector('[role="tab"],[role="tablist"]')));
      const nativeTabValue = String(nativeTabs);
      if (root.getAttribute("data-tessalume-native-tab-strip") !== nativeTabValue)
        root.setAttribute("data-tessalume-native-tab-strip", nativeTabValue);
      return home;
    };
    const findStage = () =>
      root.querySelector("[data-theme-stage]") || root.querySelector(`.${roleClass("stage")}`);
    const syncStageGeometry = (main, stage) => {
      if (!main || !stage) return "";
      const box = main.getBoundingClientRect();
      if (!(box.width > 0 && box.height > 0)) return "";
      const workspace = findTaskWorkspace(main);
      const workspaceBox = workspace?.getBoundingClientRect();
      const canvasBox = workspaceBox && workspaceBox.width > 0 &&
        workspaceBox.left >= box.left && workspaceBox.right <= box.right + 1
        ? workspaceBox
        : box;
      const pixels = (value) => `${Math.round(value * 100) / 100}px`;
      if (!chatCanvasStyles.has(main)) {
        chatCanvasStyles.set(main, {
          left: main.style.getPropertyValue("--tessalume-chat-canvas-left"),
          width: main.style.getPropertyValue("--tessalume-chat-canvas-width"),
        });
      }
      main.style.setProperty("--tessalume-chat-canvas-left", pixels(canvasBox.left - box.left));
      main.style.setProperty("--tessalume-chat-canvas-width", pixels(canvasBox.width));
      const geometry = {
        left: pixels(canvasBox.left),
        top: pixels(box.top),
        width: pixels(canvasBox.width),
        height: pixels(box.height),
      };
      for (const [property, value] of Object.entries(geometry)) {
        if (stage.style[property] !== value) stage.style[property] = value;
      }
      return [canvasBox.left, box.top, canvasBox.width, box.height]
        .map((value) => Math.round(value * 4) / 4)
        .join(":");
    };
