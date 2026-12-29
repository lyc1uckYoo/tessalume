"""Optional issue #6 regression probe. Run after a build with Python Playwright and Edge."""
import base64
import json
from pathlib import Path
from subprocess import run
from tempfile import TemporaryDirectory

from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]
COMPAT = ROOT / "src/Tessalume.App/Compatibility"


def payload(runtime, folder):
    def read(name):
        return (folder / name).read_text("utf-8-sig")

    manifest = json.loads(read("manifest.json"))
    assets = {}
    for key, path in manifest["assets"].items():
        data = base64.b64encode((folder / path).read_bytes()).decode()
        mime = Path(path).suffix[1:].replace("jpg", "jpeg")
        assets[key] = f"data:image/{mime};base64,{data}"
    values = dict(
        THEME_ID_JSON=manifest["id"], CONFIG_JSON=manifest.get("config", {}),
        TEMPLATE_CSS_JSON=(COMPAT / "theme-template-v1.css").read_text("utf-8-sig"),
        CSS_JSON=read(manifest["entryPoints"]["css"]), HAS_SCRIPT=True,
        COMPATIBILITY_PROFILE_JSON=json.loads((COMPAT / "compatibility-profile-v3.json").read_text()),
        ASSETS_JSON=assets, ALLOW_PET_OVERLAY=False, FINGERPRINT_JSON="menu-probe",
    )
    for key, value in values.items():
        runtime = runtime.replace(f"__TESSALUME_PAYLOAD_{key}__", json.dumps(value))
    return runtime.replace("__TESSALUME_PAYLOAD_SCRIPT_BODY__", read(manifest["entryPoints"]["script"]))


def probe(browser, runtime, folder):
    page = browser.new_page()
    page.set_content("""
      <html data-theme="dark"><style>
      main,.thread-scroll-container {height:95vh;overflow:auto}
      .bottom-0 {position:sticky;bottom:0} [data-composer-surface-variant] {height:80px}
      [role=menu] {position:fixed;bottom:100px}
      </style><body><main data-app-shell-main-surface="default">
      <div class="thread-scroll-container"><div class="thread-content-max-width" id="history-fixture"></div>
      <div class="sticky bottom-0"><div data-composer-surface-variant="main">
      <button id="picker"><span class="ModelPickerTriggerContent-test"><span class="_labelXs_test">Model</span></span></button>
      </div></div></div></main></body></html>""")
    page.evaluate("""document.getElementById('history-fixture').innerHTML =
      '<div data-content-search-unit-key="msg_1"><div data-markdown-text-style="assistant-message"><p>Message <span>Test</span></p><pre>Tool output</pre></div></div>'.repeat(1000)""")
    page.evaluate(payload(runtime, folder))
    page.wait_for_selector("#picker.tessalume-model-button.tessalume-label-button", timeout=3000)
    # Let initial image decoding settle before measuring repeated menu opens.
    page.wait_for_timeout(600)
    times = page.evaluate("""async () => {
      const picker = document.querySelector('#picker');
      const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
      const times = [];
      let start;
      picker.onpointerdown = () => {
        start = performance.now();
        picker.setAttribute('aria-expanded', 'true');
        const menu = document.createElement('div');
        menu.setAttribute('role', 'menu');
        document.body.append(menu);
        for (let i = 0; i < 14; ++i) {
          const option = document.createElement('button');
          option.textContent = 'Option ' + i;
          menu.append(option);
          getComputedStyle(option).animationName;
          void option.offsetHeight;
        }
        menu.firstChild.focus();
      };
      for (let i = 0; i < 3; ++i) {
        await frame();
        picker.dispatchEvent(new PointerEvent('pointerdown', {bubbles:true}));
        await frame(); await frame();
        if (picker.getAttribute('aria-expanded') !== 'true') throw Error('Menu failed');
        times.push(Math.round(performance.now() - start));
        document.querySelector('[role=menu]').remove();
        picker.setAttribute('aria-expanded', 'false');
      }
      return times;
    }""")
    styles = page.locator('style[id^="tessalume-"]').all_text_contents()
    assert styles and not any(":has(.composer-surface-chrome)" in css or
                              'button:has([class*="_labelXs_"])' in css for css in styles), folder
    print(folder.name, times, "ms", sum(css.count(":has(") for css in styles), "relational selectors")
    page.evaluate("window.__TESSALUME_RUNTIME__.dispose()")
    assert not page.locator(".tessalume-model-button").count()
    page.close()


if __name__ == "__main__":
    with TemporaryDirectory() as tmp, sync_playwright() as pw:
        bundle = Path(tmp) / "runtime.js"
        run(["pwsh", "-File", ROOT / "tools/Build-CompatibilityRuntime.ps1",
             "-Destination", bundle], check=True)
        browser = pw.chromium.launch(channel="msedge")
        folders = sorted((ROOT / "optimized-themes").glob("*/manifest.json"))
        if not folders:
            raise SystemExit("Build the theme packages first.")
        for path in folders:
            probe(browser, bundle.read_text("utf-8-sig"), path.parent)
        browser.close()
