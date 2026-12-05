"""Encode the sample and record its bytes in the shared asset manifest."""
import hashlib
import json
from pathlib import Path
import sys

from PIL import Image

target = Path("public/assets/units/blender-sample.webp")
target.parent.mkdir(parents=True, exist_ok=True)
with Image.open(sys.argv[1]) as image:
    image.convert("RGBA").save(target, "WEBP", quality=90)
data = target.read_bytes()
if not 0 < len(data) < 100_000:
    raise SystemExit(f"Sample must be under 100 KB, got {len(data)} bytes")
manifest = Path("docs/assets.json")
records = json.loads(manifest.read_text())
items = records["items"]
record = {"path": target.as_posix(), "kind": "unit", "license": "original", "sha256": hashlib.sha256(data).hexdigest()}
existing = next((index for index, item in enumerate(items) if item["path"] == record["path"]), len(items))
items[existing:existing + 1] = [record]
manifest.write_text(json.dumps(records, indent=1, ensure_ascii=False) + "\n")
print(f"{target}: {len(data)} bytes")
