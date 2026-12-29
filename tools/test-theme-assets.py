"""Regression checks for mixed formats, literal references and original-image builds."""
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

from PIL import Image


class ThemeAssetTests(unittest.TestCase):
    def test_mixed_formats(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            source = root / "themes" / "fixture"
            source.mkdir(parents=True)
            output = root / "output" / "fixture"
            assets = ["banner.PNG", "pair.png", "pair.webp", "direct.png", "preview-card.jpg"]
            for name in [*assets, "preview.jpg"]:
                Image.new("RGB", (16, 16), "navy").save(source / name)
            (source / "skin.css").write_text("section{background:url(direct.png)}")
            manifest = {
                "name": "banner.PNG and pair.png",
                "assets": dict(enumerate(assets)),
                "entryPoints": {"css": "skin.css"},
                "previews": {"light": "preview.jpg"},
            }
            (source / "manifest.json").write_text(json.dumps(manifest))
            command = [sys.executable, Path(__file__).with_name("optimize-theme-assets.py"),
                       source.parent, "--output", output.parent]
            for _ in range(2):
                subprocess.run(command, check=True)
                result = json.loads((output / "manifest.json").read_text())
                self.assertEqual(result["name"], manifest["name"])
                self.assertEqual(result["assets"]["0"], "banner.webp")
                self.assertTrue((output / result["previews"]["light"]).exists())
                for name in [*assets[1:], "skin.css"]:
                    self.assertEqual((source / name).read_bytes(), (output / name).read_bytes())
            subprocess.run([*command, "--keep-originals"], check=True)
            self.assertFalse((output / "banner.webp").exists())
            for path in source.iterdir():
                if path.suffix != ".json":
                    self.assertEqual(path.read_bytes(), (output / path.name).read_bytes())


if __name__ == "__main__":
    unittest.main()
