registerTheme({
  async mount(context) {
    const { root, config } = context;
    root.setAttribute("aria-hidden", "true");

    const feather = `<path d="M2 28Q3 11 14 7L11 13L23 0Q24 16 15 20L18 15Q11 24 2 28Z" fill="currentColor"/>
      <path d="M1 30Q13 15 19 9" fill="none" stroke="var(--changli-gold)" stroke-width="1.4"/>`;
    const wing = `<path d="M39 43C24 41 12 29 3 6Q17 18 29 20L18 7Q35 16 39 36Q23 20 14 21Q25 31 39 43" fill="currentColor"/>
      <path d="M37 44Q17 38 9 27Q10 38 23 44L14 43Q26 53 37 44M38 47Q17 52 15 73Q24 56 34 56L28 67Q39 59 38 47" fill="var(--changli-gold)"/>`;
    const bird = `<g class="changli-bird">
      ${wing}<g transform="translate(80) scale(-1 1)">${wing}</g>
      <path d="M40 78Q31 63 38 43C46 27 27 28 35 17L40 22L49 13L44 24Q57 34 44 46L47 60L42 55Z" fill="currentColor"/>
      <path d="M37 24L28 29L39 29M40 46L36 54L40 62L44 54Z" fill="var(--changli-gold)"/>
    </g>`;
    const knot = `<svg viewBox="0 0 44 44" fill="none" stroke-width="3">
      <path stroke="currentColor" d="M22 22C-9 4 8 40 22 22S4-9 22 22S53 4 22 22S40 53 22 22Z"/>
      <path d="M22 14L30 22L22 30L14 22Z" fill="var(--changli-gold)"/></svg>`;
    const board = positions => `<g stroke="var(--changli-gold)" stroke-width=".7">
      <path d="M0 6H120M0 16H120M0 26H120M10 0V32M30 0V32M50 0V32M70 0V32M90 0V32M110 0V32" fill="none" opacity=".56"/>
      ${positions.map(([x,y],i)=>`<ellipse class="changli-stone" style="--move:${i}" cx="${x}" cy="${y}" rx="5.4" ry="4.7" fill="${i%2?'#fff9ec':'#251925'}"/>`).join("")}
    </g>`;
    const stones = board([[30,6],[50,16],[70,16],[90,26],[70,6]]);
    const tableau = `<svg viewBox="0 0 318 44" class="changli-tableau">
      <g transform="translate(0 6)">${stones}</g>
      <g transform="translate(134 -2) scale(.6)">${bird}</g>
      <path d="M190 24Q229 -2 265 19T316 12M188 30Q219 7 254 20T310 24" fill="none" stroke="var(--changli-gold)"/>
      ${[0,1,2].map(i=>`<g transform="translate(${201+37*i} ${7+4*i}) scale(.7)"><g class="changli-ash" style="--move:${i}">${feather}</g></g>`).join("")}
    </svg>`;
    const blade = `<svg viewBox="0 0 86 86" class="changli-blade">
      <g transform="translate(1 3)">${bird}</g>
      <g transform="rotate(44 43 43)" stroke="#8b4625" stroke-linejoin="round">
        <path d="M43 -11L48 52L43 60L38 53Z" fill="#b71d20"/>
        <path d="M43 -11V54L39 51Z" fill="#ffd48b" stroke="none"/>
        <path d="M40 55H46V81H40Z" fill="#30202a"/>
        <path d="M24 48Q39 58 43 45Q48 57 62 48L51 59H35ZM43 77L49 83L43 90L37 83Z" fill="#ffd17d"/>
        <path d="M39 64L47 61M39 70L47 67M39 76L47 73" stroke="#efa64e" stroke-width="2"/>
      </g></svg>`;

    context.renderTemplateV1({
        stageClass: "changli-stage",
        hero: { tag: "section", className: "changli-hero-copy", html: `<span class="changli-hero-kicker" data-theme-part="hero-kicker">
            <i></i>
            <span class="changli-light-only">${config.kickerLight}</span>
            <span class="changli-dark-only">${config.kickerDark}</span>
          </span>
          <h1 class="changli-light-only" data-theme-part="hero-title-light">${config.headingLight}<br><em>${config.headingLightAccent}</em></h1>
          <h1 class="changli-dark-only" data-theme-part="hero-title-dark">${config.headingDark}<br><em>${config.headingDarkAccent}</em></h1>
          <p>${config.subtitle}</p>
          <div class="changli-hero-motion" data-theme-part="hero-motion" aria-label="${config.motionLabel}">${tableau}</div>
          <div class="changli-hero-note" data-theme-part="hero-note">
            <small>${config.noteLabel}</small>
            <strong class="changli-light-only">${config.noteLight}</strong>
            <strong class="changli-dark-only">${config.noteDark}</strong>
          </div>` },
        identity: { tag: "div", className: "changli-identity", html: `<span data-theme-part="identity-emblem">${knot}</span>
          <div data-theme-part="identity-copy"><b>${config.title}</b><small>${config.status}</small></div>
          <i data-theme-part="identity-status"></i>` },
        taskLeft: { tag: "aside", className: "changli-task-card changli-task-card-left", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.leftCardTitle}</b><small>${config.leftCardMeta}</small></div>` },
        taskSecondary: { tag: "aside", className: "changli-task-card changli-task-card-right changli-task-card-secondary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.secondaryCardTitle}</b><small>${config.secondaryCardMeta}</small></div>` },
        taskPrimary: { tag: "aside", className: "changli-task-card changli-task-card-right changli-task-card-primary", html: `<i data-theme-part="task-card-art"></i>
          <div data-theme-part="task-card-caption"><b>${config.primaryCardTitle}</b><small>${config.primaryCardMeta}</small></div>` },
        memory: { tag: "aside", className: "changli-memory", html: `<small>${config.memoryLabel}</small>
          <span data-theme-part="memory-meter"><svg viewBox="0 0 144 44" data-changli-signal="fire-line">
      <defs>
        <linearGradient id="changli-metal" x2=".25" y2="1"><stop stop-color="#fff4c4"/><stop offset=".32" stop-color="#bf772a"/><stop offset=".56" stop-color="#ffeb9f"/><stop offset="1" stop-color="#a55420"/></linearGradient>
        <linearGradient id="changli-gem" x2=".35" y2="1"><stop stop-color="#ffda60"/><stop offset=".44" stop-color="#f53c12"/><stop offset="1" stop-color="#880924"/></linearGradient>
      </defs>
      <g transform="translate(6 10) scale(1.1 .85)">
        ${board([[10,26],[30,26],[90,26],[110,26],[50,6]])}
        <path class="changli-line" pathLength="100" d="M10 26H30V16H50V6" fill="none" stroke="#ff8922" stroke-width="1.5"/>
      </g>
      ${[0,1].map(i=>`<g transform="translate(${i*144} 0) scale(${1-2*i} 1)">
        <g class="changli-pinions" fill="url(#changli-gem)" stroke="url(#changli-metal)" stroke-width=".85">
          <path d="M65 29Q47 26 39 10L46 15Q39 7 27 5Q48 4 65 29M61 32C38 34 33 14 5 13Q18 10 31 15L27 10Q46 26 61 32"/>
          <path d="M65 33Q47 39 34 27Q44 32 49 30M63 34Q51 43 42 38Q54 39 63 34"/>
          <path d="M58 30Q37 13 10 8" fill="none"/>
        </g></g>`).join("")}
      <g transform="translate(72 25)">
        <circle r="14" class="changli-ring" fill="none" stroke="currentColor"/>
        <circle r="13" fill="#311525" stroke="url(#changli-metal)" stroke-width="2"/>
        <path d="M-10 1Q-8 13 4 9M-9 -6Q0 -14 9 -6" stroke="#ffdb92" fill="none"/>
        <path class="changli-flare" d="M0 10Q-13 6 -9 -10Q-8 -4 -5 -4Q3 -11 -1 -23Q10 -16 6 -5L11 -10Q13 4 0 10" fill="url(#changli-gem)" stroke="#ffcd71"/>
        <path d="M0 8Q-6 4 2 -7Q7 2 0 8" fill="#fff1ab"/>
      </g></svg></span>` },
        syncPanel: { tag: "div", className: "changli-sync-panel", html: `<span class="changli-sync-copy" data-theme-part="sync-copy">
          <small>${config.syncLabel}</small>
          <b>${config.syncTitle} <strong>${config.syncValue}</strong><em>/${config.syncTotal}</em></b>
        </span>
        <span class="changli-sync-core" data-theme-part="sync-core"><svg viewBox="0 0 80 80">${bird}</svg></span>
        <span class="changli-sync-meter" data-theme-part="sync-meter">${[0,1,2,3].map(i=>`<svg viewBox="0 0 25 32" style="--move:${i}">${feather}
          <path class="changli-vein" pathLength="100" d="M2 29Q9 19 19 9M9 20L10 13M12 17L17 16" fill="none" stroke="#ffdd83" stroke-width="1.5"/></svg>`).join("")}</span>
        <span class="changli-sync-state" data-theme-part="sync-state"><small>${config.syncStateLabel}</small><b><i></i>${config.syncState}</b></span>` },
        composerAccessory: { tag: "div", className: "changli-composer-accessory", html: `${blade}` },
      });

    return context.mountCanonicalTheme({
      namespace: "changli",
      themeClass: "changli-theme",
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
        positionComposerAccessory(main, ".changli-composer-accessory");
        positionPanelAboveCards(
          main,
          ".changli-sync-panel",
          [".changli-task-card-secondary", ".changli-task-card-primary"],
          320,
          56,
          40,
        );
      },
    });
  },
  async unmount() {}
});
