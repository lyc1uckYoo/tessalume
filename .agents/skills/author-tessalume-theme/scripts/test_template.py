"""Run template regression tests in temporary folders, without a live Codex session."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

import validate_theme_contract as contract


SCRIPTS = Path(__file__).resolve().parent


class TemplateTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        self.theme = self.root / "themes" / "probe"
        self.args = [sys.executable, str(SCRIPTS / "scaffold_theme.py"),
                     "--repo-root", str(self.root), "--directory", "probe",
                     "--id", "probe.theme", "--name", "测试", "--namespace", "probe"]
        subprocess.run(self.args, capture_output=True, check=True)

    def test_scaffold_refuses_overwrite_and_rejects_draft(self):
        script = self.theme / "theme.js"
        script.write_text(script.read_text(encoding="utf8") + "\n// preserved", encoding="utf8")
        self.assertNotEqual(subprocess.run(self.args, capture_output=True).returncode, 0)
        self.assertTrue(script.read_text(encoding="utf8").endswith("// preserved"))
        errors = contract.validate_theme(self.root, self.theme, False)
        self.assertTrue(any("draft-composer-edge" in e for e in errors))
        self.assertTrue(any("data-theme-draft" in e for e in errors))

    def split_fixture(self):
        args = self.args.copy()
        args[args.index("--directory") + 1] = "split"
        subprocess.run([*args, "--split-cards"], capture_output=True, check=True)
        return self.theme.with_name("split")

    def test_portrait_modes_keep_one_layout(self):
        split = self.split_fixture()
        for path, separate in ((self.theme, False), (split, True)):
            manifest = json.loads((path / "manifest.json").read_text(encoding="utf8"))
            expected = set(contract.BASE_ASSETS)
            if separate:
                expected.update(key + "-dark" for key in contract.CARD_ASSETS.values())
            self.assertEqual(set(manifest["assets"]), expected)
            self.assertEqual((path / "theme.js").read_bytes(), (self.theme / "theme.js").read_bytes())
            issues = contract.validate_theme(self.root, path, False)
            self.assertTrue(any("draft-title-emblem" in issue for issue in issues))
            self.assertFalse([e for e in issues if "unresolved starter draft" not in e])
            if separate:
                doc = json.loads((path / "artwork-defaults.json").read_text(encoding="utf8"))
                for region, key in contract.CARD_ASSETS.items():
                    doc["slots"][region] = {
                        mode: dict(slot, asset=key + ("-dark" if mode == "dark" else ""), customPlacement=True)
                        for mode, slot in doc["slots"]["hero"].items()}
                self.assertEqual(contract.validate_artwork_defaults(manifest, doc, "split"), [])
                doc["slots"]["taskLeft"]["dark"]["asset"] = contract.CARD_ASSETS["taskLeft"]
                self.assertTrue(contract.validate_artwork_defaults(manifest, doc, "split"))

    def test_preview_paths(self):
        path = self.theme / "manifest.json"
        manifest = json.loads(path.read_text(encoding="utf8"))
        manifest["previews"] = {"light": "missing.png", "dark": "../outside.png"}
        (self.theme.parent / "outside.png").touch()
        path.write_text(json.dumps(manifest), encoding="utf8")
        errors = contract.validate_theme(self.root, self.theme, False)
        self.assertEqual(sum("preview" in e for e in errors), 2)

    @unittest.skipUnless(os.environ.get("TESSALUME_TEST_BROWSER"), "optional browser rendering")
    def test_starter_computed_styles(self):
        from playwright.sync_api import sync_playwright
        from preview_theme import SHELL, TASK, METRICS
        with sync_playwright() as pw:
            browser = pw.chromium.launch(channel=os.environ["TESSALUME_TEST_BROWSER"], headless=True)
            tab = browser.new_page()
            for path, separate in ((self.theme, False), (self.split_fixture(), True)):
                tab.set_content(SHELL + TASK.replace("NS-", "probe-"))
                tab.add_style_tag(content=(path / "skin.css").read_text(encoding="utf8"))
                tab.evaluate("""() => {
                    const html=document.documentElement;
                    html.className='probe-theme';
                    const title=document.querySelector('.truncate');
                    title.classList.add('probe-task-title');
                    title.dataset.tessalumeSurface='task-title';
                    const root=document.createElement('div');
                    root.id='tessalume-theme-root';
                    document.body.append(root);
                    for(const part of ['left','primary','secondary']){
                      const key=part==='left'?'task-left':'task-right-'+part;
                      for (const suffix of ['','-dark'])
                        html.style.setProperty('--tessalume-asset-'+key+suffix,
                          'url("data:image/svg+xml,'+key+suffix+'")');
                      const card=document.createElement('aside');
                      card.className='probe-task-card probe-task-card-'+part;
                      card.dataset.themeRole=part==='left'?'task-left':'task-right';
                      if(part!=='left')card.dataset.themePriority=part;
                      card.innerHTML='<i data-theme-part="task-card-art"></i>';
                      root.append(card);
                    }
                }""")
                for dark in (False, True):
                    tab.evaluate("v=>document.documentElement.classList.toggle('electron-dark',v)", dark)
                    data = tab.evaluate(METRICS)
                    self.assertEqual(len(data["portraits"]), len(contract.CARD_ASSETS))
                    for card in data["portraits"]:
                        suffix = "-dark" if dark and separate else ""
                        self.assertEqual(card["selected"], [card["key"] + suffix])
                    self.assertNotEqual(data["titleMarks"][0], "none")
                    self.assertNotIn("none", data["title"]["border"])
                    self.assertTrue(data["controls"])
                    for button in data["controls"]:
                        if "%" in button["name"]:
                            self.assertNotEqual(button["outer"]["shadow"], "none")
                        else:
                            self.assertNotIn("none", button["outer"]["border"])
                            self.assertNotEqual(button["outer"]["radius"], "0px")
                        if button["label"]:
                            self.assertIn("none", button["label"]["border"])
                    action = tab.locator("._footer_fixture button").last
                    action.evaluate("e=>e.ariaLabel='停止'")
                    action.hover()
                    self.assertEqual(action.evaluate("e=>getComputedStyle(e).color"),
                                     data["controls"][-1]["outer"]["color"])
                    action.evaluate("e=>e.ariaLabel='发送'")
            browser.close()

    def test_defaults_and_legacy_exceptions(self):
        self.assertEqual(contract.check_standard_defaults(self.theme), [])
        path = self.theme / "artwork-defaults.json"
        doc = json.loads(path.read_text(encoding="utf8"))
        doc["slots"]["sidebar"]["light"]["placement"]["size"]["width"] = "contain"
        doc["slots"]["chat"]["dark"]["effects"]["gradientVeil"]["strength"] = 74
        path.write_text(json.dumps(doc), encoding="utf8")
        self.assertEqual(len(contract.check_standard_defaults(self.theme)), 2)
        for mode, position in zip(contract.ARTWORK_MODES, ("left", "right")):
            doc["slots"]["chat"][mode]["placement"]["position"]["x"] = position
        path.write_text(json.dumps(doc), encoding="utf8")
        self.assertEqual(len(contract.check_standard_defaults(self.theme)), 2)
        self.assertEqual(contract.validate_artwork_defaults({"id": "probe.theme", "assets":
            json.loads((self.theme / "manifest.json").read_text(encoding="utf8"))["assets"]},
            doc, "legacy"), [])

    def test_optional_card_crop_and_unversioned_manifest(self):
        manifest = json.loads((self.theme / "manifest.json").read_text(encoding="utf8"))
        self.assertFalse({"author", "version"} & manifest.keys())
        defaults = json.loads((self.theme / "artwork-defaults.json").read_text(encoding="utf8"))
        defaults["slots"]["taskLeft"] = {
            mode: dict(slot, asset="task-left", customPlacement=True)
            for mode, slot in defaults["slots"]["hero"].items()
        }
        self.assertEqual(contract.validate_artwork_defaults(manifest, defaults, "probe"), [])
        defaults["slots"]["taskLeft"]["dark"]["asset"] = "missing"
        self.assertTrue(contract.validate_artwork_defaults(manifest, defaults, "probe"))

    def test_navigation_foreground(self):
        css = self.theme / "skin.css"
        def violations():
            return [e for e in contract.validate_theme(self.root, self.theme, False)
                    if "foreground veil" in e]
        self.assertFalse(violations())
        with css.open("a", encoding="utf8") as stream:
            stream.write("aside.app-shell-left-panel::before{inset:0;background:linear-gradient(red,transparent)}")
        self.assertTrue(violations())

    def test_portable_rejects_stale_files_and_missing_binary_payload(self):
        out = self.root / "dist" / "portable-win-x64"
        out.mkdir(parents=True)
        cache = self.root / "optimized-themes"
        package = cache / self.theme.name
        package.mkdir(parents=True)
        (cache / ".optimizer-cache.json").write_text("{}")
        manifest = {"assets": {}, "previews": {}, "entryPoints": {"css": "skin.css"}}
        data = json.dumps(manifest).encode()
        (package / "manifest.json").write_bytes(data)
        source = (self.theme / "skin.css").read_bytes()
        (package / "skin.css").write_bytes(source)

        def publish(payload):
            (out / "Tessalume.exe").write_bytes(payload)
            (out / "SHA256SUMS.txt").write_text(hashlib.sha256(payload).hexdigest() + " *Tessalume.exe")

        def check():
            contract.verify_portable(self.root, self.theme, manifest)

        publish(data)
        with self.assertRaisesRegex(ValueError, "missing embedded"):
            check()
        publish(data + source)
        check()
        (package / "skin.css").write_text("stale")
        with self.assertRaisesRegex(ValueError, "stale file"):
            check()
        (out / "Tessalume.exe").unlink()
        (package / "skin.css").write_bytes(source)
        with self.assertRaises(FileNotFoundError):
            check()


if __name__ == "__main__":
    unittest.main()
