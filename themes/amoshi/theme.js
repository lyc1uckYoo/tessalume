registerTheme({
  async mount(context) {
    const { root, config } = context;
    root.setAttribute("aria-hidden", "true");


    // 两条交错的晶面，共用一条连续的光路。
    const star = '<path class="amoshi-glint" fill="currentColor" d="M0-9Q1-1 10 0Q1 1 0 9Q-1 1-10 0Q-1-1 0-9"/>';
    const mirror = draw => [-1,1].map(side =>
      `<g transform="scale(${side} 1)">${draw(side)}</g>`).join("");
    const flower = `<g class="amoshi-bloom">
      ${Array.from({length:5},(_,i)=>`<g transform="rotate(${72*i})">
        <path d="M0 1Q-11-8 0-18Q11-8 0 1" fill="var(--amoshi-deep)" stroke="var(--amoshi-accent-2)" stroke-width=".9"/>
        <path d="M0 0L0-16L4-9Z" fill="var(--amoshi-ice)"/>
        <path d="M0 0L-4-9L0-14Z" fill="var(--amoshi-lilac)" opacity=".9"/>
      </g>`).join("")}
      <g color="white">${star}</g></g>`;
    const icon = art => `<svg viewBox="-21 -21 42 42" aria-hidden="true">${art}</svg>`;
    const loop = "M0 0C-65-54-65 54 0 0S65 54 0 0Z";
    const ribbon = `<defs>
      <linearGradient id="amoshi-silk" x2="1" y2=".36">
        <stop stop-color="var(--amoshi-deep)"/><stop offset=".26" stop-color="var(--amoshi-ice)"/>
        <stop offset=".54" stop-color="var(--amoshi-lilac)"/><stop offset=".76" stop-color="var(--amoshi-accent-2)"/>
        <stop offset="1" stop-color="var(--amoshi-gold)"/>
      </linearGradient></defs>
      <path d="${loop}" fill="none" stroke="var(--amoshi-deep)" stroke-width="5.6"/>
      <path d="${loop}" fill="none" stroke="url(#amoshi-silk)" stroke-width="4.3"/>
      ${mirror(()=>`<path d="M0 0C26-26 46-23 49-3C40-18 26-17 0 0" fill="url(#amoshi-silk)"/>
        <path d="M3 2Q37 29 48 4Q37 17 3 2" fill="var(--amoshi-lilac)" opacity=".8"/>
        <path d="M10-9L28-15L36-18L28-11Z" fill="#fff" opacity=".7"/>`)}
      <path d="M-17 12Q-10 9 0 0T17-12" fill="none" stroke="var(--amoshi-solid)" stroke-width="7"/>
      <path d="M-17 12Q-10 9 0 0T17-12" fill="none" stroke="url(#amoshi-silk)" stroke-width="5"/>
      <path class="amoshi-trace" d="${loop}" fill="none" pathLength="100" stroke="#fff" stroke-width="2" stroke-linecap="round"/>`;
    const wings = mirror(side=>`
      <g fill="none" stroke="var(--amoshi-gold)" stroke-width=".85">
        <path d="M38 4Q74-19 112-3L153 0M40-4Q89 14 126 2L151 0"/>
        <path class="amoshi-echo" d="M37 0C64 23 107-15 151 0" pathLength="64" stroke="var(--amoshi-accent)" stroke-width="1.6"/>
      </g>
      ${[0,1,2,3].map(i=>`<g transform="translate(${64+i*19} ${[0,-3,2,0][i]}) scale(${1-i*.16})">
        <g class="amoshi-quill" style="--lag:${-i*.53+(side<0?-2:0)}s">
          <path d="M-8 3L-1-3L12-7L4 1Z" fill="var(--amoshi-accent-2)"/>
          <path d="M-8 3L3-2L12-7L4 1Z" fill="var(--amoshi-ice)"/>
          <path d="M-8 3L3-2L4 1Z" fill="var(--amoshi-lilac)"/>
        </g></g>`).join("")}
      <g transform="translate(143 0) scale(.58)" color="var(--amoshi-gold)">${star}</g>`);
    // 尖峰、倒影与水纹各自独立，保持插画上半部通透。
    const shore = `<g transform="translate(72 23)">
      <g class="amoshi-refraction">
        <path d="M-22 1A22 22 0 0 1 22 1" stroke="var(--amoshi-gold)" fill="none" stroke-dasharray="21 3 1 3"/>
        <g class="amoshi-light-only"><path d="M-14 0A14 14 0 0 1 14 0Z" fill="#ffc883"/></g>
        <g class="amoshi-dark-only"><path d="M-1-18A10 10 0 1 0 10-7Q-2-5-1-18" fill="#fff3cb"/></g>
      </g>
      ${mirror(()=>`<path d="M2 2L24-8L28-4L41-18L52-5L58-10L70 2Z" fill="var(--amoshi-lilac)" opacity=".65"/>
        <path d="M6 2L33-5L41-18L46-4L58-10L70 2Z" fill="var(--amoshi-deep)"/>
        <path d="M15 0L33-5L41-18L36-2L44 1ZM53-2L58-10L64-3Z" fill="var(--amoshi-ice)"/>
        <path d="M36-2L41-18L46-4Z" fill="var(--amoshi-accent-2)"/>
        <path d="M4 2H70L54 6L43 5L36 13L26 6Z" fill="var(--amoshi-accent-2)" opacity=".22"/>`)}
      <g stroke="var(--amoshi-accent)" stroke-linecap="round" opacity=".8">
        <path d="M-68 2H68"/><path class="amoshi-ripple" d="M-60 6H-28M-21 6H-5M9 6H45M-42 11H-14M-6 11H18M32 10H54M-26 16H26"/>
      </g>
      <g transform="translate(0 -3) scale(.53)" color="var(--amoshi-gold)">${star}</g>
      <path class="amoshi-reflection" stroke="var(--amoshi-gold)" d="M-8 4H8M-5 7H6M-3 10H4M-2 13H2"/>
      <g class="amoshi-meteor" stroke="var(--amoshi-ice)" fill="none"><path d="M54-21L22-14M63-16L49-13"/></g>
    </g>`;
    const lyre = icon(`<g class="amoshi-lyre">
      ${mirror(()=>`<path d="M0 14Q-17 8-10-5L-17-16Q-4-13-6-3Q-10 5 0 10Z" fill="var(--amoshi-deep)" stroke="var(--amoshi-gold)"/>
        <path d="M-15-14L-7-8L-10 1L-12-6Z" fill="var(--amoshi-ice)"/>
        <path d="M-4-8V6M-8-8H0" fill="none" stroke="var(--amoshi-accent-2)"/>`)}
      <path d="M0-17L3-8L0 8L-3-8Z" fill="var(--amoshi-accent)"/>
      <path d="M0 9L4 13L0 20L-4 13Z" fill="var(--amoshi-gold)"/>
      <g transform="translate(0 -7) scale(.5)" color="var(--amoshi-ice)">${star}</g>
    </g>`);
    const strings = `<svg viewBox="-62 -18 124 36" aria-hidden="true" fill="none">
      ${mirror(()=>`<path d="M0 0Q26-20 59 0Q26 20 0 0" stroke="var(--amoshi-gold)" opacity=".7"/>
        <path class="amoshi-chord" d="M0 0C18 31 33-19 60 0" stroke="var(--amoshi-accent-2)" stroke-width="1.5"/>
        <path class="amoshi-chord amoshi-counter" d="M0 0C18-31 33 19 60 0" stroke="var(--amoshi-lilac)" stroke-width="1.4"/>
        ${[0,1,2,3,4].map(i=>`<g transform="translate(${12+i*10} 0)"><path class="amoshi-harmonic" style="--lag:${-.21*i}s" d="M0 -${[6,12,9,6,3][i]}V${[6,12,9,6,3][i]}" stroke="var(--amoshi-accent)" stroke-width="1.4"/></g>`).join("")}
        <path d="M55 0L59-4L62 0L59 4Z" fill="var(--amoshi-gold)"/>`)}
      <path d="M0-15L7 0L0 15L-7 0Z" fill="var(--amoshi-deep)" stroke="var(--amoshi-accent-2)"/>
      <path d="M0-14L6 0L0 6L-4 0Z" fill="var(--amoshi-ice)"/>
      <g color="white" transform="scale(.52)">${star}</g></svg>`;
    const bird = `<g class="amoshi-pendant">
      ${mirror(()=>`<g class="amoshi-pinions">
        <path d="M0-2Q12-26 35-30L29-16L34-17L22-5L27-4L12 4L3 2Z" fill="var(--amoshi-deep)" stroke="var(--amoshi-gold)" stroke-width=".8"/>
        <path d="M3 0L14-17L35-30L22-12L32-16L16-4L23-4L8 3Z" fill="var(--amoshi-accent-2)"/>
        <path d="M5 0L35-30L22-12L13-6L29-14L16-4L22-4Z" fill="var(--amoshi-ice)"/>
        <path d="M6-2L14-17L35-30L19-16ZM9 2L18-3L24-4L12 3Z" fill="var(--amoshi-lilac)"/>
        <path d="M7-3L35-30M10 0L29-14" stroke="white" opacity=".86"/>
        <path d="M6 2Q24 20 32-3" fill="none" stroke="var(--amoshi-gold)"/>
        <g transform="translate(28 4) scale(.42)" color="var(--amoshi-ice)">${star}</g>
      </g>`)}
      <g class="amoshi-drop">
        <path d="M-14 5L0 19L14 5M0 9V27" stroke="var(--amoshi-gold)" fill="none"/>
        <path d="M0 11L6 23L0 35L-6 23Z" fill="var(--amoshi-deep)" stroke="var(--amoshi-ice)"/>
        <path d="M0 13L4 23L0 30L-2 23Z" fill="var(--amoshi-ice)"/>
        <path d="M0 14L0 26L-4 23Z" fill="white"/>
      </g>
      <g transform="translate(0 -2) scale(.72)">${flower}</g>
      <path d="M-4-12L0-21L4-12L0-8Z" fill="var(--amoshi-ice)" stroke="var(--amoshi-gold)"/>
    </g>`;
    context.renderTemplateV1({
        stageClass: "amoshi-stage",
        hero: { tag: "section", className: "amoshi-hero-copy", html: `<span class="amoshi-hero-kicker" data-theme-part="hero-kicker">
            <i></i>
            <span class="amoshi-light-only">${config.kickerLight}</span>
            <span class="amoshi-dark-only">${config.kickerDark}</span>
          </span>
          <h1 class="amoshi-light-only" data-theme-part="hero-title-light">${config.headingLight}<br><em>${config.headingLightAccent}</em></h1>
          <h1 class="amoshi-dark-only" data-theme-part="hero-title-dark">${config.headingDark}<br><em>${config.headingDarkAccent}</em></h1>
          <p>${config.subtitle}</p>
          <div class="amoshi-hero-motion" data-theme-part="hero-motion" aria-label="${config.motionLabel}">
            <svg viewBox="-155 -19 310 38" aria-hidden="true">
              ${wings}<g transform="scale(.87)">${ribbon}</g>
              <g color="var(--amoshi-gold)">${star}</g>
            </svg></div>
          <div class="amoshi-hero-note" data-theme-part="hero-note">
            <small>${config.noteLabel}</small>
            <strong class="amoshi-light-only">${config.noteLight}</strong>
            <strong class="amoshi-dark-only">${config.noteDark}</strong>
          </div>` },
        identity: { tag: "div", className: "amoshi-identity", html: `<span data-theme-part="identity-emblem">${icon(flower)}</span>
          <div data-theme-part="identity-copy"><b>${config.title}</b><small>${config.status}</small></div>
          <i data-theme-part="identity-status"></i>` },
        taskLeft: { tag: "aside", className: "amoshi-task-card amoshi-task-card-left", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.leftCardTitle}</b><small>${config.leftCardMeta}</small></div>` },
        taskSecondary: { tag: "aside", className: "amoshi-task-card amoshi-task-card-right amoshi-task-card-secondary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.secondaryCardTitle}</b><small>${config.secondaryCardMeta}</small></div>` },
        taskPrimary: { tag: "aside", className: "amoshi-task-card amoshi-task-card-right amoshi-task-card-primary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.primaryCardTitle}</b><small>${config.primaryCardMeta}</small></div>` },
        memory: { tag: "aside", className: "amoshi-memory", html: `<small>${config.memoryLabel}</small>
          <span data-theme-part="memory-meter"><svg viewBox="0 0 144 44" aria-hidden="true">
            ${shore}</svg></span>` },
        syncPanel: { tag: "div", className: "amoshi-sync-panel", html: `<span class="amoshi-sync-copy" data-theme-part="sync-copy">
          <small>${config.syncLabel}</small>
          <b>${config.syncTitle}</b>
        </span>
        <span class="amoshi-sync-core" data-theme-part="sync-core">${lyre}</span>
        <span class="amoshi-sync-meter" data-theme-part="sync-meter">${strings}</span>
        <span class="amoshi-sync-state" data-theme-part="sync-state"><small>${config.syncStateLabel}</small><b><i></i>${config.syncState}</b></span>` },
        composerAccessory: { tag: "div", className: "amoshi-composer-accessory", html: `<svg viewBox="-38 -38 76 76" aria-hidden="true">
          ${bird}</svg>` },
      });

    return context.mountCanonicalTheme({
      namespace: "amoshi",
      themeClass: "amoshi-theme",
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
        positionComposerAccessory(main, ".amoshi-composer-accessory");
        positionPanelAboveCards(
          main,
          ".amoshi-sync-panel",
          [".amoshi-task-card-secondary", ".amoshi-task-card-primary"],
          320,
          56,
          40,
        );
      },
    });
  },
  async unmount() {}
});
