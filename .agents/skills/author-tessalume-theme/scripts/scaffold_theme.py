#!/usr/bin/env python3
"""Create a new theme from the repository-owned canonical template."""

from __future__ import annotations

import argparse
import json
import re
import shutil
from pathlib import Path


TOKENS = {
    "__SCHEMA__": "schema",
    "__THEME_ID__": "theme_id",
    "__THEME_NAME__": "theme_name",
    "__NS__": "namespace",
}
TEXT_EXTENSIONS = {".css", ".js", ".json", ".md", ".svg", ".txt", ".yaml", ".yml"}


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--repo-root", type=Path, default=Path.cwd())
    parser.add_argument("--directory", required=True)
    parser.add_argument("--id", dest="theme_id", required=True)
    parser.add_argument("--name", dest="theme_name", required=True)
    parser.add_argument("--namespace", required=True)
    parser.add_argument("--split-cards", action="store_true",
                        help="Add independent dark artwork for the three portraits on explicit request")
    args = parser.parse_args()
    args.schema = "../../schemas/theme-manifest-v2.schema.json"

    if not re.fullmatch(r"[a-z0-9][a-z0-9._-]*", args.directory):
        parser.error("--directory must be one safe theme directory name")
    if not re.fullmatch(r"[a-z0-9][a-z0-9._-]*", args.theme_id):
        parser.error("--id must contain only lowercase letters, numbers, dots, dashes or underscores")
    if not re.fullmatch(r"[a-z][a-z0-9]*", args.namespace):
        parser.error("--namespace must be lowercase letters/numbers and start with a letter")
    skill_root = Path(__file__).resolve().parents[1]
    template = skill_root / "assets" / "theme-template"
    destination = args.repo_root.resolve() / "themes" / args.directory
    if destination.exists():
        parser.error(f"destination already exists: {destination}")

    shutil.copytree(template, destination)
    values = vars(args)
    for path in destination.rglob("*"):
        if not path.is_file() or path.suffix.lower() not in TEXT_EXTENSIONS:
            continue
        text = path.read_text(encoding="utf-8")
        for token, key in TOKENS.items():
            value = values[key]
            if path.suffix == ".json":
                value = json.dumps(value, ensure_ascii=False)[1:-1]
            text = text.replace(token, value)
        path.write_text(text, encoding="utf-8", newline="\n")

    if args.split_cards:
        manifest_path = destination / "manifest.json"
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        assets = manifest["assets"]
        css_path = destination / "skin.css"
        css = css_path.read_text(encoding="utf-8")
        marker = "  /* optional dark portraits */"
        rules = []
        for key in ("task-left", "task-right-secondary", "task-right-primary"):
            assets[key + "-dark"] = assets[key]
            token = f"--{args.namespace}-{key}-art"
            dark = f"  {token}:var(--tessalume-asset-{key}-dark);"
            rules.append(dark)
        if css.count(marker) != 1:
            parser.error("missing or repeated dark portrait insertion point")
        css = css.replace(marker, "\n".join(rules))
        manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n",
                                 encoding="utf-8", newline="\n")
        css_path.write_text(css, encoding="utf-8", newline="\n")

    print(f"Created {destination}")
    print("Template version: 1.0")
    print("Portraits: " + ("separate light/dark" if args.split_cards else "shared between modes"))
    print("Keep the card floats and clipping. Design two 3:2 memory scenes, identity, sync meter, editor trim and accessory.")
    print("Optional starting points: sidebar centered cover 1x, chat veil 50/0. Compose for the character.")
    print("Replace __DRAFT__ copy, placeholders, data-theme-draft components and example animations. Preserve three card floats.")
    print("Complete all six same-named original-asset recommendations in artwork-defaults.json.")
    print("Keep crop/effects/veils/image motion out of CSS.")
    print("Keep personal data out of the package. Follow repository rules for saved artwork adjustments.")
    print("Complete the flagship visual-coverage checklist; keep skin.css free of shared geometry.")
    if (args.repo_root.resolve() / "TESSALUME_CREATOR_WORKSPACE.md").is_file():
        print("Run geometry and contract checks, then import this theme folder in Tessalume.")
    else:
        print("Run geometry and contract checks, then the repository-root 一键构建EXE.ps1.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
