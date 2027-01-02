"""Publish only stable updater assets from GitHub Releases."""
import json
import re
import subprocess
from pathlib import Path


def api(path):
    return json.loads(subprocess.check_output(["gh", "api", "repos/{owner}/{repo}/" + path]))


def release(data, required):
    if data["draft"] or data["prerelease"]:
        raise ValueError("Expected a stable release")
    assets = []
    for item in data["assets"]:
        name = item["name"]
        if name != required and not (required == "Tessalume.exe" and
                                     (name == "Tessalume.update.json" or name.endswith(".delta"))):
            continue
        if item["size"] <= 0 or not re.fullmatch(r"sha256:[0-9a-f]{64}", item["digest"] or ""):
            raise ValueError(f"Missing size or digest for {name}")
        assets.append({key: item[key] for key in ("name", "size", "digest", "browser_download_url")})
    if not any(item["name"] == required for item in assets):
        raise ValueError(f"Missing {required}")
    return {**{key: data[key] for key in ("tag_name", "html_url", "body")}, "assets": assets}


tags = json.loads(subprocess.check_output([
    "gh", "release", "list", "--exclude-drafts", "--exclude-pre-releases",
    "--limit", "1000", "--json", "tagName"]))
compat = max((t["tagName"] for t in tags if re.fullmatch(r"compat-v\d+\.\d+\.\d+", t["tagName"])),
             key=lambda tag: tuple(map(int, tag.removeprefix("compat-v").split("."))))
feed = {
    "schemaVersion": 1,
    "application": release(api("releases/latest"), "Tessalume.exe"),
    "compatibility": release(api("releases/tags/" + compat), "Tessalume-Compatibility.zip"),
}
# Retain only updater metadata. Historical EXEs and patches stay on Releases.
history = []
for item in api("releases?per_page=100"):
    tag = item["tag_name"]
    if (item["draft"] or item["prerelease"] or tag == feed["application"]["tag_name"]
            or not re.fullmatch(r"v\d+\.\d+\.\d+", tag)
            or not any(a["name"].endswith(".delta") for a in item["assets"])):
        continue
    try:
        previous = release(item, "Tessalume.exe")
    except ValueError as exc:
        print(f"Skipping incomplete history {tag}: {exc}")
        continue
    previous.pop("body")
    history.append(previous)
feed["history"] = history
Path("version.json").write_text(json.dumps(feed, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")
