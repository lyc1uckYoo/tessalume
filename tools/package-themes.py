"""Create deterministic standalone packages and a small offline download index."""
import base64
import hashlib
import io
from PIL import Image
import json
import re
import sys
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED


def build(root: Path, output: Path, starters: set[str]):
    output.mkdir(parents=True, exist_ok=True)
    entries = []
    ids = set()
    for manifest in sorted(root.glob("*/manifest.json")):
        doc = json.loads(manifest.read_text("utf-8-sig"))
        key = doc["id"]
        if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9._-]*", key) or key.lower() in ids:
            raise ValueError(f"Invalid or duplicate theme id: {key}")
        ids.add(key.lower())
        if manifest.parent.name in starters:
            entries.append(dict(Id=key, Name=doc["name"], Size=0, Sha256=""))
            continue
        path = output / f"theme-{key}.zip"
        files = {"manifest.json"}
        for section in ("entryPoints", "assets", "previews"):
            files.update(v for v in doc.get(section, {}).values() if isinstance(v, str))
        with ZipFile(path, "w") as archive:
            for relative in sorted(files):
                source = (manifest.parent / relative).resolve()
                name = source.relative_to(manifest.parent.resolve()).as_posix()
                info = ZipInfo(name)
                data = source.read_bytes()
                if source.suffix in {".css", ".js", ".json"}:
                    data = data.replace(b"\r\n", b"\n")
                    info.compress_type = ZIP_DEFLATED
                archive.writestr(info, data)
        thumbnail = ""
        preview = doc.get("previews", {}).get("light")
        if preview:
            with Image.open(manifest.parent / preview) as image:
                image.thumbnail((240, 120))
                buffer = io.BytesIO()
                image.convert("RGB").save(buffer, "JPEG", quality=90)
                thumbnail = base64.b64encode(buffer.getvalue()).decode("ascii")
        entries.append(dict(Id=key, Name=doc["name"], Thumbnail=thumbnail, Size=path.stat().st_size,
                            Sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
    (output / "catalog.json").write_text(json.dumps(entries, ensure_ascii=False), "utf-8")
    print(f"Indexed {len(entries)} themes")


if __name__ == "__main__":
    build(Path(sys.argv[1]), Path(sys.argv[2]), set(sys.argv[3:]))
