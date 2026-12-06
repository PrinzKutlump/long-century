"""Throwaway: borders.json -> raw quad mesh (one quad per segment) for borders.gd."""
import json, sys
import numpy as np
src = sys.argv[1]
lines = json.load(open(f"{src}/borders.json"))
P, N, C, I = [], [], [], []
v = 0
for kind, pts in lines:
    p = np.array(pts, np.float32)
    a, b = p[:-1], p[1:]
    d = b - a
    ln = np.linalg.norm(d, axis=1, keepdims=True); ln[ln == 0] = 1
    n = np.stack([-d[:, 1], d[:, 0]], 1) / ln
    k = len(a)
    quad = np.stack([a, a, b, b], 1).reshape(-1, 2)
    nor = np.stack([n, -n, n, -n], 1).reshape(-1, 2)
    side = np.tile([1, 0, 1, 0], k).astype(np.float32)
    col = np.stack([side, np.full(4 * k, kind, np.float32), np.zeros(4 * k, np.float32), np.ones(4 * k, np.float32)], 1)
    base = v + 4 * np.arange(k)[:, None]
    idx = (base + np.array([0, 1, 2, 1, 3, 2])).reshape(-1)
    P.append(quad); N.append(nor); C.append(col); I.append(idx); v += 4 * k
for name, arr, dt in (("pos", P, np.float32), ("nor", N, np.float32), ("col", C, np.float32), ("idx", I, np.int32)):
    np.concatenate(arr).astype(dt).tofile(f"{src}/borders_{name}.bin")
print(f"{v} vertices, {sum(len(i) for i in I)//3} triangles, {sum(a.nbytes for a in P+N+C+I)/1e6:.1f} MB")
