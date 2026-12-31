"""Promote saved developer artwork edits before replacing the portable build."""
import json
import sys
from copy import deepcopy
from decimal import Decimal
from pathlib import Path

CARDS = {"taskLeft": "task-left", "memory": "memory",
         "taskRightPrimary": "task-right-primary", "taskRightSecondary": "task-right-secondary"}
EFFECTS = {"Brightness", "Contrast", "Saturation", "Opacity", "Grayscale", "Blur",
           "BlendMode", "GradientVeil", "ReadabilityVeil", "Vignette"}


def camel(key):
    return key[0].lower() + key[1:]


def token(item, axis):
    unit = item.get("Kind", item.get("Unit"))
    if unit in ("Percent", "Pixels"):
        value = format(Decimal(str(item["Value"] or 0)), "f")
        return value + ("%" if unit == "Percent" else "px")
    return {"Auto": "auto", "Center": "center", "Start": "left" if axis == "X" else "top",
            "End": "right" if axis == "X" else "bottom"}[unit]


def placement(spec):
    geometry = spec["Geometry"]
    mode = spec["SizeMode"]
    size = ({"width": token(spec["Width"], "X"), "height": token(spec["Height"], "Y")}
            if mode == "Explicit" else {"width": {"Cover": "cover", "Contain": "contain"}[mode], "height": "auto"})
    return dict(size=size, position={a.lower(): token(spec["Position" + a], a) for a in "XY"},
                scale=geometry["Scale"], origin={a.lower(): token(geometry["Origin" + a], a) for a in "XY"},
                mirrorX=geometry["MirrorX"], mirrorY=geometry["MirrorY"])


def card_modes(region, assets):
    pair = {}
    for mode in ("light", "dark"):
        asset = CARDS[region]
        if region == "memory" or (mode == "dark" and asset + "-dark" in assets):
            asset += "-" + mode
        pair[mode] = dict(asset=asset,
                          placement=dict(size=dict(width="cover", height="auto"), position=dict(x="center", y="center"),
                                         scale=1, origin=dict(x="50%", y="50%"), mirrorX=False, mirrorY=False),
                          effects=dict(brightness=100, contrast=100, saturation=100, opacity=100, grayscale=0,
                                       hueRotate=0, blur=0, blendMode="normal", overlay=dict(color="#000000", opacity=0),
                                       gradientVeil=dict(enabled=False, strength=0, layers=[]), vignette=0,
                                       readabilityVeil=dict(enabled=False, color="#000000", opacity=0,
                                                            directionDeg=90, rangeStart=0, rangeEnd=100)))
    return pair


# Normalize nested veil keys saved by System.Text.Json.
def normalize(obj):
    if isinstance(obj, list):
        return [normalize(item) for item in obj]
    if isinstance(obj, dict):
        return {camel(key): normalize(value) for key, value in obj.items()}
    return obj


def merge(doc, delta, assets):
    for key, value in (delta.get("Display") or {}).items():
        if key in ("MotionIntensity", "TextScale", "Density") and value is not None:
            doc.setdefault("display", {})[camel(key)] = value
    for mode in ("Light", "Dark"):
        for name, changes in (delta.get(mode) or {}).items():
            if not changes or name == "IsEmpty":
                continue
            region = camel(name)
            if region in CARDS and region not in doc["slots"]:
                doc["slots"][region] = card_modes(region, assets)
            slot = doc["slots"][region][mode.lower()]
            if changes.get("CompositionMode") == "Legacy":
                raise ValueError(f"{doc['themeId']} {name}: save the legacy crop in the artwork editor first")
            if changes.get("Placement"):
                slot["placement"] = placement(changes["Placement"])
                if region in CARDS:
                    slot["customPlacement"] = True
            if changes.get("MotionEnabled") is False:
                slot["motionEnabled"] = False
            effects = slot["effects"]
            for key, value in changes.items():
                if value is None:
                    continue
                if key in EFFECTS:
                    effects[camel(key)] = normalize(value)
                elif key in ("OverlayOpacity", "OverlayColor"):
                    effects["overlay"][key[7:].lower()] = value
                elif key in ("HueRotation", "LegacyGradientStrength", "LegacyReadabilityProtection"):
                    effects[{"HueRotation": "hueRotate", "LegacyGradientStrength": "gradientStrength",
                             "LegacyReadabilityProtection": "readabilityProtection"}[key]] = value


def read(path):
    return json.loads(path.read_text("utf-8-sig"))


def sync(themes, settings):
    overrides = read(settings).get("ThemeVisualOverrides") or {}
    pending = {}
    if not overrides:
        return 0
    for path in themes.glob("*/artwork-defaults.json"):
        doc = read(path)
        delta = overrides.get(doc["themeId"])
        if not delta:
            continue
        before = deepcopy(doc)
        merge(doc, delta, read(path.with_name("manifest.json"))["assets"])
        if doc != before:
            pending[path] = json.dumps(doc, indent=2, ensure_ascii=False, allow_nan=False) + "\n"
    for path, data in pending.items():
        temp = path.with_suffix(".json.tmp")
        temp.write_bytes(data.encode("utf-8"))
        temp.replace(path)
        print("Saved artwork defaults:", path.parent.name)
    return len(pending)


if __name__ == "__main__":
    sync(Path(sys.argv[1]), Path(sys.argv[2]))
