registerTheme({
  async mount(context) {
    const { root, config } = context;
    root.setAttribute("aria-hidden", "true");

    const rose = `<svg class="ase-rose" viewBox="0 0 64 64" fill="#a31335" stroke="#f4c688" stroke-width="1.6">
      <path d="M32 58Q14 60 11 45Q-3 33 11 22Q11 5 29 9Q44 0 51 17Q69 22 55 40Q55 55 32 58Z"/>
      <path fill="#6e0922" d="M12 22Q33 19 39 42Q18 48 12 22M50 16Q57 39 30 48Q50 30 30 22Z"/>
      <path fill="#de3854" d="M20 21Q35 5 44 26L36 37Q34 26 20 21ZM10 39Q37 55 53 34Q36 72 10 39Z"/>
      <path d="M28 26Q40 17 38 29L34 32Z"/>
    </svg>`;
    const thorns = `<path class="ase-vine" fill="none" stroke="currentColor" stroke-width="1.6" d="M1 27Q36 4 89 24L80 11L99 27Q145 44 185 21L199 7L195 17Q235 2 315 26M30 17l-8-9 17 8M246 14l13-11-6 12"/>`;
    // 模板 1.0 固定结构①：首页主视觉。
    // 可以替换文案、符号和内部动效节点，但不要改变 data-theme-role / data-theme-part。
    context.renderTemplateV1({
        stageClass: "ase-stage",
        hero: { tag: "section", className: "ase-hero-copy", html: `<span class="ase-hero-kicker" data-theme-part="hero-kicker">
            <i></i>
            <span class="ase-light-only">${config.kickerLight}</span>
            <span class="ase-dark-only">${config.kickerDark}</span>
          </span>
          <h1 class="ase-light-only" data-theme-part="hero-title-light">${config.headingLight}<br><em>${config.headingLightAccent}</em></h1>
          <h1 class="ase-dark-only" data-theme-part="hero-title-dark">${config.headingDark}<br><em>${config.headingDarkAccent}</em></h1>
          <p>${config.subtitle}</p>
          <div class="ase-hero-motion" data-theme-part="hero-motion" aria-label="${config.motionLabel}">
            <svg viewBox="0 0 316 42">${thorns}
              ${Array.from({length:8},(_,i)=>`<path class="ase-fall" style="--i:${i}" transform="translate(${16+i*39} 14)" d="M0 0Q16 -6 12 6Q8 13 0 0"/><path class="ase-spark" style="--i:${i}" d="M${23+i*39} 23l3 -6 2 6-3 6Z"/>`).join("")}
            </svg>${rose}
          </div>
          <div class="ase-hero-note" data-theme-part="hero-note">
            <small>${config.noteLabel}</small>
            <strong class="ase-light-only">${config.noteLight}</strong>
            <strong class="ase-dark-only">${config.noteDark}</strong>
          </div>` },
        identity: { tag: "div", className: "ase-identity", html: `<span data-theme-part="identity-emblem">${rose}</span>
          <div data-theme-part="identity-copy"><b>${config.title}</b><small>${config.status}</small></div>
          <i data-theme-part="identity-status"></i>` },
        taskLeft: { tag: "aside", className: "ase-task-card ase-task-card-left", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.leftCardTitle}</b><small>${config.leftCardMeta}</small></div>` },
        taskSecondary: { tag: "aside", className: "ase-task-card ase-task-card-right ase-task-card-secondary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.secondaryCardTitle}</b><small>${config.secondaryCardMeta}</small></div>` },
        taskPrimary: { tag: "aside", className: "ase-task-card ase-task-card-right ase-task-card-primary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.primaryCardTitle}</b><small>${config.primaryCardMeta}</small></div>` },
        memory: { tag: "aside", className: "ase-memory", html: `<small>${config.memoryLabel}</small>
          <p>${config.memory}</p>
          <span data-theme-part="memory-meter">${Array.from({length:7},(_,i)=>`<i style="--i:${i}"></i>`).join("")}</span>` },
        syncPanel: { tag: "div", className: "ase-sync-panel", html: `<span class="ase-sync-copy" data-theme-part="sync-copy">
          <small>${config.syncLabel}</small>
          <b>${config.syncTitle} <strong>${config.syncValue}</strong><em>/${config.syncTotal}</em></b>
        </span>
        <span class="ase-sync-core" data-theme-part="sync-core" aria-label="${config.syncCore}${config.syncCoreLabel}">${rose}</span>
        <span class="ase-sync-meter" data-theme-part="sync-meter">${Array.from({length:9},(_,i)=>`<i style="--i:${i};--h:${8 + (i % 5) * 3}px"></i>`).join("")}</span>
        <span class="ase-sync-state" data-theme-part="sync-state"><small>${config.syncStateLabel}</small><b><i></i>${config.syncState}</b></span>` },
        composerAccessory: { tag: "div", className: "ase-composer-accessory", html: `<svg viewBox="0 0 80 80" aria-label="${config.accessorySymbol}">
          <path fill="none" stroke="var(--ase-gold)" stroke-width="2" d="M40 77Q34 47 19 43L6 30L16 35Q9 9 40 4Q72 10 63 35L74 30L61 43Q45 47 40 77Z"/>
          <path fill="#960925" stroke="#eebc76" stroke-width="2" d="M40 42L51 59L40 78L29 59Z"/>
          <path fill="#ff7784" d="M40 47L33 59L40 66Z"/>
        </svg>${rose}` },
      });

    return context.mountCanonicalTheme({
      namespace: "ase",
      themeClass: "ase-theme",
      templateVersion: "1.0",
      preserveRoot: true,
      adaptiveLayout: true,
      sidebar: {
        palette: ["rose", "ruby", "thorn", "ivory"],
        projectTone: "phase",
        threadIndex: "thread",
        sections: { "置顶": config.pinnedSection, "项目": config.projectSection },
      },
      onEnsure({ main, positionComposerAccessory, positionPanelAboveCards }) {
        positionComposerAccessory(main, ".ase-composer-accessory");
        positionPanelAboveCards(
          main,
          ".ase-sync-panel",
          [".ase-task-card-secondary", ".ase-task-card-primary"],
          320,
          56,
          40,
        );
      },
    });
  },
  async unmount() {}
});
