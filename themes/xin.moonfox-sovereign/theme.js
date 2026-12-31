registerTheme({
  async mount(context) {
    const { root, config } = context;
    root.setAttribute("aria-hidden", "true");
    // 应世相的梁鸢与月灯，照世相的活字与城阙。所有图形使用局部坐标。
    const pair = (human, divine) => `<g class="xmf-day">${divine}</g><g class="xmf-night">${human}</g>`;
    const svg = (box, body) => `<svg aria-hidden="true" viewBox="${box}" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round">${body}</svg>`;
    const sun = '<path fill="var(--xmf-lit)" d="M0-10Q1-1 8 0Q1 1 0 10Q-1 1-8 0Q-1-1 0-10Z"/>';
    const heart = '<path fill="var(--xmf-ruby)" d="M0-14C0-8 10-5 5 2L0 13L-5 2C-10-5 0-8 0-14Z"/><path d="M0-7Q6-1 0 6Q-6-1 0-7" fill="#ffde96"/><circle cy="16" r="1" fill="currentColor"/>';
    const lamp = `<g class="xmf-lamp"><path d="M0-21V-14M-5-13H5M-4 12H4M0 13V20"/><path fill="var(--xmf-ruby)" d="M-5-12Q-18 0-5 11H5Q18 0 5-12Z"/><path class="xmf-wick" fill="var(--xmf-lit)" d="M-3-11Q-10 0-3 10H3Q10 0 3-11Z"/><path d="M0-11V10M-10-5H10M-10 5H10M-2 16L-3 21M2 16L3 21"/></g>`;
    const bird = `<g class="xmf-bird"><path fill="var(--xmf-ruby)" d="M-16 7L-5-1Q3-7 8-4L14-2L7 0Q2 6-6 3L-12 10L-9 4Z"/><path class="xmf-wing" fill="var(--xmf-lit)" d="M1 0Q-2-12-18-15L-12-8L-15-9L-7-2Z"/><path d="M-10-10L-2-3"/><circle cx="5" cy="-2" r=".8" fill="#fff"/></g>`;
    const block = '<path fill="var(--xmf-ink)" d="M0-9L9-4V5L0 10L-9 5V-4Z"/><path d="M-9-4L0 1L9-4M0 1V10M-5-4L0-7L5-4L0-1Z" fill="var(--xmf-lit)"/>';
    const gate = '<path fill="var(--xmf-ink)" d="M-13 12V-4L-18-8Q-5-8 0-15Q5-8 18-8L13-4V12H6V2Q0-4-6 2V12Z"/><path d="M-13-4H13M-10 0V10M10 0V10M-19 12H19M-15 15H15M0-17V-11"/>';
    const strip = (count, pitch, detail) => Array.from({length:count},(_,i)=>
      `<g transform="translate(${(i-(count-1)/2)*pitch} 0)"><g class="xmf-step" style="--n:${i}">${detail(i)}</g></g>`).join("");
    const skyline = '<path d="M2 31H42L49 24H80L88 31H138M182 31H232L240 24H271L278 31H318M16 34H46M274 34H304"/><path class="xmf-stitch" d="M1 29Q76 0 160 22T319 12"/>';
    // 水面留在原位，灯影随水错开。城门两翼的活字依次合印。
    const banks = [-1,1].map(side => `<g transform="translate(160 0) scale(${side} 1)">
      <path opacity=".55" d="M26 30H42V23L50 18L58 23V30H69V19L77 14L85 19V30H111V25L119 20L127 25V30H151M65 19H89M40 23H60M115 25H123"/>
      <path class="xmf-reflection" d="M19 35H54M62 35H95M104 35H146M36 39H78M92 39H126M69 42H98"/>
    </g>`).join("");
    const story = svg("0 0 320 46", banks + pair(
      `<path d="M2 3Q65 27 111 6M209 6Q260 27 318 3"/>
       ${[31,88,232,289].map((x,i)=>`<g transform="translate(${x} ${i%3?21:17}) scale(${i%3 ? .62 : .48})" style="--phase:${-i*1.3}s">${lamp}</g>`).join("")}
       <g transform="translate(160 22)"><g class="xmf-flight">${bird}</g></g>`,
      `<path d="M136 29A24 24 0 0 1 184 29M132 29A28 28 0 0 1 188 29" stroke-dasharray="13 2 1 2"/>
       <g transform="translate(160 19)">${strip(7,42,i=>i===3?gate:i%3?block:sun)}</g>`)+skyline);
    const memory = svg("0 0 144 44", pair(
      `<path d="M1 22H23Q50-8 77 22H89M24 22H33Q50 4 67 22H76M13 18H23Q50-12 77 18H86M29 12V16M39 6V10M50 4V8M61 6V10M71 12V16"/>
       <g transform="translate(105 19) scale(.83)">${lamp}</g>
       <g class="xmf-ripple"><path d="M6 27H33M39 27H68M14 31H42M55 31H76M33 35H60M85 38H124M114 30H140M119 26H134"/></g>
       <g transform="translate(48 23) scale(.42)">${bird}</g>`,
      `<path d="M1 29H23V22H29V15H35V23H44V29H100V23H109V15H115V22H121V29H143M13 33H50L57 39H87L94 33H131M21 18L32 12L43 18M101 18L112 12L123 18"/>
       <g transform="translate(72 22)"><g class="xmf-arch">${gate}</g></g>
       <path class="xmf-stitch" d="M1 25L32 6L54 16M90 16L112 6L143 25"/> `));
    const resonance = svg("0 0 118 36", `<g transform="translate(59 18)">
      <path opacity=".45" d="M-58 0Q-32-16-10 0Q-32 16-58 0M58 0Q32-16 10 0Q32 16 58 0"/>
      <path class="xmf-inlay" d="M-58 0H-7M58 0H7" stroke="var(--xmf-lit)" stroke-width="2"/>
      ${strip(11,10,i=>{
        const x=Math.abs(i-5);
        if(!x) return `<g class="xmf-imprint">${pair(heart,sun)}</g>`;
        const h=[0,7,12,5,8,3][x];
        return `<g class="xmf-chime" style="--beat:${x}">${pair(
          '<path d="M0-'+h+'V'+h+'"/><path d="M0-4L3 0L0 4L-3 0Z" fill="var(--xmf-ruby)"/>',
          '<path d="M-2-'+h+'H2V'+h+'H-2Z" fill="var(--xmf-ink)"/><path d="M-2 0H2" stroke="var(--xmf-lit)"/>')}</g>`;
      })}
    </g>`);
    const medallion = svg("0 0 96 96", `<g transform="translate(48 43)">
      <g class="xmf-filigree">
        ${[0,90,180,270].map(angle=>`<g transform="rotate(${angle})">
          <path d="M-30-24Q-20-38-6-37L0-42L6-37Q20-38 30-24M-21-27L-11-31M11-31L21-27"/>
          <path fill="var(--xmf-lit)" d="M0-42L3-37L0-33L-3-37Z"/>
        </g>`).join("")}
      </g>
      <g class="xmf-heart-halo">${pair(
        '<path d="M-30 4A30 30 0 1 1 28 10M-25 11A28 28 0 0 0 25 11" stroke-width="1.7"/><path d="M-34-3L-27-10L-20-3L-27 4ZM20-3L27-10L34-3L27 4Z" fill="var(--xmf-ruby)"/>',
        '<path d="M0-35L35 0L0 35L-35 0ZM-24-11V-24H-11M24-11V-24H11M-24 11V24H-11M24 11V24H11" stroke-width="1.6"/><circle r="27" stroke-dasharray="9 4 1 4"/>')}</g>
      <g class="xmf-heart-jewel">${pair('<g transform="scale(1.43)">'+lamp+'</g>','<g transform="scale(1.45)">'+heart+'</g>')}</g>
      <g class="xmf-drop"><path d="M-14 24L-10 37L0 44L10 37L14 24M0 31V49"/><path d="M0 39L4 45L0 51L-4 45Z" fill="var(--xmf-ruby)"/></g>
      ${pair('<g transform="translate(16 -21) scale(.83)">'+bird+'</g>','<g transform="translate(0 -29) scale(.6)">'+sun+'</g>')}
    </g>`);
    const edge = svg("0 0 100 20", '<path d="M0 15H12L20 7H35L40 12H60L65 7H80L88 15H100"/><g transform="translate(50 9) scale(.55)">'+pair(bird,heart)+'</g>');
    context.renderTemplateV1({
        stageClass: "xmf-stage",
        hero: { tag: "section", className: "xmf-hero-copy", html: `<span class="xmf-kicker" data-theme-part="hero-kicker"><i></i><span class="xmf-light-only">HSIN · 照世相</span><span class="xmf-dark-only">HSIN · 应世相</span></span>
          <h1 class="xmf-light-only" data-theme-part="hero-title-light">万阙垂天<br><em>照见人间</em></h1>
          <h1 class="xmf-dark-only" data-theme-part="hero-title-dark">浮灯藏愿<br><em>长街听心</em></h1>
          <p>${config.subtitle}</p>
          <div class="xmf-phases" data-theme-part="hero-motion" aria-label="梁鸢与玄方">
            ${story}
          </div>
          <div class="xmf-oracle-note" data-theme-part="hero-note"><small>梦州</small><strong class="xmf-light-only">玄方机巧</strong><strong class="xmf-dark-only">人间烟火</strong></div>` },
        identity: { tag: "div", className: "xmf-identity", html: `<span data-theme-part="identity-emblem">${svg("0 0 40 40", '<g transform="translate(20 20)">'+pair(bird,heart)+'</g>')}</span><div data-theme-part="identity-copy"><b>${config.title}</b><small>${config.status}</small></div><i data-theme-part="identity-status"></i>` },
        taskLeft: { tag: "aside", className: "xmf-task-card xmf-task-card-left", html: `<i data-theme-part="task-card-art"></i><div data-theme-part="task-card-caption">${edge}<b class="xmf-light-only">照鉴</b><b class="xmf-dark-only">梁鸢</b></div>` },
        taskSecondary: { tag: "aside", className: "xmf-task-card xmf-task-card-right xmf-task-card-human", html: `<i data-theme-part="task-card-art"></i><div data-theme-part="task-card-caption">${edge}<b class="xmf-light-only">垂眸</b><b class="xmf-dark-only">藏锋</b></div>` },
        taskPrimary: { tag: "aside", className: "xmf-task-card xmf-task-card-right xmf-task-card-fox", html: `<i data-theme-part="task-card-art"></i><div data-theme-part="task-card-caption">${edge}<b class="xmf-light-only">天衡</b><b class="xmf-dark-only">迎春</b></div>` },
        memory: { tag: "aside", className: "xmf-memory", html: `<small>${config.memoryLabel}</small><span data-theme-part="memory-meter">${memory}</span>` },
        syncPanel: { tag: "div", className: "xmf-heart-covenant", html: `<span class="xmf-covenant-copy" data-theme-part="sync-copy">
          <small>梦州边庭</small>
          <b>万相分形</b>
        </span>
        <span class="xmf-covenant-seal" data-theme-part="sync-core">${svg("0 0 44 44", '<g transform="translate(22 22)">'+pair(bird,gate)+'</g>')}</span>
        <span class="xmf-covenant-flames" data-theme-part="sync-meter">${resonance}</span>
        <span class="xmf-covenant-state" data-theme-part="sync-state"><b class="xmf-light-only">照世</b><b class="xmf-dark-only">应世</b></span>` },
        composerAccessory: { tag: "div", className: "xmf-composer-charm", html: `<span class="xmf-heart-pendant">${medallion}</span>` },
      });

    return context.mountCanonicalTheme({
      namespace: "xmf",
      themeClass: "xmf-theme",
      templateVersion: "1.0",
      preserveRoot: true,
      adaptiveLayout: true,
      sidebar: {
        palette: ["dawn", "heart", "moon", "fox"],
        projectTone: "phase",
        threadIndex: "thread",
        sections: { "置顶": "浮灯", "项目": "万阙" },
      },
      onEnsure({ main, positionComposerAccessory, positionPanelAboveCards }) {
        positionComposerAccessory(main, ".xmf-composer-charm");
        positionPanelAboveCards(
          main,
          ".xmf-heart-covenant",
          [".xmf-task-card-human", ".xmf-task-card-fox"],
          320,
          56,
          40,
        );
      },
    });
  },
  async unmount() {}
});
