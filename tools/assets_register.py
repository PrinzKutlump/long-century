#!/usr/bin/env python3
"""Turn rendered PNGs into game assets: python3 tools/assets_register.py <png folder>.
Each PNG must already be named <type>_<name>_<era>.png (BLN6 #660). Writes a lossless-ish WebP into
public/assets/<folder>/ and adds or updates its row in docs/assets.json, then run tools/assets_check.py."""
import hashlib, json, os, sys
from PIL import Image
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FOLDER_OF = {"ship": "ships", "unit": "units", "bld": "buildings", "icon": "icons", "flag": "flags", "terrain": "terrain"}
man_path = os.path.join(ROOT, "docs", "assets.json")
man = json.load(open(man_path, encoding="utf-8"))
for name in sorted(os.listdir(sys.argv[1])):
    stem, ext = os.path.splitext(name)
    kind = stem.split("_")[0]
    if ext != ".png" or kind not in FOLDER_OF:
        print("skip", name); continue
    rel = f"public/assets/{FOLDER_OF[kind]}/{stem}.webp"
    os.makedirs(os.path.join(ROOT, os.path.dirname(rel)), exist_ok=True)
    Image.open(os.path.join(sys.argv[1], name)).convert("RGBA").save(os.path.join(ROOT, rel), "WEBP", quality=90)
    data = open(os.path.join(ROOT, rel), "rb").read()
    row = {"path": rel, "kind": kind, "license": "original", "tool": "Blender", "sha256": hashlib.sha256(data).hexdigest()}
    old = next((i for i, r in enumerate(man["items"]) if r["path"] == rel), len(man["items"]))
    man["items"][old:old + 1] = [row]
    print(rel, len(data), "bytes")
json.dump(man, open(man_path, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
open(man_path, "a").write("\n")
