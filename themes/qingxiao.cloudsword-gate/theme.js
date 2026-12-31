registerTheme({
  async mount(context) {
    const { root, config } = context;
    root.setAttribute("aria-hidden", "true");
    context.renderTemplateV1({
        stageClass: "qxo-stage",
        hero: { tag: "section", className: "qxo-hero-copy", html: `<span class="qxo-kicker" data-theme-part="hero-kicker"><i></i><span class="qxo-light-only">FIRST FROST · CLOUD GATE</span><span class="qxo-dark-only">MOON VIGIL · SWORD ARRAY</span></span>
          <h1 class="qxo-light-only" data-theme-part="hero-title-light">云门初霁<br><em>一剑照清宵</em></h1>
          <h1 class="qxo-dark-only" data-theme-part="hero-title-dark">月悬天关<br><em>万剑听霜鸣</em></h1>
          <p>${config.subtitle}</p>
          <div class="qxo-score" data-theme-part="hero-motion" aria-label="云关心剑与月轮万剑">
            <span class="qxo-score-form qxo-score-form-light qxo-light-only" data-qxo-home-fx="cloud-heart-sword-v2"><i></i><i></i><i></i><i></i><i></i><b></b></span>
            <span class="qxo-score-form qxo-score-form-dark qxo-dark-only" data-qxo-home-fx="moon-sword-array-v2"><i></i><i></i><i></i><i></i><i></i><b></b></span>
          </div>
          <div class="qxo-cue" data-theme-part="hero-note"><small>HEARTSWORD</small><strong class="qxo-light-only">心剑出鞘 · 云门开</strong><strong class="qxo-dark-only">万剑归弦 · 月轮定</strong></div>` },
        identity: { tag: "div", className: "qxo-identity", html: `<span data-theme-part="identity-emblem"></span><div data-theme-part="identity-copy"><b>${config.title}</b><small>${config.status}</small></div><i data-theme-part="identity-status"></i>` },
        taskLeft: { tag: "aside", className: "qxo-task-companion qxo-task-companion-left", html: `<i data-theme-part="task-card-art"></i><div class="qxo-task-companion-caption" data-theme-part="task-card-caption"><b>清宵 · 镇玄</b><small>HEARTSWORD / VIGIL</small></div>` },
        taskSecondary: { tag: "aside", className: "qxo-task-companion qxo-task-companion-right", html: `<i data-theme-part="task-card-art"></i><div class="qxo-task-companion-caption" data-theme-part="task-card-caption"><b>清宵 · 御剑</b><small>SWORD ARRAY / COMMAND</small></div><span></span>` },
        taskPrimary: { tag: "aside", className: "qxo-hecate", html: `<div class="qxo-hecate-art" data-theme-part="task-card-art"></div><div data-theme-part="task-card-caption"><b>清宵 · 出鞘</b><small class="qxo-light-only">CLOUD GATE GUARDIAN</small><small class="qxo-dark-only">MOONLIT SWORD VIGIL</small></div><span></span>` },
        memory: { tag: "aside", className: "qxo-memory", html: `<small>${config.memoryLabel}</small>
          <span class="qxo-memory-array" data-theme-part="memory-meter"><svg viewBox="0 0 144 44" data-qxo-signal="jade-gate" aria-hidden="true" fill="none">
            <defs>
              <linearGradient id="qxo-jade-edge" x2="1" y2=".15">
                <stop stop-color="#10566b"/><stop offset=".45" stop-color="#43c8b9"/>
                <stop offset=".52" stop-color="#edffff"/><stop offset="1" stop-color="#42869a"/>
              </linearGradient>
              <linearGradient id="qxo-gate-gold" x2=".15" y2="1">
                <stop stop-color="#fff6c3"/><stop offset=".45" stop-color="#a76c2f"/>
                <stop offset=".7" stop-color="#ffdf8c"/><stop offset="1" stop-color="#8c582c"/>
              </linearGradient>
              <radialGradient id="qxo-lunar-glow"><stop stop-color="#91cbff"/><stop offset=".67" stop-color="#53538e"/><stop offset="1" stop-color="#1a2848"/></radialGradient>
            </defs>
            <g class="qxo-night">
              <circle cx="72" cy="22" r="18" fill="url(#qxo-lunar-glow)" stroke="url(#qxo-gate-gold)" stroke-width="1.5"/>
              <path d="M79 6A17 17 0 1 0 88 28A15 15 0 0 1 79 6" fill="#cdffff"/>
            </g>
            ${[0,1].map(side=>`<g transform="translate(${side*144} 0) scale(${1-2*side} 1)">
              <g class="qxo-day">
                <path d="M25 14H32V34H25ZM52 11H57V34H52Z" fill="#296773" stroke="url(#qxo-gate-gold)"/>
                <path d="M8 6Q28 19 62 3L72 9L67 15H27Q16 14 8 6Z" fill="url(#qxo-jade-edge)" stroke="url(#qxo-gate-gold)" stroke-width="1.3"/>
                <path d="M20 14L28 19H58L64 12M18 13V22" stroke="#aa783d" stroke-width="1.4"/>
                <path d="M18 17L21 22L18 27L15 22Z" fill="#d27b57"/>
              </g>
              <g class="qxo-mist">
                <path d="M2 35Q6 27 18 31C11 25 25 20 29 27C34 17 49 22 48 29Q56 25 63 34L27 39Z" fill="var(--qxo-solid)" stroke="url(#qxo-gate-gold)"/>
                <path d="M9 35H37Q45 35 42 29C38 25 33 30 38 31M34 38H54" stroke="var(--qxo-red-bright)"/>
              </g>
              <g class="qxo-memory-side-swords">
                ${[0,1].map(i=>`<g transform="translate(${53-i*16} 32) rotate(${-28-i*19})">
                  <path d="M0 -24L3 -16L2 0H-2L-3 -16Z" stroke="#77d8df" stroke-width=".7"/>
                  <path d="M0 -23V-1H2Z" fill="#f2ffff"/>
                  <path d="M-6 -4L0 -2L6 -4L3 0H1V6H-1V0H-3Z" fill="url(#qxo-gate-gold)"/>
                </g>`).join("")}
              </g>
            </g>`).join("")}
            <g transform="translate(11 3)"><g class="qxo-memory-cloud" fill="none" stroke-linecap="round"><path d="M2 29c18-11 28 4 45-2 17-7 26 4 42 3 14-1 20-9 31-13"/><path d="M15 34c17-6 28 3 43-1 20-6 34 5 52-3"/></g>
              <g class="qxo-memory-seal" fill="none"><circle cx="61" cy="19" r="16"/><path d="M61 5L75 19L61 33L47 19Z"/></g>
              <g class="qxo-memory-core">
                <path d="M61 0L67 11L65 26L61 30L57 26L55 11Z"/>
                <path d="M45 21Q55 26 61 19Q67 26 77 21L71 28L61 27L51 28Z"/>
                <path d="M61 27V37"/>
                <path d="M61 2L65 11L61 22Z" fill="#ecffff"/>
                <path d="M61 19L65 25L61 31L57 25ZM61 34L64 37L61 40L58 37Z" fill="#116984" stroke="#ffe4a1"/>
              </g>
            </g>
          </svg></span>` },
        syncPanel: { tag: "div", className: "qxo-xianxin-sync", html: `<span class="qxo-xianxin-copy" data-theme-part="sync-copy"><small>天地弦心剑 · XIANXIN</small><b>弦凝剑意 <strong>10,000</strong><em> / READY</em></b></span>
        <span class="qxo-xianxin-core" data-theme-part="sync-core">
          <svg viewBox="0 0 108 48" aria-hidden="true">
            <g class="qxo-xianxin-strings" fill="none"><path d="M2 13Q54 2 106 13"/><path d="M2 24Q54 13 106 24"/><path d="M2 35Q54 24 106 35"/></g>
            <g class="qxo-xianxin-blades">
              <path d="m18 10 3 9-3 4-3-4z"/><path d="m35 6 3 12-3 5-3-5z"/><path d="m73 6 3 12-3 5-3-5z"/><path d="m90 10 3 9-3 4-3-4z"/>
            </g>
            <g class="qxo-xianxin-heart"><path d="m54 5 8 20-8 12-8-12z"/><path d="M43 25q11-7 22 0l-5 5q-6-4-12 0z"/><circle cx="54" cy="24" r="17"/><path d="m54 13 10 11-10 11-10-11z"/></g>
          </svg>
          <small>弦化万剑</small>
        </span>
        <span class="qxo-xianxin-meter" data-theme-part="sync-meter">${Array.from({ length: 9 }, (_, i) => `<i style="--i:${i};--span:${Math.abs(i-4)}"></i>`).join("")}</span>
        <span class="qxo-xianxin-state" data-theme-part="sync-state"><small>镇玄司骑</small><b><i></i>荡煞</b></span>` },
        composerAccessory: { tag: "div", className: "qxo-tempo", html: `<svg class="qxo-sword-totem" viewBox="0 0 120 90" aria-hidden="true">
          <defs>
            <linearGradient id="qxo-sword-fill" x1="0" y1="0" x2="1" y2="1"><stop stop-color="#f8ffff"/><stop offset=".32" stop-color="var(--qxo-green)"/><stop offset=".72" stop-color="#5e9ed5"/><stop offset="1" stop-color="#435993"/></linearGradient>
            <filter id="qxo-sword-glow"><feGaussianBlur stdDeviation="1.7" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>
            <g id="qxo-flying-sword"><path d="M0 0L4 18L0 25L-4 18Z" fill="url(#qxo-sword-fill)"/><path d="M-6 18H6M0 19V31" stroke="var(--qxo-gold)" stroke-width="2" stroke-linecap="round"/></g>
          </defs>
          <g class="qxo-sword-array" filter="url(#qxo-sword-glow)" opacity=".83">
            <use href="#qxo-flying-sword" transform="translate(18 22) rotate(-48) scale(.72)"/><use href="#qxo-flying-sword" transform="translate(35 8) rotate(-25) scale(.82)"/><use href="#qxo-flying-sword" transform="translate(85 8) rotate(25) scale(.82)"/><use href="#qxo-flying-sword" transform="translate(102 22) rotate(48) scale(.72)"/>
            <use href="#qxo-flying-sword" transform="translate(16 59) rotate(-72) scale(.64)"/><use href="#qxo-flying-sword" transform="translate(104 59) rotate(72) scale(.64)"/>
          </g>
          <g class="qxo-sword-main" filter="url(#qxo-sword-glow)">
            <path d="M60 4L69 49L60 61L51 49Z" fill="url(#qxo-sword-fill)" stroke="#dffcff" stroke-width="1"/>
            <path d="M42 49Q60 42 78 49L72 55Q60 51 48 55Z" fill="var(--qxo-gold)"/>
            <path d="M60 53V78" stroke="#54729b" stroke-width="6" stroke-linecap="round"/><path d="M60 56V76" stroke="var(--qxo-gold)" stroke-width="2" stroke-dasharray="3 3"/>
            <path d="M53 78L60 86L67 78Z" fill="var(--qxo-red)"/>
          </g>
          <g class="qxo-sword-runes" fill="none" stroke="var(--qxo-green)" opacity=".66"><path d="M25 68Q60 82 95 68"/><path d="M32 72Q60 63 88 72" stroke-dasharray="3 5"/></g>
        </svg>
        <small>万剑 · 归弦</small>` },
      });

    return context.mountCanonicalTheme({
      namespace: "qxo",
      themeClass: "qxo-theme",
      templateVersion: "1.0",
      preserveRoot: true,
      adaptiveLayout: true,
      sidebar: {
        palette: ["cloud", "string", "sword", "seal"],
        projectTone: "phase",
        threadIndex: "thread",
        sections: { "置顶": "云关信标", "项目": "玄方卷宗" },
      },
      onEnsure({ main, positionComposerAccessory, positionPanelAboveCards }) {
        positionComposerAccessory(main, ".qxo-tempo");
        positionPanelAboveCards(
          main,
          ".qxo-xianxin-sync",
          [".qxo-task-companion-right", ".qxo-hecate"],
          320,
          56,
          40,
        );
      },
    });
  },
  async unmount() {}
});
