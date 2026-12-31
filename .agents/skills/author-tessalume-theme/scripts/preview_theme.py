#!/usr/bin/env python3
"""Render a trusted local theme against the repository runtime on synthetic pages."""
import argparse
import base64
import hashlib
import json
import mimetypes
from pathlib import Path
import re

from validate_theme_contract import validate_theme


def read(path):
    return path.read_text(encoding="utf-8-sig")


def measure(value, field):
    if value.endswith(("%", "px")):
        percent = value.endswith("%")
        return {field: "percent" if percent else "pixels", "value": float(value[:-1 if percent else -2])}
    return {field: {"left": "start", "top": "start", "right": "end", "bottom": "end"}.get(value, value)}


def projection(slot):
    p, e = slot["placement"], slot["effects"]
    w, h = p["size"]["width"], p["size"]["height"]
    geometry = {key: p[key] for key in ("scale", "mirrorX", "mirrorY")}
    placement = dict(sizeMode=w if w in ("cover", "contain") else "explicit",
                     width=measure(w, "unit"), height=measure(h, "unit"), geometry=geometry)
    for axis in ("x", "y"):
        placement["position" + axis.upper()] = measure(p["position"][axis], "kind")
        geometry["origin" + axis.upper()] = measure(p["origin"][axis], "kind")
    return dict(e, placement=placement, themeAssetKey=slot["asset"], compositionMode="custom" if slot.get("customPlacement") else "theme",
                motion=slot.get("motion"), responsiveVariants=slot.get("responsiveVariants", []),
                hueRotation=e["hueRotate"],
                overlayColor=e["overlay"]["color"], overlayOpacity=e["overlay"]["opacity"])


def bundle(runtime, manifest, css, script, fingerprint):
    folder = runtime / "Runtime"
    order = json.loads(read(folder / "runtime-bundle.json"))["fragments"]
    envelope = r"// TESSALUME_STANDALONE_ENVELOPE_START.*?// TESSALUME_STANDALONE_ENVELOPE_END"
    js = "\n".join(re.sub(envelope, "", read(folder / name), flags=re.S) for name in order)
    values = dict(THEME_ID_JSON=manifest["id"], CSS_JSON=css, CONFIG_JSON=manifest["config"],
                  TEMPLATE_CSS_JSON=read(runtime / "theme-template-v1.css"), ASSETS_JSON={},
                  HAS_SCRIPT=True, ALLOW_PET_OVERLAY=False, FINGERPRINT_JSON=fingerprint,
                  COMPATIBILITY_PROFILE_JSON=json.loads(read(runtime / "compatibility-profile-v3.json")))
    replacements = {k: json.dumps(v) for k, v in values.items()}
    replacements["SCRIPT_BODY"] = script
    return re.sub(r"__TESSALUME_PAYLOAD_(\w+?)__", lambda m: replacements[m[1]], js)


SHELL = """
<style>
body{margin:0;display:flex;font:16px/1.6 sans-serif}
aside.app-shell-left-panel{width:min(24vw,250px);height:100vh}
main{flex:1;height:100vh;min-width:0}
.thread-scroll-container{height:100%}
.fixture-editor{position:absolute;bottom:6%;left:50%;transform:translateX(-50%);width:min(90%,740px)}
.composer-surface-chrome{flex-direction:column;padding:12px;gap:6px}
textarea{background:transparent;border:0;font:14px sans-serif;resize:none}
._footer_fixture{display:flex;gap:6px}
button{background:transparent;border:0;border-radius:0;color:inherit;padding:4px 8px}
</style>
<aside class="app-shell-left-panel"><div style="padding:16px;line-height:2.5">Codex<br>新聊天<br>分支空间<br>插件<br>置顶</div>
<div data-app-action-sidebar-project-row>项目</div><div data-app-action-sidebar-thread-row>角色档案</div>
<div data-app-action-sidebar-thread-row aria-current="page">主题预览</div></aside>
<main role="main"></main>
"""
COMPOSER = """
<div class="fixture-editor"><div class="composer-surface-chrome" data-composer-surface-variant="default">
<textarea placeholder="和 Codex 一起工作"></textarea>
<div class="_footer_fixture"><button aria-label="添加">＋</button><button data-composer-navigation-target="permissions" aria-label="更改权限"><span>完全访问</span></button>
<span role="img" aria-label="上下文用量 30%" style="margin-left:auto;align-self:center;width:16px;height:16px"><svg width="16" height="16"><circle cx="8" cy="8" r="5" stroke="currentColor" stroke-dasharray="10 22" fill="none"/></svg></span>
<button data-composer-navigation-target="reasoning"><span class="_ModelPickerTrigger_fixture">模型</span></button>
<button aria-label="听写">听写</button><button aria-label="发送">↑</button></div></div></div>
"""
HOME = '<div>' * 6 + '<div data-testid="home-icon"></div>' + '</div>' * 6 + COMPOSER
TASK = """
<div class="thread-scroll-container">
<div data-testid="app-shell-header-context-menu-surface" style="width:max-content">
<div data-app-shell-titlebar-content="true"><span><button class="truncate">主题预览</button></span></div></div>
<div style="padding-top:22vh!important;margin:auto;width:min(65%,680px)">
<div class="NS-message-user"><div data-user-message-bubble="true" style="width:max-content;margin-left:auto">好</div></div>
<div class="NS-message-assistant"><div class="NS-markdown">这是亮暗阅读测试。<br>检查边框和文字对比度。<pre>const ready = true</pre></div></div>
<div data-summary-panel-variant="summary"><div><div><section><button aria-expanded="true">文件修改</button>
<button data-slot="thread-summary-panel-item-button">example.txt +1</button></section></div></div></div>
</div>""" + COMPOSER + "</div>"

METRICS = """() => {
  const q = s => document.querySelector(s);
  const root = q('#tessalume-theme-root');
  const style = (s,p) => getComputedStyle(q(s),p);
  const metrics = {};
  for (const e of root.querySelectorAll('[data-theme-role], [data-theme-part], [data-theme-part] small, [data-theme-part] strong, [data-theme-part] b, [data-theme-role=hero] > p')) {
    const s = getComputedStyle(e), r=e.getBoundingClientRect();
    if(!r.width || !r.height) continue;
    const part = e.dataset.themeRole || e.dataset.themePart || e.parentElement.dataset.themePart || e.parentElement.dataset.themeRole || 'text';
    (metrics[part] ||= []).push({tag:e.tagName, size:[e.offsetWidth,e.offsetHeight],
      font:s.fontSize, radius:s.borderRadius, clip:s.overflow, animation:s.animationName,
      overflowX:e.scrollWidth>e.clientWidth+1 && e.clientWidth>0});
  }
  const sidebar='aside.app-shell-left-panel', editor='.composer-surface-chrome';
  const frame = e => {
    if (!e) return null;
    const s=getComputedStyle(e);
    return {border:s.border, radius:s.borderRadius, shadow:s.boxShadow, color:s.color,
      fill:s.backgroundColor, visible:!!e.getClientRects().length};
  };
  const title=q('[data-tessalume-surface="task-title"]');
  const controls=[...q('._footer_fixture').children].map(e=>({
    name:e.ariaLabel || e.textContent, outer:frame(e), label:frame(e.querySelector('span'))
  }));
  const portraits=[...root.querySelectorAll('[data-theme-part="task-card-art"]')].map(e=>{
    const card=e.closest('[data-theme-role]');
    const key=card.dataset.themeRole + (card.dataset.themePriority ? '-'+card.dataset.themePriority : '');
    const image=getComputedStyle(e).backgroundImage;
    const selected=['','-dark'].filter(s=>{
      const token=getComputedStyle(e).getPropertyValue('--tessalume-asset-'+key+s).trim();
      return token && image===token;
    }).map(s=>key+s);
    return {key,selected,visible:!!e.getClientRects().length};
  });
  return {controls, portraits, title:frame(title),
    titleMarks:title ? ['::before','::after'].map(p=>getComputedStyle(title,p).content) : [],
    classes:document.documentElement.className, layout:root.dataset.tessalumeRightRail,
    meterDimensions:[...root.querySelectorAll('[data-theme-part="sync-meter"] > *')].map(e => [e.offsetWidth, e.offsetHeight]),
    editorOverflow:q(editor).scrollHeight > q(editor).clientHeight+1,
    sidebarSize:style(sidebar,'::after').backgroundSize,
    foreground:style(sidebar,'::before').backgroundImage,
    chatMask:style('main','::after').backgroundImage,
    editorTrim:['::before','::after'].map(p=>[style(editor,p).content,style(editor,p).pointerEvents]),
    metrics};
}"""


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("theme", type=Path)
    cli.add_argument("--repo-root", type=Path, default=Path.cwd())
    cli.add_argument("--output", type=Path, required=True)
    cli.add_argument("--channel", choices=["chrome", "msedge", "chromium"], default="chrome")
    cli.add_argument("--width", type=int, default=2320)
    cli.add_argument("--height", type=int, default=1200)
    args = cli.parse_args()
    repo, theme, out = (x.resolve() for x in (args.repo_root, args.theme, args.output))
    for folder in (theme, repo / "themes", repo / "dist", repo / "optimized-themes"):
        if out.is_relative_to(folder):
            cli.error("Choose an output directory outside themes and build output")
    errors = validate_theme(repo, theme, False)
    if errors:
        cli.error("\n".join(errors))
    try:
        from playwright.sync_api import sync_playwright
    except ImportError:
        cli.error("Install Python playwright and use a locally installed browser")
    manifest = json.loads(read(theme / "manifest.json"))
    slots = json.loads(read(theme / "artwork-defaults.json"))["slots"]
    script, css = read(theme / "theme.js"), read(theme / manifest["entryPoints"]["css"])
    ns = re.search(r'namespace:\s*"([a-z][a-z0-9]*)"', script)[1]
    settings = {m: {k: projection(v[m]) for k,v in slots.items()} for m in ("light","dark")}
    assets = {}
    for k, name in manifest["assets"].items():
        mime = mimetypes.guess_type(name)[0] or "application/octet-stream"
        assets[k] = "data:" + mime + ";base64," + base64.b64encode((theme/name).read_bytes()).decode()
    digest = hashlib.sha256(json.dumps([manifest, css, script, settings, assets]).encode()).hexdigest()
    runtime = bundle(repo/"src/Tessalume.App/Compatibility",manifest,css,script,digest)
    out.mkdir(exist_ok=True,parents=True)
    results = {"theme":manifest["id"],"fixturePayload":digest,"viewport":[args.width,args.height]}
    with sync_playwright() as pw:
        browser = pw.chromium.launch(channel=args.channel,headless=True)
        tab = browser.new_page(viewport=dict(width=args.width,height=args.height),service_workers="block")
        tab.route("**/*", lambda route: route.abort())
        tab.set_content(SHELL)
        tab.evaluate("s=>{document.querySelector('main').innerHTML=s}",TASK.replace("NS-",ns+"-"))
        tab.evaluate("([a,s])=>{window.__TESSALUME_STAGED_ASSETS__=a;window.__TESSALUME_STAGED_VISUAL_SETTINGS__=s}",[assets,settings])
        tab.evaluate(runtime)
        for page in ("task","home"):
            if page == "home":
                tab.evaluate("s=>{document.querySelector('main').innerHTML=s}",HOME)
            tab.wait_for_selector("html."+ns+"-theme.tessalume-is-"+page,state="attached",timeout=5000)
            for mode in ("light","dark"):
                tab.evaluate("dark=>document.documentElement.classList.toggle('electron-dark',dark)",mode=="dark")
                if page == "task":
                    tab.locator("textarea").fill("第一行输入\n第二行输入")
                tab.wait_for_timeout(500)
                key = page+"-"+mode
                results[key]=tab.evaluate(METRICS)
                tab.screenshot(path=out/(key+".png"))
                action = tab.locator('._footer_fixture button').last
                action.evaluate("e=>{e.ariaLabel='停止';e.textContent='■'}")
                results[key]["stop"] = tab.evaluate(METRICS)["controls"][-1]
                action.evaluate("e=>{e.ariaLabel='发送';e.textContent='↑'}")
        browser.close()
    (out/"metrics.json").write_text(json.dumps(results,indent=2,ensure_ascii=False),encoding="utf8")
    print(f"Fixture only: {manifest['id']} {digest[:12]} -> {out}")


if __name__ == "__main__":
    main()
