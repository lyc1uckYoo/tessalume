"""Run template regression tests in temporary folders, without a live Codex session."""
import hashlib
import json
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
                     "--id", "probe.theme", "--name", "测试", "--namespace", "probe",
                     "--author", "QA"]
        subprocess.run(self.args, capture_output=True, check=True)

    def test_scaffold_refuses_overwrite_and_rejects_draft(self):
        script = self.theme / "theme.js"
        script.write_text(script.read_text(encoding="utf8") + "\n// preserved", encoding="utf8")
        self.assertNotEqual(subprocess.run(self.args, capture_output=True).returncode, 0)
        self.assertTrue(script.read_text(encoding="utf8").endswith("// preserved"))
        errors = contract.validate_theme(self.root, self.theme, None, False)
        self.assertTrue(any("draft-composer-edge" in e for e in errors))
        self.assertTrue(any("data-theme-draft" in e for e in errors))

    def test_defaults_and_legacy_exceptions(self):
        self.assertEqual(contract.check_standard_defaults(self.theme), [])
        path = self.theme / "artwork-defaults.json"
        doc = json.loads(path.read_text(encoding="utf8"))
        doc["slots"]["sidebar"]["light"]["placement"]["size"]["width"] = "contain"
        doc["slots"]["chat"]["dark"]["effects"]["gradientVeil"]["strength"] = 74
        path.write_text(json.dumps(doc), encoding="utf8")
        self.assertEqual(len(contract.check_standard_defaults(self.theme)), 2)
        self.assertEqual(contract.validate_artwork_defaults({"id": "probe.theme", "assets":
            json.loads((self.theme / "manifest.json").read_text(encoding="utf8"))["assets"]},
            doc, "legacy"), [])

    def test_navigation_foreground(self):
        css = self.theme / "skin.css"
        def violations():
            return [e for e in contract.validate_theme(self.root, self.theme, None, False)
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
