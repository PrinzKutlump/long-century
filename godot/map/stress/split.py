"""Throwaway: split the 184 baked provinces into N smaller ones (Voronoi inside each)."""
import json, sys
import numpy as np
from PIL import Image
from scipy.spatial import cKDTree

base, out, target = sys.argv[1], sys.argv[2], int(sys.argv[3])
img = np.array(Image.open(f"{base}/province_ids.png").convert("RGB"))
meta = json.load(open(f"{base}/province_index.json"))
ids = img[..., 0].astype(np.int32) + img[..., 1].astype(np.int32) * 256
h, w = ids.shape
rng = np.random.default_rng(7)
counts = np.bincount(ids.ravel(), minlength=len(meta["provinces"]) + 1)
land = counts[1:].astype(float)
# Denser where provinces are already small (Europe), like real province maps: seeds ~ area^0.6.
share = land ** 0.6
seeds_per = np.maximum(1, np.round(share / share.sum() * target)).astype(int)
new = np.zeros_like(ids)
records = []
for old in range(1, len(meta["provinces"]) + 1):
    ys, xs = np.nonzero(ids == old)
    if len(xs) == 0:
        continue
    k = min(seeds_per[old - 1], len(xs))
    pick = rng.choice(len(xs), k, replace=False)
    pts = np.stack([xs, ys], 1)
    _, owner_of = cKDTree(pts[pick]).query(pts)
    for s in range(k):
        mask = owner_of == s
        pid = len(records) + 1
        new[ys[mask], xs[mask]] = pid
        cx, cy = pts[mask].mean(0)
        sub = pts[mask]
        c = sub[np.argmin(((sub - [cx, cy]) ** 2).sum(1))]
        records.append({"tag": f"P{pid}", "owner": meta["provinces"][old - 1]["owner"], "centre": [int(c[0]), int(c[1])], "px": int(mask.sum())})
rgb = np.zeros((h, w, 3), np.uint8)
rgb[..., 0] = new & 255
rgb[..., 1] = new >> 8
import os, shutil
os.makedirs(out, exist_ok=True)
Image.fromarray(rgb).save(f"{out}/province_ids.png")
shutil.copy(f"{base}/province_ids.png.import", out) if os.path.exists(f"{base}/province_ids.png.import") else None
json.dump({"provinces": records, "palette": meta["palette"]}, open(f"{out}/province_index.json", "w"))
px = np.array([r["px"] for r in records])
print(f"{len(records)} provinces; size px median {int(np.median(px))}, smallest {px.min()}, 5th pct {int(np.percentile(px,5))}")
