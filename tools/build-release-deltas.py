"""Build verified direct patches for recent clients, preserving the v1 manifest."""
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
EXE = "Tessalume.exe"
MANIFEST = "Tessalume.update.json"
TOOL = ROOT / "tools/Tessalume.UpdatePack"


def digest(path):
    with path.open("rb") as file:
        return hashlib.file_digest(file, "sha256").hexdigest()


def build(target, version, bases):
    output = target.parent
    target_hash = digest(target)
    entries = []
    checksums = {EXE: target_hash}
    subprocess.run(["dotnet", "build", str(TOOL), "-c", "Release"], check=True)
    with tempfile.TemporaryDirectory() as directory:
        for tag, path, expected in bases:
            if digest(path) != expected:
                raise ValueError(f"Invalid official EXE for {tag}")
            temp = Path(directory) / tag
            subprocess.run(["dotnet", str(TOOL / "bin/Release/net8.0/Tessalume.UpdatePack.dll"),
                            str(path), tag, str(target), version, str(temp)], check=True)
            if not (temp / MANIFEST).exists():
                # The generator skips patches that save less than 15%.
                continue
            data = json.loads((temp / MANIFEST).read_text("utf-8"))
            entry, = data["deltas"]
            name = f"Tessalume-{tag.lstrip('v')}-to-{version}.delta"
            patch = temp / name
            if (data["schemaVersion"] != 1 or data["targetVersion"] != version
                    or data["targetFileName"] != EXE or data["targetSha256"] != target_hash
                    or data["targetSize"] != target.stat().st_size
                    or entry["fromVersion"] != tag.lstrip("v") or entry["fromSha256"] != expected
                    or entry["algorithm"] != "octodiff-v1" or entry["assetName"] != name
                    or not 0 < entry["assetSize"] == patch.stat().st_size < target.stat().st_size * .85
                    or entry["assetSha256"] != digest(patch)):
                raise ValueError(f"Invalid patch for {tag}")
            shutil.copyfile(patch, output / name)
            entries.append(entry)
            checksums[name] = entry["assetSha256"]
    if not entries:
        raise ValueError("No useful verified delta produced")
    data["deltas"] = entries
    manifest = output / MANIFEST
    manifest.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    checksums[MANIFEST] = digest(manifest)
    for name, expected in checksums.items():
        if digest(output / name) != expected:
            raise ValueError(f"Output changed: {name}")
    (output / "SHA256SUMS.txt").write_text(
        "".join(f"{value} *{name}\n" for name, value in checksums.items()), encoding="utf-8")


def download_bases(tags, directory):
    for tag in tags:
        folder = directory / tag
        subprocess.run(["gh", "release", "download", tag, "-p", EXE, "-p", "SHA256SUMS.txt",
                        "-D", str(folder)], check=True)
        expected, = re.findall(r"(?mi)^([a-f0-9]{64})[ \t]+\*?Tessalume\.exe$",
                               (folder / "SHA256SUMS.txt").read_text("utf-8-sig"))
        yield tag, folder / EXE, expected.lower()


if __name__ == "__main__":
    version = sys.argv[1].removeprefix("v")
    releases = json.loads(subprocess.check_output([
        "gh", "release", "list", "--limit", "100", "--exclude-drafts",
        "--exclude-pre-releases", "--json", "tagName"]))
    versions = [r["tagName"] for r in releases if re.fullmatch(r"v\d+\.\d+\.\d+", r["tagName"])]

    def number(tag):
        return tuple(map(int, tag.removeprefix("v").split(".")))

    # Older clients only understand a single hop. Cover the three previous releases.
    previous = sorted((v for v in versions if number(v) < number(version)), key=number, reverse=True)[:3]
    if previous:
        with tempfile.TemporaryDirectory() as tmp:
            build(ROOT / "dist/portable-win-x64" / EXE, version, download_bases(previous, Path(tmp)))
