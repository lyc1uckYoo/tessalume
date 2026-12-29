// TESSALUME_RUNTIME_FRAGMENT: sidebar, message, task, output, and shared surface decoration
    const primeTaskBackdrop = (event) => {
      const target = event.target instanceof Element ? event.target : event.target?.parentElement;
      const row = target?.closest?.('[data-app-action-sidebar-thread-row]');
      const interactive = target?.closest?.("button,a,input,select,textarea");
      if (!row || (interactive && interactive !== row)) return;
      html.classList.add("tessalume-task-backdrop");
      window.setTimeout(syncRouteState, 0);
    };
    context.on(document, "click", primeTaskBackdrop);
    let observedSidebar = null;
    let sidebarObserver = null;
    let sidebarNeedsDecoration = true;
    const decorateSidebar = (aside) => {
      const sidebar = spec.sidebar;
      if (!aside || !sidebar) return;
      if (aside !== observedSidebar) {
        sidebarObserver?.disconnect();
        observedSidebar = aside;
        sidebarNeedsDecoration = true;
        sidebarObserver = new MutationObserver(() => {
          sidebarNeedsDecoration = true;
          schedule();
        });
        sidebarObserver.observe(aside, { childList:true, characterData:true, subtree:true });
      }
      if (!sidebarNeedsDecoration) return;
      sidebarNeedsDecoration = false;
      const palette = sidebar.palette || [];
      const projectTone = sidebar.projectTone || "phase";
      const threadIndex = sidebar.threadIndex || "thread";
      const threadTone = sidebar.threadTone || "";
      const projectRows = '[data-app-action-sidebar-project-row]';
      const threadRows = '[data-app-action-sidebar-thread-row]';

      aside.querySelectorAll('[data-sidebar-project-drop-zone="project-icon"]').forEach((icon, index) => {
        const row = icon.closest(projectRows);
        if (!row) return;
        // The current sidebar gives the icon its own fixed-width slot. Theme
        // heading padding and badges belong to the branch containing both the
        // icon and title, leaving the native action buttons in their own lane.
        const title = (row.getAttribute("aria-labelledby") || "").split(/\s+/)
          .map((id) => document.getElementById(id))
          .find((node) => node && row.contains(node)) || row.querySelector('[data-marquee-text]');
        let heading = icon;
        while (heading.parentElement && heading.parentElement !== row) heading = heading.parentElement;
        if (heading === icon || !title || !heading.contains(title)) heading = row;
        const headingClass = roleClass("project-heading");
        for (const previous of [row, ...row.querySelectorAll(`.${headingClass}`)]) {
          if (previous !== heading) previous.classList.remove(headingClass);
        }
        mark(heading, headingClass);
        setData(heading, "index", String(index + 1).padStart(2, "0"));
        setData(row, "index", String(index + 1).padStart(2, "0"));
        if (row && palette.length) setData(row, projectTone, palette[index % palette.length]);
      });

      if (sidebar.inheritProjectTone && threadTone) {
        let tone = palette[0] || "";
        let index = 0;
        aside.querySelectorAll(`${projectRows},${threadRows}`).forEach((row) => {
          if (row.hasAttribute("data-app-action-sidebar-project-row")) {
            tone = row.getAttribute(dataName(projectTone)) || tone;
          } else {
            setData(row, threadTone, tone);
            setData(row, threadIndex, String(++index).padStart(2, "0"));
          }
        });
      } else {
        let index = 0;
        aside.querySelectorAll(threadRows).forEach((row) => {
          setData(row, threadIndex, String(++index).padStart(2, "0"));
        });
      }

      const sections = sidebar.sections || {};
      aside.querySelectorAll("*").forEach((node) => {
        if (node.children.length !== 0) return;
        const text = node.textContent?.trim() || "";
        if (sidebar.expandLabel && text === sidebar.expandLabel) {
          mark(node, roleClass("expand-label"));
          mark(node.parentElement, roleClass("expand-row"));
        }
        if (!Object.prototype.hasOwnProperty.call(sections, text)) return;
        mark(node.parentElement, roleClass("section-label"));
        setData(node.parentElement, "section", sections[text]);
      });
    };
    // Plain prompts and attachment-only turns can omit the Markdown root.
    const messageContentSelector = [
      ...selectorList("markdownContent", [
        '[data-markdown-text-style="assistant-message"]', '[class*="MarkdownRoot-"]',
        '[class*="markdownContent-"]', '[class*="_MarkdownRoot_"]', '[class*="_markdownContent_"]',
      ]),
      ...selectorList("userMessageBubble", ['[data-user-message-bubble="true"]']),
    ].join(",");
    const decorateMarkdownSurface = (content) => {
      if (!content?.isConnected) return null;
      if (!content.matches('[data-user-message-bubble="true"]')) {
        mark(content, roleClass("markdown"));
        markSurface(content, "markdown");
      }
      if (content.querySelector('table,[role="table"],pre,.katex-display') &&
          content.getAttribute("data-tessalume-wide-content") !== "true") {
        const wideContentAttribute = "data-tessalume-wide-content";
        const previousWideContent = content.getAttribute(wideContentAttribute);
        content.setAttribute(wideContentAttribute, "true");
        surfaced.push([content, previousWideContent, wideContentAttribute]);
      }
      const unit = closestFirst(content, "messageUnitAncestor", ["[data-content-search-unit-key]"]);
      const key = unit?.getAttribute("data-content-search-unit-key") || "";
      const unitId = key.split(":").at(-1) || "";
      const label = unit?.querySelector("h4.sr-only")?.textContent?.trim() || "";
      const isUserMessage = Boolean(queryFirst(
        unit,
        "userMessageBubble",
        ['[data-user-message-bubble="true"]'],
      )) ||
        /^(?:you|你)\s*(?:said|说)/i.test(label);
      const isAssistantMessage = !isUserMessage &&
        (content.matches('[data-markdown-text-style="assistant-message"]') ||
          /^(?:chatgpt|assistant|助手)\s*(?:said|说)/i.test(label) || /^msg_/i.test(unitId));
      if (isAssistantMessage || key.endsWith(":assistant")) {
        mark(unit, roleClass("message-assistant"));
        markMessage(unit, "assistant");
      }
      if (isUserMessage || key.endsWith(":user")) {
        mark(unit, roleClass("message-user"));
        markMessage(unit, "user");
        if (unit?.querySelector('[data-user-message-bubble="true"]')) mark(unit, "tessalume-bubble-wrap");
      }
      if (isAssistantMessage || isUserMessage ||
        key.endsWith(":assistant") || key.endsWith(":user")) {
        const paper = closestFirst(unit, "chatPaperAncestor", ['[class*="thread-content-max-width"]']);
        mark(paper, roleClass("chat-paper"));
        markSurface(paper, "chat-paper");
        return unit;
      }
      return null;
    };
    const decorateTaskHeaders = () => {
      const activeHeaders = new Set();
      const activeTitles = new Set();
      queryAll(
        document,
        "taskHeader",
        ['[data-testid="app-shell-header-context-menu-surface"]'],
      ).forEach((header) => {
        // A unified file/chat tab strip reuses the old task-header element.
        // Never apply content-sized title geometry to an actual tab carrier.
        // Codex 26.1016 also wraps an ordinary task title in
        // data-app-shell-tab-row, so that attribute alone is no longer proof
        // that the header contains tabs.
        const currentTitle = header.querySelector('[data-app-shell-titlebar-content="true"]');
        const containsTabs = Boolean(header.querySelector('[role="tab"],[role="tablist"]'));
        if (!html.classList.contains("tessalume-is-task") || !isVisibleSurface(header) ||
            header.closest('[data-app-shell-tab-row="true"]') || containsTabs) return;
        if (!currentTitle) {
          // Codex 26.1218 puts the conversation name and actions in one full-width toolbar.
          // Decorate only the name button. The toolbar must keep its native geometry.
          const button = header.querySelector(
            '[data-app-shell-header-toolbar="true"] button.conversation-header-control:has(.truncate)',
          );
          if (button && isVisibleSurface(button)) {
            mark(button, roleClass("task-title"));
            markSurface(button, "task-title");
            activeTitles.add(button);
          }
          return;
        }
        const titleButton = header.querySelector("span > button.truncate");
        const title = titleButton?.parentElement?.parentElement ||
          header.querySelector("span > span.truncate")?.parentElement;
        const secondaryTitle = header.querySelector("span > span.truncate")?.parentElement;
        mark(header, roleClass("task-header"));
        markSurface(header, "task-header");
        activeHeaders.add(header);
        for (const candidate of new Set([currentTitle, title, secondaryTitle])) {
          if (!candidate || !isVisibleSurface(candidate)) continue;
          mark(candidate, roleClass("task-title"));
          markSurface(candidate, "task-title");
          activeTitles.add(candidate);
        }
      });
      for (const [surface, active] of [["task-header", activeHeaders], ["task-title", activeTitles]]) {
        document.querySelectorAll(`.${roleClass(surface)},[data-tessalume-surface="${surface}"]`).forEach((node) => {
          if (active.has(node)) return;
          node.classList.remove(roleClass(surface));
          if (node.getAttribute("data-tessalume-surface") === surface)
            node.removeAttribute("data-tessalume-surface");
        });
      }
    };
    const decorateOutputPanels = () => {
      const sections = new Set();
      const panels = new Set();
      const collectSection = (node) => {
        const section = node?.closest?.("section");
        if (section?.isConnected) sections.add(section);
      };

      // Current Codex builds render a data-dependent set of summary sections.
      // Git/worktree rows use item-trigger rather than item-button, while plan,
      // usage, and other sections may contain neither slot. Bind the summary
      // container itself so every present section receives the same theme.
      document.querySelectorAll('[data-summary-panel-variant="summary"]').forEach((root) => {
        const panel = root.firstElementChild;
        if (!panel?.isConnected) return;
        panels.add(panel);
        panel.querySelectorAll(':scope > div > section').forEach((section) => sections.add(section));
      });

      // Keep compatibility with older Codex builds that predate the summary
      // variant attribute.
      const panelItems = queryAll(
        document,
        "outputPanelItem",
        ['[data-slot="thread-summary-panel-item-button"]'],
      );
      panelItems.forEach(collectSection);

      const legacyLabels = new Set(["\u8f93\u51fa", "\u6765\u6e90", "Output", "Sources"]);
      if (panelItems.length === 0) {
        document.querySelectorAll("button").forEach((button) => {
          if (legacyLabels.has(button.textContent?.trim() || "")) collectSection(button);
        });
      }

      sections.forEach((section) => {
        const panel = section.parentElement?.parentElement;
        if (panel?.isConnected) panels.add(panel);
        mark(section, roleClass("output-section"));
        mark(section.querySelector("header"), roleClass("output-header"));
        markSurface(section, "output-section");
        markSurface(section.querySelector("header"), "output-header");
      });
      panels.forEach((panel) => {
        mark(panel, roleClass("output-panel"));
        markSurface(panel, "output-panel");
      });
    };
    const decorateComposerProgressFade = (composer) => {
      if (!composer) return;
      markSurface(composer, "composer");
      const composerRoot = composer.closest('[data-codex-composer-root]');
      const progress = composerRoot?.querySelector(
        '[data-in-progress-fixed-content="true"]',
      );
      const fade = progress?.firstElementChild?.firstElementChild;
      if (fade) fade.setAttribute("data-tessalume-progress-fade", "true");
    };
    const decorateTaskCriticalSurfaces = (mutations) => {
      if (!mutations?.length || !html.classList.contains(roleClass("is-task"))) return;
      const markdownSelector = messageContentSelector;
      const contents = new Set();
      const collectMarkdown = (node, includeDescendants = false) => {
        const element = node?.nodeType === Node.ELEMENT_NODE ? node : node?.parentElement;
        if (!element?.isConnected) return;
        const closest = element.matches(markdownSelector)
          ? element
          : element.closest(markdownSelector);
        if (closest?.isConnected) contents.add(closest);
        if (includeDescendants) {
          element.querySelectorAll(markdownSelector).forEach((content) => {
            if (content.isConnected) contents.add(content);
          });
        }
      };

      for (const mutation of mutations) {
        collectMarkdown(mutation.target);
        mutation.addedNodes?.forEach((node) => {
          collectMarkdown(node, node.nodeType === Node.ELEMENT_NODE);
        });
      }

      contents.forEach(decorateMarkdownSurface);
      decorateTaskHeaders();
      decorateOutputPanels();
      const composer = findComposerSurface();
      decorateComposerProgressFade(composer);
      syncRelationships(composer);
    };

    // Reconcile the small set of native wrappers, removing stale aliases when
    // React moves a control or reuses a node. No geometry reads in this pass.
    let related = new Map();
    const syncRelationships = (composer) => {
      const next = new Map();
      const flag = (node, name) => {
        if (!node) return;
        if (!next.has(node)) next.set(node, new Set());
        next.get(node).add(name);
      };
      for (let node = composer?.parentElement; node; node = node.parentElement) {
        if (node.matches('main,[role="main"],.thread-scroll-container,.bottom-0'))
          flag(node, "tessalume-composer-host");
      }
      composer?.querySelectorAll('[class*="_labelXs_"],[class*="ModelPickerTrigger"]').forEach((node) => {
        const button = node.parentElement?.closest("button");
        if (!button || !composer.contains(button)) return;
        if (node.matches('[class*="_labelXs_"]')) flag(button, "tessalume-label-button");
        if (node.matches('[class*="ModelPickerTrigger"]')) flag(button, "tessalume-model-button");
      });
      composer?.querySelectorAll('[role="img"] svg,[data-testid*="context"] svg').forEach((svg) =>
        flag(svg.closest('[role="img"],[data-testid*="context"]'), "tessalume-context-icon"));
      document.querySelectorAll('[data-thread-scroll-footer="true"]').forEach((node) =>
        flag(node.parentElement, "tessalume-scroll-floor"));
      document.querySelectorAll('[data-tessalume-surface="task-title"] button.truncate').forEach((button) => {
        for (let node = button.parentElement; node; node = node.parentElement)
          if (node.matches('[data-tessalume-surface="task-title"]')) flag(node, "tessalume-title-wrap");
      });
      document.querySelectorAll('[data-tessalume-surface="task-header"]').forEach((node) =>
        flag(node.closest('header[data-app-shell-titlebar="true"]'), "tessalume-titlebar"));
      document.querySelectorAll('[class~="group/turn-diff-header"]').forEach((node) => {
        flag(node.parentElement, "tessalume-diff-parent");
        flag(node.parentElement?.closest('[class*="bg-token-dropdown-background"]'), "tessalume-diff-wrap");
      });
      if (html.classList.contains("tessalume-is-home")) {
        document.querySelectorAll('[class~="group/title"],[class~="group/home-suggestions"]').forEach((node) =>
          flag(node.parentElement, "tessalume-home-group"));
        const toggle = document.querySelector('[data-tessalume-home-part="mode-toggle"]');
        if (toggle && !toggle.querySelector('button,a,input,select,[role="button"],[role="tab"]'))
          flag(toggle, "tessalume-empty-toggle");
      }
      for (const [node, classes] of related)
        for (const name of classes) if (!next.get(node)?.has(name)) node.classList.remove(name);
      for (const [node, classes] of next)
        for (const name of classes) if (!node.classList.contains(name)) node.classList.add(name);
      related = next;
      syncRail();
    };
    const tracksEditorFocus = cssText.includes(":has(.composer-surface-chrome:focus-within)");
    const rail = '[data-thread-user-message-navigation-rail-list="true"]';
    const syncRail = () => {
      const show = document.querySelector(
        `${rail}:is(:hover,:focus-within,[data-state="open"]),[role="tooltip"]:not([hidden]):not([aria-hidden="true"]) [data-thread-user-message-navigation-tooltip-preview="true"]`);
      html.classList.toggle("tessalume-rail-preview", Boolean(show));
    };
    for (const event of ["pointerover", "pointerout", "focusin", "focusout"]) {
      context.on(document, event, (e) => {
        if (e.target?.closest?.(rail)) queueMicrotask(() => { if (!themeDisposed) syncRail(); });
        if (tracksEditorFocus && event.startsWith("focus") &&
            e.target?.closest?.(".composer-surface-chrome"))
          html.classList.toggle("tessalume-editor-focused", event === "focusin");
      });
    }
    const decorateSharedSurfaces = (main, aside, home, composer) => {
      mark(main, roleClass("main"));
      mark(aside, roleClass("sidebar"));
      mark(home, roleClass("home"));
      const windowBar = queryFirst(
        document,
        "windowBar",
        [".group\\/application-menu-top-bar"],
      );
      mark(windowBar, roleClass("window-bar"));
      markSurface(main, "main");
      markSurface(aside, "sidebar");
      markSurface(home, "home");
      markSurface(windowBar, "window-bar");
      decorateComposerProgressFade(composer);

      const units = new Set();
      main?.querySelectorAll(messageContentSelector).forEach((content) => {
        const unit = decorateMarkdownSurface(content);
        if (unit) units.add(unit);
      });
      let messageIndex = 0;
      units.forEach((unit) => setData(unit, "message", String(++messageIndex).padStart(2, "0")));

      decorateOutputPanels();
      const outputOpen = Array.from(document.querySelectorAll(`.${roleClass("output-panel")}`)).some((panel) => {
        const box = panel.getBoundingClientRect();
        return box.width > 120 && box.height > 80 &&
          box.right > 0 && box.left < window.innerWidth &&
          box.bottom > 0 && box.top < window.innerHeight;
      });
      html.classList.toggle(roleClass("has-output"), outputOpen);
      html.classList.toggle("tessalume-has-output", outputOpen);

      document.querySelectorAll(`[${dataName("card")}]`).forEach((node) => node.removeAttribute(dataName("card")));
      queryFirst(home, "homeSuggestions", [".group\\/home-suggestions"])
        ?.querySelectorAll("button").forEach((button, index) => {
        setData(button, "card", String(index + 1).padStart(2, "0"));
      });
      decorateTaskHeaders();
      syncRelationships(composer);
      decorateSidebar(aside);
    };

    const api = Object.freeze({
      namespace,
      themeClass,
      templateVersion,
      html,
      root,
      document,
      window,
      config,
      roleClass,
      dataName,
      mark,
      setData,
      syncRouteState,
      positionComposerAccessory,
      positionPanelAboveCards,
    });
    const ensure = () => {
      if (themeDisposed) return;
      ensureTimer = 0;
      syncLiveLayout(true);
    };
    const schedule = (routeStateIsCurrent = false) => {
      if (themeDisposed) return;
      if (!routeStateIsCurrent) syncRouteState();
      if (ensureTimer) return; // Continuous streaming must not postpone layout repair indefinitely.
      ensureTimer = window.setTimeout(ensure, spec.debounceMilliseconds ?? 96);
    };
    let mutationFrame = 0;
    let pendingMutations = [];
    const onDocumentMutations = (mutations) => {
      if (themeDisposed) return;
      for (const change of mutations) {
        if (isMenuMutation(change) || root.contains(change.target)) continue;
        pendingMutations.push(change);
      }
      if (mutationFrame || !pendingMutations.length) return;
      mutationFrame = requestAnimationFrame(() => {
        mutationFrame = 0;
        const changes = pendingMutations;
        pendingMutations = [];
        if (themeDisposed) return;
        syncRouteState();
        decorateTaskCriticalSurfaces(changes);
        schedule(true);
      });
    };
