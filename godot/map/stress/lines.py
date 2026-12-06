"""Throwaway: smooth border lines from an ID map (marching squares + simplify + Chaikin)."""
import json, sys, time
import numpy as np
from PIL import Image
from skimage.measure import find_contours, approximate_polygon
from scipy import ndimage

src = sys.argv[1]
img = np.array(Image.open(f"{src}/province_ids.png").convert("RGB"))
meta = json.load(open(f"{src}/province_index.json"))
ids = img[..., 0].astype(np.int32) + img[..., 1].astype(np.int32) * 256
owner = np.zeros(len(meta["provinces"]) + 1, np.int32)
for i, p in enumerate(meta["provinces"], 1):
    owner[i] = p["owner"] if p["owner"] else 999  # unowned land is its own "country"
own = owner[ids]; own[ids == 0] = 0

def chaikin(c, n=2):
    for _ in range(n):
        q = 0.75 * c[:-1] + 0.25 * c[1:]; r = 0.25 * c[:-1] + 0.75 * c[1:]
        c = np.empty((len(q) * 2, 2)); c[0::2] = q; c[1::2] = r
    return c

def lines(labels, kind):
    out = []
    objs = ndimage.find_objects(labels)
    for lab, sl in enumerate(objs, 1):
        if sl is None:
            continue
        y0, x0 = max(sl[0].start - 1, 0), max(sl[1].start - 1, 0)
        crop = (labels[y0:sl[0].stop + 1, x0:sl[1].stop + 1] == lab).astype(float)
        for c in find_contours(np.pad(crop, 1), 0.5):
            c = approximate_polygon(c, 0.6)
            if len(c) < 3:
                continue
            c = chaikin(c) + [y0 - 1, x0 - 1]
            out.append((kind, c[:, ::-1].round(2).tolist()))
    return out

t = time.time()
prov = lines(ids, 0)
country = lines(own, 1)
segs = sum(len(c) - 1 for _, c in prov + country)
print(f"{len(prov)} province lines, {len(country)} country lines, {segs} segments, {time.time()-t:.0f} s")
json.dump([[k, c] for k, c in prov + country], open(f"{src}/borders.json", "w"))
