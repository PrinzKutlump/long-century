#!/usr/bin/env python3
"""Convert a batch of image sources into verified WebP assets and manifest rows."""
import argparse
import hashlib
import io
import json
from pathlib import Path

from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parents[1]
FIELDS = {
    "original": (),
    "CC0": ("source_url", "author", "retrieved"),
    "PD": ("source_url", "author", "retrieved"),
    "AI": ("tool", "prompt", "created", "reviewed_by"),
}


def encode(source, size, masks):
    with Image.open(source) as original:
        if original.format not in {"PNG", "JPEG"}:
            raise ValueError(f"{source.name}: expected PNG or JPEG")
        image = ImageOps.exif_transpose(original).convert("RGBA")
    if image.width * size[1] != image.height * size[0]:
        raise ValueError(f"{source.name}: wrong aspect ratio ({image.width}x{image.height})")
    if masks:
        with Image.open(masks / f"{source.stem}.png") as mask:
            if mask.size != image.size:
                raise ValueError(f"{source.name}: cut-out mask size must match the oriented image")
            image.putalpha(mask.convert("L"))
    resized = image.resize(size, Image.Resampling.LANCZOS)
    payload = io.BytesIO()
    # Copy only pixels so no source metadata is propagated by Pillow.
    Image.frombytes("RGBA", size, resized.tobytes()).save(payload, "WEBP", quality=90)
    return payload.getvalue()


def prepare(inputs, output, size, metadata, masks):
    output = output.resolve()
    if not any(output.is_relative_to(ROOT / folder) for folder in ("assets", "public/assets")):
        raise ValueError("output must be under assets/ or public/assets/")
    if min(size) <= 0:
        raise ValueError("width and height must be positive")
    manifest_path = ROOT / "docs/assets.json"
    original_manifest = manifest_path.read_text(encoding="utf-8")
    manifest = json.loads(original_manifest)
    provenance = json.loads(metadata.read_text(encoding="utf-8"))
    existing = {item["path"] for item in manifest["items"]}
    sources = sorted(path for path in inputs.iterdir()
                     if path.is_file() and path.suffix.lower() in {".png", ".jpg", ".jpeg"})
    if not sources:
        raise ValueError("no PNG or JPEG sources found")
    batch = []
    for source in sources:
        target = output / (source.stem + ".webp")
        name = target.relative_to(ROOT).as_posix()
        if target.exists() or name in existing:
            raise ValueError(f"{name}: output already exists")
        row = provenance.get(source.name)
        license_name = row.get("license") if isinstance(row, dict) else None
        if license_name not in FIELDS or license_name not in manifest["allowed"]:
            raise ValueError(f"{source.name}: provide an allowed image licence in the metadata file")
        if not all(isinstance(row.get(key), str) and row[key].strip()
                   for key in ("kind", *FIELDS[license_name])):
            raise ValueError(f"{source.name}: incomplete asset provenance")
        data = encode(source, size, masks)
        row = {**row, "path": name, "sha256": hashlib.sha256(data).hexdigest()}
        batch.append((target, data, row))
        existing.add(name)
    tracked_bytes = sum((ROOT / item["path"]).stat().st_size for item in manifest["items"]
                        if item["path"].startswith(("assets/", "public/assets/")))
    if tracked_bytes + sum(len(data) for _, data, _ in batch) > manifest["budget_kb"] * 1024:
        raise ValueError("batch would exceed the asset manifest budget")
    output.mkdir(parents=True, exist_ok=True)
    manifest["items"].extend(row for _, _, row in batch)
    temporary = manifest_path.with_suffix(".json.tmp")
    written = []
    try:
        stream = temporary.open("x", encoding="utf-8")
        try:
            with stream:
                if manifest_path.read_text(encoding="utf-8") != original_manifest:
                    raise ValueError("the manifest changed during preparation; rerun the batch")
                for target, data, _ in batch:
                    with target.open("xb") as asset:
                        written.append(target)
                        asset.write(data)
                stream.write(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
            temporary.replace(manifest_path)
        except BaseException:
            for target in written:
                target.unlink(missing_ok=True)
            temporary.unlink(missing_ok=True)
            raise
    except FileExistsError:
        raise ValueError("an asset or manifest update is already in progress") from None
    return len(batch)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("inputs", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--size", type=int, nargs=2, required=True, metavar=("WIDTH", "HEIGHT"))
    parser.add_argument("--metadata", type=Path, required=True, help="JSON keyed by source filename")
    parser.add_argument("--masks", type=Path, help="optional same-size grayscale PNG masks named by source stem")
    args = parser.parse_args()
    try:
        total = prepare(args.inputs, args.output, tuple(args.size), args.metadata, args.masks)
    except (OSError, ValueError) as exc:
        parser.exit(1, f"img_prep: {exc}\n")
    print(f"Prepared {total} WebP asset(s)")


if __name__ == "__main__":
    main()
