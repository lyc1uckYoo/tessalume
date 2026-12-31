registerTheme({
  async mount(context) {
    const { root, config } = context;
    root.setAttribute("aria-hidden", "true");
    context.renderTemplateV1({
        stageClass: "xyl-stage",
        hero: { tag: "section", className: "xyl-hero-copy", html: `<span class="xyl-kicker" data-theme-part="hero-kicker"><i></i><span class="xyl-light-only">XUANFANG DAWN · AZURE PLUME</span><span class="xyl-dark-only">SILENT NIGHT · HAVOC PLUME</span></span>
          <h1 class="xyl-light-only" data-theme-part="hero-title-light">清风骀荡<br><em>苍翎响远音</em></h1>
          <h1 class="xyl-dark-only" data-theme-part="hero-title-dark">裁羽寂万音<br><em>此剑为守护</em></h1>
          <p>${config.subtitle}</p>
          <div class="xyl-phases" data-theme-part="hero-motion" aria-label="苍翎六音风轨"><i style="--xyl-feather:0"></i><i style="--xyl-feather:1"></i><i style="--xyl-feather:2"></i><i style="--xyl-feather:3"></i><i style="--xyl-feather:4"></i><i style="--xyl-feather:5"></i><b></b></div>
          <div class="xyl-oracle-note" data-theme-part="hero-note"><small>苍翎六音</small><strong class="xyl-light-only">苍剑式 · 听风而行</strong><strong class="xyl-dark-only">羽剑式 · 万籁俱寂</strong></div>` },
        identity: { tag: "div", className: "xyl-identity", html: `<span data-theme-part="identity-emblem"></span><div data-theme-part="identity-copy"><b>${config.title}</b><small>${config.status}</small></div><i data-theme-part="identity-status"></i>` },
        taskLeft: { tag: "aside", className: "xyl-task-card xyl-task-card-left", html: `<i data-theme-part="task-card-art"></i><div data-theme-part="task-card-caption"><b>苍翎 · 执剑</b><small>AZURE FORM / GUARDIAN</small></div>` },
        taskSecondary: { tag: "aside", className: "xyl-task-card xyl-task-card-right xyl-task-card-human", html: `<i data-theme-part="task-card-art"></i><div data-theme-part="task-card-caption"><b>秧秧 · 羽剑</b><small>HEAVY STRIKE / HAVOC</small></div>` },
        taskPrimary: { tag: "aside", className: "xyl-task-card xyl-task-card-right xyl-task-card-fox", html: `<i data-theme-part="task-card-art"></i><div data-theme-part="task-card-caption"><b>玄翎 · 归风</b><small>PLUME ECHO / XUANLING</small></div>` },
        memory: { tag: "aside", className: "xyl-memory", html: `<small>${config.memoryLabel}</small>
          <span data-theme-part="memory-meter"><svg viewBox="0 0 144 44" data-xyl-seal="true" fill="none" aria-hidden="true">
            <defs>
              <linearGradient id="xyl-gilt" x2=".23" y2="1"><stop stop-color="#fff5cd"/><stop offset=".4" stop-color="#b27b37"/><stop offset=".72" stop-color="#ffe698"/><stop offset="1" stop-color="#99602b"/></linearGradient>
              <linearGradient id="xyl-inlay" x2=".3" y2="1"><stop stop-color="#c9ffff"/><stop offset=".5" stop-color="#468dd1"/><stop offset="1" stop-color="#172d69"/></linearGradient>
            </defs>
            <g class="xyl-gust" stroke="var(--xyl-blue)" stroke-width="1.1">
              <path d="M2 26Q23 10 52 26T105 25Q132 13 142 20M8 33Q34 21 53 31T99 33Q134 20 140 26"/>
            </g>
            <g class="xyl-night" stroke="#9aefff"><path d="M7 13L29 5L51 18L72 7L93 18L115 5L137 13"/><circle cx="72" cy="21" r="17" fill="#172d69"/></g>
            ${[0,1].map(side=>`<g transform="translate(${144*side} 0) scale(${1-2*side} 1)">
              <g class="xyl-swift" stroke="url(#xyl-gilt)" fill="url(#xyl-inlay)" stroke-width=".7">
                <path d="M72 23Q43 5 13 6L31 14L23 15L49 22L39 23L62 29L54 39L72 31Z"/>
                <path d="M28 10L63 24L39 19L46 19Z" fill="#cafaff" stroke="none"/>
                <path d="M67 25Q54 31 38 29Q52 37 67 30"/>
              </g>
            </g>`).join("")}
            <path d="M72 7L79 23L72 40L65 23Z" fill="url(#xyl-inlay)" stroke="url(#xyl-gilt)"/>
            <path d="M72 12L73 21L78 23L73 25L72 34L71 25L66 23L71 21Z" fill="#eaffff"/>
          </svg>${Array.from({ length: 6 }, (_, i) => `<i style="--n:${i}"></i>`).join("")}</span>` },
        syncPanel: { tag: "div", className: "xyl-domain xyl-plume-resonance", html: `<span class="xyl-resonance-copy" data-theme-part="sync-copy"><small>苍翎六音 · 风声</small><b>裁羽式 <strong>VI</strong><em>/VI</em></b></span>
        <span class="xyl-resonance-core" data-theme-part="sync-core"><i></i><i></i><i></i><b>翎</b><small>苍翎</small></span>
        <span class="xyl-resonance-meter" data-theme-part="sync-meter">${Array.from({ length: 6 }, (_, i) => `<i style="--i:${i};--h:${12 + ((i * 7) % 17)}px"></i>`).join("")}</span>
        <span class="xyl-resonance-state" data-theme-part="sync-state"><small>迅刀</small><b><i></i>归风</b></span>` },
        composerAccessory: { tag: "div", className: "xyl-composer-charm", html: `<svg class="xyl-plume-blade" viewBox="0 0 100 100" aria-hidden="true">
          <defs>
            <linearGradient id="xyl-plume-steel" x1="0" y1="1" x2="1" y2="0"><stop stop-color="var(--xyl-indigo)"/><stop offset=".42" stop-color="var(--xyl-blue)"/><stop offset=".76" stop-color="var(--xyl-cyan)"/><stop offset="1" stop-color="#f5ffff"/></linearGradient>
            <linearGradient id="xyl-plume-gold" x1="0" y1="1" x2="1" y2="0"><stop stop-color="var(--xyl-blue)"/><stop offset=".6" stop-color="var(--xyl-gold)"/><stop offset="1" stop-color="#fff4bd"/></linearGradient>
            <filter id="xyl-plume-glow"><feGaussianBlur stdDeviation="1.35" result="blur"/><feMerge><feMergeNode in="blur"/><feMergeNode in="SourceGraphic"/></feMerge></filter>
          </defs>
          <g class="xyl-plume-orbit" fill="none" stroke-linecap="round">
            <path d="M18 61C9 39 26 15 51 13C70 11 87 23 91 40" stroke="var(--xyl-cyan)" stroke-width="1.2"/>
            <path d="M84 66C76 83 55 91 37 84" stroke="var(--xyl-gold)" stroke-width="1"/>
            <path d="M13 69C25 75 31 78 40 87" stroke="var(--xyl-blue)" stroke-width="1" stroke-dasharray="3 5"/>
          </g>
          <g class="xyl-plume-forge" filter="url(#xyl-plume-glow)">
            <path class="xyl-plume-spine" d="M31 72L75 27" fill="none" stroke="url(#xyl-plume-steel)" stroke-width="3.2" stroke-linecap="round"/>
            <path class="xyl-plume-segment" style="--i:0" d="M40 64C31 61 25 64 20 70C29 67 35 71 39 76Z" fill="url(#xyl-plume-steel)"/>
            <path class="xyl-plume-segment" style="--i:1" d="M46 58C37 54 31 56 26 61C35 59 40 63 44 69Z" fill="url(#xyl-plume-steel)"/>
            <path class="xyl-plume-segment" style="--i:2" d="M52 52C44 47 38 49 33 53C42 52 47 56 50 63Z" fill="url(#xyl-plume-steel)"/>
            <path class="xyl-plume-segment" style="--i:3" d="M57 47C63 38 69 35 76 36C68 40 65 46 64 53Z" fill="url(#xyl-plume-steel)"/>
            <path class="xyl-plume-segment" style="--i:4" d="M63 41C68 32 74 29 81 30C73 34 71 40 70 47Z" fill="url(#xyl-plume-steel)"/>
            <path class="xyl-plume-segment" style="--i:5" d="M69 35C73 27 79 23 86 24C79 28 77 34 76 40Z" fill="url(#xyl-plume-steel)"/>
            <path class="xyl-plume-tip" d="M73 29L86 18L78 32Z" fill="url(#xyl-plume-gold)"/>
            <path class="xyl-plume-guard" d="M24 69L37 82M27 76L34 69" fill="none" stroke="url(#xyl-plume-gold)" stroke-width="3" stroke-linecap="round"/>
            <path d="M25 78L18 85" fill="none" stroke="var(--xyl-indigo)" stroke-width="4" stroke-linecap="round"/>
            <circle cx="17" cy="86" r="3.2" fill="none" stroke="var(--xyl-gold)" stroke-width="1.5"/>
          </g>
          <g class="xyl-plume-motes" fill="var(--xyl-cyan)"><circle cx="17" cy="49" r="1.7"/><circle cx="80" cy="48" r="1.3"/><circle cx="68" cy="78" r="1.5"/><circle cx="91" cy="58" r="1"/></g>
        </svg>
        <small>苍剑 ⇄ 羽剑</small>` },
      });

    return context.mountCanonicalTheme({
      namespace: "xyl",
      themeClass: "xyl-theme",
      templateVersion: "1.0",
      preserveRoot: true,
      adaptiveLayout: true,
      sidebar: {
        palette: ["azure", "plume", "wind", "echo"],
        projectTone: "phase",
        threadIndex: "thread",
        sections: { "置顶": "随风之信", "项目": "玄方声轨" },
      },
      onEnsure({ main, positionComposerAccessory, positionPanelAboveCards }) {
        positionComposerAccessory(main, ".xyl-composer-charm");
        positionPanelAboveCards(
          main,
          ".xyl-plume-resonance",
          [".xyl-task-card-human", ".xyl-task-card-fox"],
          320,
          56,
          40,
        );
      },
    });
  },
  async unmount() {},
});
