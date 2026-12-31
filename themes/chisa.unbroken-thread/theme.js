registerTheme({
  async mount(context) {
    const { root, config } = context;
    root.setAttribute("aria-hidden", "true");

    // 模板 1.0 固定结构①：首页主视觉。
    // 可以替换文案、符号和内部动效节点，但不要改变 data-theme-role / data-theme-part。
    context.renderTemplateV1({
        stageClass: "chisa-stage",
        hero: { tag: "section", className: "chisa-hero-copy", html: `<span class="chisa-hero-kicker" data-theme-part="hero-kicker">
            <i></i>
            <span class="chisa-light-only">${config.kickerLight}</span>
            <span class="chisa-dark-only">${config.kickerDark}</span>
          </span>
          <h1 class="chisa-light-only" data-theme-part="hero-title-light">${config.headingLight}<br><em>${config.headingLightAccent}</em></h1>
          <h1 class="chisa-dark-only" data-theme-part="hero-title-dark">${config.headingDark}<br><em>${config.headingDarkAccent}</em></h1>
          <p>${config.subtitle}</p>
          <div class="chisa-hero-motion" data-theme-part="hero-motion" aria-label="${config.motionLabel}">
            <svg viewBox="0 0 216 24" fill="none" stroke="currentColor" stroke-width="1.5"><path d="M0 13Q20 5 36 12C72 31 67 -7 49 12S23 -6 49 12Q65 17 216 10"/><path class="chisa-stitch" stroke-dasharray="3 6" d="M0 19L216 19"/></svg></div>
          <div class="chisa-hero-note" data-theme-part="hero-note">
            <small>${config.noteLabel}</small>
            <strong class="chisa-light-only">${config.noteLight}</strong>
            <strong class="chisa-dark-only">${config.noteDark}</strong>
          </div>` },
        identity: { tag: "div", className: "chisa-identity", html: `<span data-theme-part="identity-emblem"><svg viewBox="0 0 48 48" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round"><g class="chisa-blade"><circle cx="12" cy="36" r="7"/><path d="M17 31L41 5Q40 14 24 24"/></g><g class="chisa-blade chisa-counter"><circle cx="36" cy="36" r="7"/><path d="M31 31L7 5Q8 14 24 24"/></g><circle cx="24" cy="24" r="3" fill="var(--chisa-gold)"/></svg></span>
          <div data-theme-part="identity-copy"><b>${config.title}</b><small>${config.status}</small></div>
          <i data-theme-part="identity-status"></i>` },
        taskLeft: { tag: "aside", className: "chisa-task-card chisa-task-card-left", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.leftCardTitle}</b><small>${config.leftCardMeta}</small></div>` },
        taskSecondary: { tag: "aside", className: "chisa-task-card chisa-task-card-right chisa-task-card-secondary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.secondaryCardTitle}</b><small>${config.secondaryCardMeta}</small></div>` },
        taskPrimary: { tag: "aside", className: "chisa-task-card chisa-task-card-right chisa-task-card-primary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.primaryCardTitle}</b><small>${config.primaryCardMeta}</small></div>` },
        memory: { tag: "aside", className: "chisa-memory", html: `<small><span class="chisa-light-only">${config.memoryLabel}</span><span class="chisa-dark-only">${config.memoryLabelDark}</span></small>
          <span data-theme-part="memory-meter"><svg viewBox="0 0 144 44" data-chisa-signal="silk-bow" stroke-linejoin="round">
      <defs>
        <linearGradient id="chisa-metal" x2=".25" y2="1"><stop stop-color="#fff4c4"/><stop offset=".32" stop-color="#bf772a"/><stop offset=".56" stop-color="#ffeb9f"/><stop offset="1" stop-color="#a55420"/></linearGradient>
        <linearGradient id="chisa-gem" x2=".35" y2="1"><stop stop-color="#ffb0ba"/><stop offset=".44" stop-color="#db1742"/><stop offset="1" stop-color="#580d29"/></linearGradient>
      </defs>
      <path class="chisa-stitch" stroke="currentColor" stroke-dasharray="3 6" d="M4 33H140" opacity=".55"/>
      <g class="chisa-silk">
        ${[0,1].map(i=>`<g transform="translate(${i*144} 0) scale(${1-2*i} 1)">
          <path d="M72 19C45 -6 27 2 38 21Q39 26 50 23Q32 40 20 24Q9 12 2 21C21 12 18 47 51 32L42 40Q55 39 72 19" fill="url(#chisa-gem)" stroke="url(#chisa-metal)"/>
          <path d="M65 18Q30 0 42 20Q52 25 65 18" fill="#640c27" stroke="#ffa6a9"/>
          <path d="M60 22Q31 41 15 19Q10 13 4 17M57 14L41 8" fill="none" stroke="currentColor" stroke-width="1.1"/>
          <path d="M24 9L26 14L31 16L26 17L24 23L22 17L17 16L22 14Z" fill="url(#chisa-metal)"/>
        </g>`).join("")}
      </g>
      <g class="chisa-charm">
        <path d="M72 39L57 23C46 8 65 5 72 14C79 5 98 8 87 23Z" fill="url(#chisa-gem)" stroke="url(#chisa-metal)" stroke-width="2"/>
        <path d="M59 19L65 13L72 17L79 13L85 19L72 34Z" fill="#ff5579" stroke="#ffb09b"/>
        <path d="M59 19H85L72 24Z" fill="#fff0de"/><path d="M72 24L85 19L72 34Z" fill="#9c002c"/>
        <path d="M72 36V43" stroke="url(#chisa-metal)" stroke-width="3"/>
      </g></svg></span>` },
        syncPanel: { tag: "div", className: "chisa-sync-panel", html: `<span class="chisa-sync-copy" data-theme-part="sync-copy">
          <small>${config.syncLabel}</small>
          <b>${config.syncTitle} <strong>${config.syncValue}</strong><em>/${config.syncTotal}</em></b>
        </span>
        <span class="chisa-sync-core" data-theme-part="sync-core"><svg viewBox="0 0 48 48" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round"><g class="chisa-blade"><circle cx="12" cy="36" r="7"/><path d="M17 31L41 5Q40 14 24 24"/></g><g class="chisa-blade chisa-counter"><circle cx="36" cy="36" r="7"/><path d="M31 31L7 5Q8 14 24 24"/></g><circle cx="24" cy="24" r="3" fill="var(--chisa-gold)"/></svg></span>
        <span class="chisa-sync-meter" data-theme-part="sync-meter"><span><svg viewBox="0 0 96 30"><path d="M0 15H96" stroke="currentColor"/>
            ${Array.from({length:6},(_,i)=>`<g transform="translate(${8+16*i} 15)">
              <g class="chisa-knot" style="--i:${i}">
                <path d="M0 0C-14 -16 1 -16 0 0C1 16 14 16 0 0ZM0 0C14 -16 -1 -16 0 0C-1 16 -14 16 0 0Z" fill="none" stroke="currentColor" stroke-width="1.6"/>
                <path d="M0 -4L4 0L0 4L-4 0Z" fill="var(--chisa-gold)" stroke="currentColor"/>
              </g></g>`).join("")}</svg></span></span>
        <span class="chisa-sync-state" data-theme-part="sync-state"><small>${config.syncStateLabel}</small><b><i></i>${config.syncState}</b></span>` },
        composerAccessory: { tag: "div", className: "chisa-composer-accessory", html: `<svg viewBox="0 0 100 84" aria-label="${config.accessoryLabel}">
          <path fill="#201e2b" stroke="#77687a" d="M4 57Q8 7 50 7Q92 7 96 57Q100 76 50 75Q0 76 4 57"/>
          <ellipse cx="50" cy="51" rx="35" ry="22" fill="#ffe3db"/>
          <path fill="#24202c" d="M14 52Q16 13 50 13T86 52L77 43H60L56 32V43H41L39 33L37 43H22Z"/>
          <path fill="#514756" d="M23 28Q42 7 74 24L62 22L65 25L42 21L44 24Z"/>
          <g class="chisa-eyes" fill="#b51c40"><ellipse cx="35" cy="52" rx="5" ry="7"/><ellipse cx="65" cy="52" rx="5" ry="7"/><path stroke="#49182d" stroke-width="3" d="M28 45h14m16 0h14"/></g>
          <path stroke="#733846" stroke-width="2" d="M47 60h6"/>
          <g fill="#fff0e4" stroke="#ce918f"><circle cx="24" cy="68" r="9"/><circle cx="76" cy="68" r="9"/></g>
          <path fill="#ce183a" stroke="#ff6575" d="M19 26Q-4 30 6 14L19 23Q38 3 31 22L20 26L28 39L21 37L18 28L6 44L5 38Z"/>
        </svg>` },
      });

    return context.mountCanonicalTheme({
      namespace: "chisa",
      themeClass: "chisa-theme",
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
        positionComposerAccessory(main, ".chisa-composer-accessory");
        positionPanelAboveCards(
          main,
          ".chisa-sync-panel",
          [".chisa-task-card-secondary", ".chisa-task-card-primary"],
          320,
          56,
          40,
        );
      },
    });
  },
  async unmount() {}
});
