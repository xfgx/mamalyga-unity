#!/usr/bin/env python3
"""Сторонние модели (Quaternius, CC0) → Resources/Data/models.bytes: мягкие, раскрашенные по вершинам, в едином масштабе.
Исходные OBJ/MTL: https://quaternius.com/packs/farmanimal.html, cars.html, publictransport.html
usage: make_models.py <папка с obj/mtl> <out.bytes> [preview.png]   (numpy, trimesh)"""
import sys, struct, pathlib, numpy as np, trimesh
src = pathlib.Path(sys.argv[1])
# имя: (файл, размер по какой оси, метры, поворот вокруг Y в градусах, сглаживать подразделением, замены цветов)
SPEC = {
    "cow": ("Cow", 1, 1.55, 0, 1, {"Black": 0x4A3B3B, "White": 0xFFFFFF, "Pink": 0xFFA9B8}), "dog": ("Pug", 1, 0.72, 0, 1, {"Beige": 0xF2C48D, "Brown": 0x54362B}),
    "pig": ("Pig", 1, 0.95, 0, 1, {"Material": 0xFFB3C1, "Material.003": 0xE07A8E}), "sheep": ("Sheep", 1, 1.15, 0, 1, {"White": 0x4A4358, "Black": 0xFFFFFF}), "llama": ("Llama", 1, 2.0, 0, 1, {}), "horse": ("Horse", 1, 1.9, 0, 1, {}),
    "car": ("NormalCar1", 2, 3.6, 0, 0, {"Blue": 0xE9503F, "Windows": 0x2B4A8C, "Black": 0x27304D}), "cop": ("Cop", 2, 3.7, 0, 0, {"Windows": 0x2B4A8C, "Black": 0x27304D}), "van": ("SUV", 2, 3.9, 0, 0, {"White": 0xFFC62E, "Windows": 0x2B4A8C, "Black": 0x27304D}),
    "bike": ("Bicycle", 2, 1.7, 0, 0, {"Bike": 0xE9503F, "Handle": 0x27304D, "Material.003": 0x27304D, "Wheel": 0x27304D}),
}
def srgb(c): c = np.clip(np.array(c, float), 0, 1); return np.where(c < .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def read(name, over):
    kd, cur = {}, None
    for l in open(src / f"{name}.mtl"):
        q = l.split()
        if q[:1] == ["newmtl"]: cur = q[1]
        if q[:1] == ["Kd"]: kd[cur] = srgb([float(x) for x in q[1:4]])
    for k, h in over.items(): kd[k] = np.array([h >> 16 & 255, h >> 8 & 255, h & 255]) / 255
    v, f, fc, col = [], [], [], None
    for l in open(src / f"{name}.obj"):
        q = l.split()
        if not q: continue
        if q[0] == "v": v.append([float(x) for x in q[1:4]])
        elif q[0] == "usemtl": col = kd.get(q[1], np.ones(3))
        elif q[0] == "f":
            ix = [int(x.split("/")[0]) - 1 for x in q[1:]]
            for i in range(1, len(ix) - 1): f.append((ix[0], ix[i], ix[i + 1])); fc.append(col)
    return np.array(v), np.array(f), np.array(fc)
def corners(v, f, fc, cos_limit):
    """Разворачивает в вершины с нормалями по углу сглаживания и цветом грани."""
    n = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); area = np.linalg.norm(n, axis=1, keepdims=True); fn = n / np.maximum(area, 1e-12)
    by = [[] for _ in v]
    for i, t in enumerate(f):
        for k in t: by[k].append(i)
    P, N, C, T, key = [], [], [], [], {}
    for i, t in enumerate(f):
        for k in t:
            nb = [j for j in by[k] if fn[j] @ fn[i] > cos_limit]; nn = (n[nb]).sum(0); nn /= np.linalg.norm(nn) + 1e-12; kk = (k, tuple(np.round(nn, 2)), tuple(np.round(fc[i], 3)))
            if kk not in key: key[kk] = len(P); P.append(v[k]); N.append(nn); C.append(fc[i])
            T.append(key[kk])
    return np.array(P), np.array(N), np.array(C), np.array(T).reshape(-1, 3)
out, prev = [], []
for name, (file, ax, size, yaw, sub, over) in SPEC.items():
    v, f, fc = read(file, over); u, inv = np.unique(np.round(v, 5), axis=0, return_inverse=True); v, f = u, inv.reshape(-1)[f]; ok = (f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2]); f, fc = f[ok], fc[ok]
    if sub:
        v2, f2 = trimesh.remesh.subdivide_loop(v, f, iterations=1); c0 = v[f].mean(1); from_c = v2[f2].mean(1)
        fc = fc[np.argmin(((from_c[:, None] - c0[None]) ** 2).sum(-1), 1)] if len(f2) != 4 * len(f) else np.tile(fc, (4, 1)) if np.allclose(v2[f2[:len(f)]].mean(1), c0, atol=np.ptp(v) * .2) else np.repeat(fc, 4, 0); v, f = v2, f2
    a = np.radians(yaw); R = np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]]); v = v @ R.T; lo, hi = v.min(0), v.max(0); v = (v - [(lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2]) * size / (hi - lo)[ax]
    v = v * [-1, 1, 1]  # правая система Blender → левая Unity: зеркалим X, обход треугольников при этом становится нужным
    P, N, C, T = corners(v, f, fc, np.cos(np.radians(75 if sub else 40)))
    fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); vol = (np.einsum("ij,ij->i", P[T[:, 0]], fn)).sum()
    if vol < 0: T = T[:, ::-1]; N = -N
    print(f"{name:7s} v {len(P):5d} t {len(T):5d} size {np.round(np.ptp(v, 0), 2)}"); assert len(P) < 65000
    b = name.encode(); out.append(struct.pack("<i", len(b)) + b + struct.pack("<ii", len(P), len(T) * 3) + P.astype("<f4").tobytes() + N.astype("<f4").tobytes() + (np.clip(C, 0, 1) * 255).round().astype("u1").tobytes() + T.astype("<u2").tobytes()); prev.append((name, P, N, C, T))
open(sys.argv[2], "wb").write(struct.pack("<i", len(out)) + b"".join(out)); print(sum(map(len, out)), "байт")
if len(sys.argv) > 3:
    from PIL import Image, ImageDraw
    im = Image.new("RGB", (len(prev) * 260, 520), (150, 200, 245)); d = ImageDraw.Draw(im)
    for k, (name, P, N, C, T) in enumerate(prev):
        for row, yaw in enumerate((35, 180 + 35)):  # сверху — вид на морду (камера со стороны +Z)
            a = np.radians(yaw); R = np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]]); e = np.radians(20); E = np.array([[1, 0, 0], [0, np.cos(e), -np.sin(e)], [0, np.sin(e), np.cos(e)]]); M = E @ R; Q = P @ M.T; nn = N @ M.T; s = 220 / np.ptp(P, 0).max(); o = np.argsort(Q[T].mean(1)[:, 2])
            for t in o:
                p = Q[T[t]]; l = np.clip(nn[T[t]].mean(0) @ np.array([.4, .7, .6]), 0, 1) * .6 + .45; c = tuple(int(min(255, x * 255 * l)) for x in C[T[t]].mean(0)); d.polygon([(k * 260 + 130 - q[0] * s, row * 260 + 235 - q[1] * s) for q in p], fill=c)
        d.text((k * 260 + 6, 4), name, fill=(0, 0, 0))
    im.save(sys.argv[3])
