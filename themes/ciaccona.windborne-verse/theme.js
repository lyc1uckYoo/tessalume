registerTheme({
  async mount(context) {
    const { root, config } = context;
    root.setAttribute("aria-hidden", "true");

    const butterfly = `<path fill="currentColor" d="M0 0Q-18-18-12-4L-7 0Q-13 12 0 3Q12 12 7 0L12-4Q18-18 0 0Z"/>`;
    const horn = `<svg viewBox="0 0 80 80" class="ciaccona-horn" fill="none" stroke-linejoin="round">
      <path d="M9 66Q37 70 59 38L51 28Q40 59 9 63Z" fill="#ffdb81" stroke="#926130"/>
      <path d="M9 61L11 69M28 56C-1 28 43 22 36 44C32 52 21 42 30 38M48 46C65 66 40 76 38 61" stroke="#be8742" stroke-width="4"/>
      <path d="M28 55C1 28 42 24 35 44M48 46C65 66 40 76 38 61" stroke="#ffefad" stroke-width="1.6"/>
      <path d="M35 53Q57 29 39 11Q71 8 74 41Q58 32 40 57Z" fill="#dca653" stroke="#805128"/>
      <path d="M38 11Q47 35 74 41Q68 9 38 11Z" fill="#774730" stroke="#ffdf91" stroke-width="3"/>
      <path d="M42 13Q65 18 71 38Q56 25 42 13" fill="#ecb157"/>
      <path d="M39 46L47 50L40 60L33 55Z" fill="#008678" stroke="#ffe7ac" stroke-width="2"/>
      <path d="M40 58Q54 71 70 54Q61 69 47 69L57 76Q39 74 40 58" fill="currentColor"/>
      <g class="ciaccona-wing" transform="translate(20 18)">${butterfly}</g>
    </svg>`;
    const score = `<svg viewBox="0 0 320 48" class="ciaccona-score">
      ${[0,4,8,12,16].map(y=>`<path transform="translate(0 ${y})" d="M2 22C101 -18 210 52 318 8" fill="none" stroke="currentColor" stroke-width=".8"/>`).join("")}
      ${[[28,24],[69,20],[132,28],[180,35],[248,34]].map(([x,y],i)=>`<g transform="translate(${x} ${y})"><path style="--n:${i}" d="M0 0v-16q10 4 6 10q0-4-5-5V0a5 3 -22 1 1-1-1Z"/></g>`).join("")}
      <g transform="translate(289 13)"><g class="ciaccona-wing">${butterfly}</g></g>
    </svg>`;
    const quill = `<svg viewBox="0 0 120 36" class="ciaccona-quill">
      <path d="M4 31Q26 19 41 28T82 26" stroke="currentColor" fill="none"/>
      <g><path d="M67 29Q70 15 84 10L80 16Q94 1 115 3Q108 19 94 20L99 16Q94 24 67 29" fill="#d85669"/>
      <path d="M58 34L105 8" stroke="currentColor" stroke-width="2"/></g>
    </svg>`;

    context.renderTemplateV1({
        stageClass: "ciaccona-stage",
        hero: { tag: "section", className: "ciaccona-hero-copy", html: `<span class="ciaccona-hero-kicker" data-theme-part="hero-kicker">
            <i></i>
            <span class="ciaccona-light-only">${config.kickerLight}</span>
            <span class="ciaccona-dark-only">${config.kickerDark}</span>
          </span>
          <h1 class="ciaccona-light-only" data-theme-part="hero-title-light">${config.headingLight}<br><em>${config.headingLightAccent}</em></h1>
          <h1 class="ciaccona-dark-only" data-theme-part="hero-title-dark">${config.headingDark}<br><em>${config.headingDarkAccent}</em></h1>
          <p>${config.subtitle}</p>
          <div class="ciaccona-hero-motion" data-theme-part="hero-motion" aria-label="${config.motionLabel}">${score}</div>
          <div class="ciaccona-hero-note" data-theme-part="hero-note">
            <small>${config.noteLabel}</small>
            <strong class="ciaccona-light-only">${config.noteLight}</strong>
            <strong class="ciaccona-dark-only">${config.noteDark}</strong>
          </div>` },
        identity: { tag: "div", className: "ciaccona-identity", html: `<span data-theme-part="identity-emblem"><svg viewBox="0 0 40 40" fill="none" stroke="currentColor" stroke-width="2"><path d="M20 36Q20 20 9 19Q1 18 3 10M11 20L9 11M20 36Q18 22 30 15Q39 11 30 1M26 19Q24 13 27 8"/><g transform="translate(19 27) scale(.56)">${butterfly}</g></svg></span>
          <div data-theme-part="identity-copy"><b>${config.title}</b><small>${config.status}</small></div>
          <i data-theme-part="identity-status"></i>` },
        taskLeft: { tag: "aside", className: "ciaccona-task-card ciaccona-task-card-left", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.leftCardTitle}</b><small>${config.leftCardMeta}</small></div>` },
        taskSecondary: { tag: "aside", className: "ciaccona-task-card ciaccona-task-card-right ciaccona-task-card-secondary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.secondaryCardTitle}</b><small>${config.secondaryCardMeta}</small></div>` },
        taskPrimary: { tag: "aside", className: "ciaccona-task-card ciaccona-task-card-right ciaccona-task-card-primary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.primaryCardTitle}</b><small>${config.primaryCardMeta}</small></div>` },
        memory: { tag: "aside", className: "ciaccona-memory", html: `<small>${config.memoryLabel}</small>
          <p>${config.memory}</p>
          <span data-theme-part="memory-meter">${quill}</span>` },
        syncPanel: { tag: "div", className: "ciaccona-sync-panel", html: `<span class="ciaccona-sync-copy" data-theme-part="sync-copy">
          <small>${config.syncLabel}</small>
          <b>${config.syncTitle} <strong>${config.syncValue}</strong><em>/${config.syncTotal}</em></b>
        </span>
        <span class="ciaccona-sync-core" data-theme-part="sync-core">${horn}</span>
        <span class="ciaccona-sync-meter" data-theme-part="sync-meter">${[10,16,23,12,18,26,14,20,9,14,21,11,8].map((h,i)=>`<i style="--n:${i};height:${h}px"></i>`).join("")}</span>
        <span class="ciaccona-sync-state" data-theme-part="sync-state"><small>${config.syncStateLabel}</small><b><i></i>${config.syncState}</b></span>` },
        composerAccessory: { tag: "div", className: "ciaccona-composer-accessory", html: `${horn}` },
      });

    return context.mountCanonicalTheme({
      namespace: "ciaccona",
      themeClass: "ciaccona-theme",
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
        positionComposerAccessory(main, ".ciaccona-composer-accessory");
        positionPanelAboveCards(
          main,
          ".ciaccona-sync-panel",
          [".ciaccona-task-card-secondary", ".ciaccona-task-card-primary"],
          320,
          56,
          40,
        );
      },
    });
  },
  async unmount() {}
});
