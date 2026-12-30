#!/usr/bin/env python3
"""Герой «Мамалыги»: гладкий круглоголовый человечек как в референсе, с ушами, носом и одеждой. Строится из SDF
(без сторонних моделей), режется marching cubes и сохраняется вместе с костями и весами. Слои в файле: тело подробное,
тело простое, футболка, шорты.
Кости в позе покоя не повёрнуты; руки в позе А (45°). Формат — см. Game/Char/BodyData.cs.
usage: make_hero.py <out.bytes>   (нужны numpy, scikit-image, scipy, fast-simplification)"""
import sys, struct, numpy as np
from skimage.measure import marching_cubes
from scipy.ndimage import map_coordinates
import fast_simplification as fs

H = 0.0075
lo, hi = np.array([-.66, -.03, -.36]), np.array([.66, 1.72, .36])
n = np.ceil((hi - lo) / H).astype(int)
X, Y, Z = np.meshgrid(*[(lo[i] + np.arange(n[i]) * H).astype(np.float32) for i in range(3)], indexing="ij")
P = np.stack([X, Y, Z], -1)

def cone(p, a, b, ra, rb, sc=None):
    """капсула с переменным радиусом; sc — сплющивание по осям"""
    a, b = np.array(a, np.float32), np.array(b, np.float32)
    if sc is not None:
        s = np.array(sc, np.float32); p = p / s; a = a / s; b = b / s
    ab = b - a; t = np.clip(((p - a) @ ab) / max(float(ab @ ab), 1e-9), 0, 1)
    d = np.linalg.norm(p - a - t[..., None] * ab, axis=-1) - (ra + (rb - ra) * t)
    return d * (min(sc) if sc is not None else 1)
def smin(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h - k * h * (1 - h)

S45 = np.array([np.sin(np.radians(45)), -np.cos(np.radians(45)), 0])
N45 = np.array([np.cos(np.radians(45)), np.sin(np.radians(45)), 0])  # тыльная сторона ладони
FW = np.array([0, 0, 1.])
names = ["Hips", "Spine", "Chest", "Head", "Belly"]; parent = [-1, 0, 1, 2, 1]
pos = [np.array([0, .66, 0]), np.array([0, .74, 0]), np.array([0, .90, 0]), np.array([0, 1.10, 0]), np.array([0, .76, .03])]
prims = {0: [((0, .66, 0), (0, .70, 0), .125, .125, (1.05, 1, .92))], 1: [((0, .72, 0), (0, .82, 0), .126, .128, (1.02, 1, .92))],
         2: [((0, .88, 0), (0, .98, 0), .130, .112, (1.08, 1, .88)), ((0, 1.02, 0), (0, 1.10, 0), .058, .058, None)], 3: [((0, 1.375, 0), (0, 1.38, 0), .285, .285, (1, 1.02, 1))]}
for sgn, side in ((-1, "L"), (1, "R")):
    m = np.array([sgn, 1, 1.]); b0 = len(names)
    sh = np.array([.150, .985, 0]); el = sh + S45 * .215; wr = el + S45 * .205; kn = wr + S45 * .075
    hip = np.array([.078, .62, 0]); kne = np.array([.098, .36, .008]); ank = np.array([.105, .085, -.005]); toe = np.array([.118, .052, .125])
    for nm, par, p in (("Arm", 2, sh), ("Fore", b0, el), ("Hand", b0 + 1, wr), ("Fing", b0 + 2, kn), ("Thigh", 0, hip), ("Shin", b0 + 4, kne), ("Foot", b0 + 5, ank)):
        names.append(nm + side); parent.append(par); pos.append(p * m)
    prims[b0] = [(sh * m, el * m, .058, .047, None)]
    prims[b0 + 1] = [(el * m, wr * m, .047, .036, None)]
    prims[b0 + 2] = [((wr + S45 * .012) * m, (wr + S45 * .058) * m, .036, .043, None)]
    th = wr + S45 * .03 + FW * .035
    prims[b0 + 2].append((th * m, (th + S45 * .045 + FW * .040) * m, .020, .017, None))
    fg = []
    for i, (z, L) in enumerate(((.036, .088), (.012, .100), (-.012, .096), (-.035, .078))):
        a = wr + S45 * .078 + FW * z; b = a + S45 * L * .92 + FW * z * .55
        fg.append((a * m, b * m, .0165, .0150, None))
    prims[b0 + 3] = fg
    prims[b0 + 4] = [(hip * m, kne * m, .088, .063, None)]
    prims[b0 + 5] = [(kne * m, ank * m, .063, .052, None)]
    prims[b0 + 6] = [((ank + [0, -.030, -.012]) * m, toe * m, .056, .052, (1, 1, 1))]

def bone_d(p, b): return np.min([cone(p, *q) for q in prims[b]], axis=0)
torso = smin(smin(cone(P, *prims[0][0]), cone(P, *prims[1][0]), .05), cone(P, *prims[2][0]), .06)
def ell(c, r): # эллипсоид (приближённое расстояние)
    q = (P - np.array(c, np.float32)) / np.array(r, np.float32); k = np.linalg.norm(q, axis=-1); return (k - 1) * min(r)
core = torso
for sg in (-1, 1): core = smin(core, ell((sg * .055, .955, .085), (.062, .045, .038)), .035); core = smin(core, ell((sg * .052, .655, -.075), (.075, .070, .062)), .035)  # грудь, ягодицы
torso = smin(core, cone(P, *prims[2][1]), .045); torso = smin(torso, cone(P, *prims[3][0]), .035)
for sg in (-1, 1):  # уши: раковина с вмятиной
    ear = ell((sg * .298, 1.372, -.012), (.044, .080, .062)); ear = np.maximum(ear, -ell((sg * .336, 1.378, .012), (.030, .050, .038))); torso = smin(torso, ear, .016)
torso = smin(torso, ell((0, 1.352, .292), (.030, .026, .030)), .018)  # нос
F = torso; arms, legs = [], []
for b0 in (5, 12):
    arm = smin(cone(P, *prims[b0][0]), cone(P, *prims[b0 + 1][0]), .02)
    arm = smin(arm, cone(P, *prims[b0 + 2][0]), .03); arm = smin(arm, cone(P, *prims[b0 + 2][1]), .018)
    for q in prims[b0 + 3]: arm = smin(arm, cone(P, *q), .010)
    leg = smin(cone(P, *prims[b0 + 4][0]), cone(P, *prims[b0 + 5][0]), .02); leg = smin(leg, cone(P, *prims[b0 + 6][0]), .035)
    arms.append(arm); legs.append(leg); F = np.minimum(F, np.minimum(smin(torso, arm, .055), smin(torso, leg, .045)))
F = np.maximum(F, -(Y - 0.0) - 0.0)  # плоская подошва
def cut(d, *planes):  # скруглённое пересечение: подол не острый
    for q in planes: d = -smin(-d, -q, .012)
    return d
def along(sg, a, b):  # расстояние вдоль руки от плеча a к кисти b (позе А)
    a = np.array([a[0] * sg, a[1], a[2]], np.float32); b = np.array([b[0] * sg, b[1], b[2]], np.float32); d = (b - a) / np.linalg.norm(b - a); return (P - a) @ d
sh0, el0 = pos[5] * [-1, 1, 1], pos[6] * [-1, 1, 1]
body_ = smin(core, cone(P, *prims[2][1]), .03); shirt = cut(body_ - (.021 + .11 * np.clip(.80 - Y, 0, .15)), .672 - Y, Y - 1.048)
for i, sg in enumerate((-1, 1)): sl = cut(cone(P, *prims[5 + 7 * i][0]) - .024, along(sg, sh0, el0) - .135); shirt = np.minimum(shirt, smin(shirt, sl, .05))
shirt = np.maximum(shirt, -ell((0, 1.075, .035), (.082, .075, .085)))  # вырез горловины
shorts = cut(core - .013, Y - .745, .575 - Y)
for i in range(2): lg = cut(cone(P, *prims[9 + 7 * i][0]) - (.015 + .05 * np.clip(.62 - Y, 0, .3)), .425 - Y, Y - .70, (.009 - X * (1 if i else -1)) - 9 * np.clip(Y - .505, 0, 1)); shorts = np.minimum(shorts, smin(shorts, lg, .04))

def build(F, target, inset=0):  # inset — толщина одежды: живот под ней и над ней раздувается одинаково
    v, f, _, _ = marching_cubes(F, 0.0, spacing=(H, H, H)); v = v + lo; G = np.stack(np.gradient(F, H), -1); print("marching cubes", len(v), len(f))
    vv, ff = fs.simplify(v.astype(np.float32), f.astype(np.int32), target_reduction=1 - target / len(f), agg=4)
    g = ((vv - lo) / H).T
    nn = np.stack([map_coordinates(G[..., i], g, order=1, mode="nearest") for i in range(3)], -1); nn /= np.linalg.norm(nn, axis=1, keepdims=True) + 1e-9
    fn = np.cross(vv[ff[:, 1]] - vv[ff[:, 0]], vv[ff[:, 2]] - vv[ff[:, 0]])
    flip = np.einsum("ij,ij->i", fn, nn[ff].sum(1)) < 0; ff[flip] = ff[flip][:, ::-1]
    D = np.stack([np.min([cone(vv, *q) for q in prims[b]], axis=0) if b in prims else np.full(len(vv), 9.) for b in range(len(names))], 1)
    dm = D.min(1, keepdims=True); W = np.exp(-(D - dm) / .016)
    side = vv[:, 0]
    for b, nm in enumerate(names):  # левые кости не тянут правую половину
        if nm.endswith("L"): W[side > .02, b] = 0
        if nm.endswith("R"): W[side < -.02, b] = 0
    W[vv[:, 1] > 1.13] = 0; W[vv[:, 1] > 1.13, 3] = 1
    bl = np.clip(1 - np.linalg.norm((vv - nn * inset - np.array([0, .78, .06])) / np.array([.17, .15, .16]), axis=1), 0, 1); bl = bl * bl * (3 - 2 * bl)
    core = W[:, 0] + W[:, 1] + W[:, 2]; W[:, :3] *= (1 - bl)[:, None]; W[:, 4] = core * bl
    idx = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, idx, 1); w[w < .02 * w[:, :1]] = 0; w /= w.sum(1, keepdims=True)
    print("lod", target, "verts", len(vv), "tris", len(ff)); return vv, nn, idx, w, ff

out = bytearray(struct.pack("<ii", 0x4D414D41, len(names)))
for i in range(len(names)): out += struct.pack("<i3f", parent[i], *pos[i])
lods = [build(F, 12000), build(F, 2600), build(shirt, 2600, .034), build(shorts, 2200, .024)]
out += struct.pack("<i", len(lods))
for vv, nn, idx, w, ff in lods:
    out += struct.pack("<ii", len(vv), len(ff) * 3)
    rec = np.zeros(len(vv), dtype=[("p", "<f4", 3), ("n", "<f4", 3), ("i", "u1", 4), ("w", "<f4", 4)])
    rec["p"], rec["n"], rec["i"], rec["w"] = vv, nn, idx, w
    out += rec.tobytes() + ff.astype("<u2").tobytes()
open(sys.argv[1], "wb").write(out); print(names, len(out))
