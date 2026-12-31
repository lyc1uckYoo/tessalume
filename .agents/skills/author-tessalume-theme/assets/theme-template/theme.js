registerTheme({
  async mount(context) {
    const { root, config } = context;
    root.setAttribute("aria-hidden", "true");

    // 模板 1.0 固定结构①：首页主视觉。
    // 可以替换文案、符号和内部动效节点，但不要改变 data-theme-role / data-theme-part。
    context.renderTemplateV1({
        stageClass: "__NS__-stage",
        hero: { tag: "section", className: "__NS__-hero-copy", html: `<span class="__NS__-hero-kicker" data-theme-part="hero-kicker">
            <i></i>
            <span class="__NS__-light-only">${config.kickerLight}</span>
            <span class="__NS__-dark-only">${config.kickerDark}</span>
          </span>
          <h1 class="__NS__-light-only" data-theme-part="hero-title-light">${config.headingLight}<br><em>${config.headingLightAccent}</em></h1>
          <h1 class="__NS__-dark-only" data-theme-part="hero-title-dark">${config.headingDark}<br><em>${config.headingDarkAccent}</em></h1>
          <p>${config.subtitle}</p>
          <div class="__NS__-hero-motion" data-theme-part="hero-motion" data-theme-draft="replace-home-motion" aria-label="${config.motionLabel}">
            ${Array.from({length:5},(_,i)=>`<i style="--i:${i}"></i>`).join("")}<b></b>
          </div>
          <div class="__NS__-hero-note" data-theme-part="hero-note">
            <small>${config.noteLabel}</small>
            <strong class="__NS__-light-only">${config.noteLight}</strong>
            <strong class="__NS__-dark-only">${config.noteDark}</strong>
          </div>` },
        identity: { tag: "div", className: "__NS__-identity", html: `<span data-theme-part="identity-emblem" data-theme-draft="replace-identity-emblem"></span>
          <div data-theme-part="identity-copy"><b>${config.title}</b><small>${config.status}</small></div>
          <i data-theme-part="identity-status"></i>` },
        taskLeft: { tag: "aside", className: "__NS__-task-card __NS__-task-card-left", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.leftCardTitle}</b><small>${config.leftCardMeta}</small></div>` },
        taskSecondary: { tag: "aside", className: "__NS__-task-card __NS__-task-card-right __NS__-task-card-secondary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.secondaryCardTitle}</b><small>${config.secondaryCardMeta}</small></div>` },
        taskPrimary: { tag: "aside", className: "__NS__-task-card __NS__-task-card-right __NS__-task-card-primary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.primaryCardTitle}</b><small>${config.primaryCardMeta}</small></div>` },
        memory: { tag: "aside", className: "__NS__-memory", html: `<small>${config.memoryLabel}</small>
          <span data-theme-part="memory-meter" data-theme-draft="replace-memory-instrument"><svg viewBox="0 0 144 44" aria-hidden="true">
            <!-- Replace all three draft layers with character art and independent motion. -->
            <g data-layer="trails" fill="none" stroke="currentColor"><path d="M3 18Q32 4 54 22M141 18Q112 4 90 22"/></g>
            <g data-layer="emblem" fill="currentColor"><path d="M72 3L90 22L72 41L54 22Z"/></g>
            <g data-layer="inlay" fill="var(--__NS__-solid)"><path d="M72 9L81 22L72 35L63 22Z"/></g>
          </svg></span>` },
        syncPanel: { tag: "div", className: "__NS__-sync-panel", html: `<span class="__NS__-sync-copy" data-theme-part="sync-copy">
          <small>${config.syncLabel}</small>
          <b>${config.syncTitle} <strong>${config.syncValue}</strong><em>/${config.syncTotal}</em></b>
        </span>
        <span class="__NS__-sync-core" data-theme-part="sync-core" data-theme-draft="replace-sync-instrument"><i></i><b>${config.syncCore}</b><small>${config.syncCoreLabel}</small></span>
        <span class="__NS__-sync-meter" data-theme-part="sync-meter" data-theme-draft="replace-sync-meter">${Array.from({length:9},(_,i)=>`<i style="--i:${i};--h:${8 + (i % 5) * 3}px"></i>`).join("")}</span>
        <span class="__NS__-sync-state" data-theme-part="sync-state"><small>${config.syncStateLabel}</small><b><i></i>${config.syncState}</b></span>` },
        composerAccessory: { tag: "div", className: "__NS__-composer-accessory", html: `<i data-theme-draft="replace-character-accessory"></i><b>${config.accessorySymbol}</b><small>${config.accessoryLabel}</small>` },
      });

    return context.mountCanonicalTheme({
      namespace: "__NS__",
      themeClass: "__NS__-theme",
      templateVersion: "1.0",
      preserveRoot: true,
      adaptiveLayout: true,
      sidebar: {
        palette: ["one", "two", "three", "four"],
        projectTone: "phase",
        threadIndex: "thread",
        sections: { "置顶": config.pinnedSection, "项目": config.projectSection },
      },
      onEnsure({ main, positionComposerAccessory, positionPanelAboveCards }) {
        positionComposerAccessory(main, ".__NS__-composer-accessory");
        positionPanelAboveCards(
          main,
          ".__NS__-sync-panel",
          [".__NS__-task-card-secondary", ".__NS__-task-card-primary"],
          320,
          56,
          40,
        );
      },
    });
  },
  async unmount() {}
});
