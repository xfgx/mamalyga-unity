"""Лепка для blend_skins.py: куски глины с цветом вершинами и накладки на одежду и кожу по координатам тела.
Blender: лицо на −Y, спина на +Y, вверх Z; левая рука героя на +X."""
import bpy, bmesh, math, numpy as np
from mathutils import Matrix, Vector, Euler
Y, N, W, R, K, G = 0xFFC62E, 0x22315F, 0xFFFFFF, 0xE0283C, 0xD9A46A, 0x35D07F
HEAD = Vector((0, 0, 1.38)); HR = .285
def _new(name, me): o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def _bev(o, w, seg=2, ang=35): m = o.modifiers.new("b", "BEVEL"); m.width = w; m.segments = seg; m.limit_method = "ANGLE"; m.angle_limit = math.radians(ang); return o
def _bm(fn, h, loc=(0, 0, 0), rot=(0, 0, 0), sc=(1, 1, 1)):
    b = bmesh.new(); fn(b); me = bpy.data.meshes.new("k"); b.to_mesh(me); b.free(); me.transform(Matrix.LocRotScale(Vector(loc), rot if hasattr(rot, "to_matrix") else Euler(rot), Vector(sc))); return paint(_new("k", me), h)
def ball(c, r, h, rot=(0, 0, 0), seg=14, rings=9): return _bm(lambda b: bmesh.ops.create_uvsphere(b, u_segments=seg, v_segments=rings, radius=1), h, c, rot, (r,) * 3 if np.isscalar(r) else r)
def box(c, size, h, bev=.02, seg=2, rot=(0, 0, 0)): return _bev(_bm(lambda b: bmesh.ops.create_cube(b, size=1), h, c, rot, size), bev, seg)
def look(d, up=(0, 0, 1)): return Vector(d).to_track_quat("Z", "Y")
def cyl(a, b_, ra, rb, h, bev=0, n=12):
    a, b_ = Vector(a), Vector(b_); d = b_ - a; o = _bm(lambda b: bmesh.ops.create_cone(b, cap_ends=True, segments=n, radius1=ra, radius2=max(rb, 1e-4), depth=d.length), h, (a + b_) / 2, look(d)); return _bev(o, bev) if bev else o
def lathe(prof, h, c=(0, 0, 0), rot=(0, 0, 0), n=18):
    """prof: [(радиус, высота)] снизу вверх; h — цвет или список цветов по поясам"""
    v, f, k = [], [], []
    for r, z in prof: v += [(r * math.cos(i * 2 * math.pi / n), r * math.sin(i * 2 * math.pi / n), z) for i in range(n)]
    for j in range(len(prof) - 1):
        for i in range(n): f.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i)); k.append(h if np.isscalar(h) else h[j])
    return solid(v, f, k, Matrix.LocRotScale(Vector(c), rot if hasattr(rot, "to_matrix") else Euler(rot), None))
def solid(v, f, cols, M=None):
    me = bpy.data.meshes.new("k"); me.from_pydata([tuple(x) for x in v], [], f)
    b = bmesh.new(); b.from_mesh(me); b.faces.layers.int.new("c"); L = b.faces.layers.int["c"]; b.faces.ensure_lookup_table()
    for q, c in zip(b.faces, cols if not np.isscalar(cols) else [cols] * len(f)): q[L] = c
    bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); bmesh.ops.dissolve_degenerate(b, edges=b.edges, dist=1e-6); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.faces.index_update(); col = [q[L] for q in b.faces]; b.to_mesh(me); b.free()
    if M: me.transform(M)
    o = _new("k", me); paint(o, col[0])
    for c in set(col): paint(o, c, {i for i, x in enumerate(col) if x == c})
    return o
def tube(pts, r, h, n=6, closed=False, sub=3):
    """труба по точкам; r — число или радиусы по точкам"""
    P = [Vector(p) for p in pts]; rr = [r] * len(P) if np.isscalar(r) else list(r); Q, q = [], []
    m = len(P)
    for i in range(m if closed else m - 1):  # Катмулл — Ром
        a, b, c, d = (P[(i - 1) % m] if closed or i > 0 else P[0] * 2 - P[1]), P[i], P[(i + 1) % m], (P[(i + 2) % m] if closed or i + 2 < m else P[-1] * 2 - P[-2])
        for s in range(sub): t = s / sub; Q.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t ** 3)); q.append(rr[i] * (1 - t) + rr[(i + 1) % m] * t)
    if not closed: Q.append(P[-1]); q.append(rr[-1])
    v, f = [], []; k = len(Q); up = None
    for i, p in enumerate(Q):
        t = ((Q[(i + 1) % k] if closed or i + 1 < k else p) - (Q[(i - 1) % k] if closed or i > 0 else p)).normalized(); up = (up - t * up.dot(t)).normalized() if up is not None and (up - t * up.dot(t)).length > .01 else t.orthogonal().normalized(); s = t.cross(up)
        v += [p + (up * math.cos(a) + s * math.sin(a)) * q[i] for a in (2 * math.pi * j / n for j in range(n))]
    for i in range(k if closed else k - 1):
        for j in range(n): f.append((i * n + j, i * n + (j + 1) % n, (i + 1) % k * n + (j + 1) % n, (i + 1) % k * n + j))
    if not closed: f += [tuple(range(n)), tuple(range((k - 1) * n, k * n))]
    return solid(v, f, h)
def ring(c, R_, r, h, rot=(0, 0, 0), n=20, m=7):
    M = Matrix.LocRotScale(Vector(c), rot if hasattr(rot, "to_matrix") else Euler(rot), None); sc = R_ if not np.isscalar(R_) else (R_, R_)
    return tube([M @ Vector((sc[0] * math.cos(a), sc[1] * math.sin(a), 0)) for a in (2 * math.pi * i / n for i in range(n))], r, h, m, True, 1)
def plate(pts, th, h, c=(0, 0, 0), x=(1, 0, 0), y=(0, 0, 1), bev=.008):
    """плоская фигура: точки в осях x, y вокруг c, толщина th"""
    x, y = Vector(x).normalized(), Vector(y).normalized(); z = x.cross(y).normalized(); n = len(pts); v = [Vector(c) + x * p[0] + y * p[1] + z * s * th / 2 for s in (-1, 1) for p in pts]
    o = solid(v, [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], h); return _bev(o, bev, 2, 50) if bev else o
def ribbon(path, width, th, colour, cols=6, wrap=0., side=(1, 0, 0), curl=None):
    """лента по пути path; width — ширины по точкам; wrap — насколько края загибаются вперёд; colour(i, j) → цвет"""
    P = [Vector(p) for p in path]; k = len(P); w = [width] * k if np.isscalar(width) else width; X = Vector(side).normalized(); v = []
    for i, p in enumerate(P):
        t = (P[min(i + 1, k - 1)] - P[max(i - 1, 0)]).normalized(); nn = t.cross(X).normalized()
        if nn.y < 0: nn = -nn
        for s in (0, 1):
            for j in range(cols + 1): u = j / cols * 2 - 1; v.append(p + X * (u * w[i] / 2) - nn * (wrap * u * u * w[i]) - nn * (th * s) + (Vector((0, 0, curl(i, u))) if curl else Vector()))
    m = cols + 1; f, c = [], []; col = colour if callable(colour) else lambda i, j: colour
    a = lambda i, s, j: i * 2 * m + s * m + j
    for i in range(k - 1):
        for j in range(cols):
            for s in (0, 1): f.append((a(i, s, j), a(i, s, j + 1), a(i + 1, s, j + 1), a(i + 1, s, j))); c.append(col(i, j))
        for j in (0, cols): f.append((a(i, 0, j), a(i, 1, j), a(i + 1, 1, j), a(i + 1, 0, j))); c.append(col(i, min(j, cols - 1)))
    for i in (0, k - 1):
        for j in range(cols): f.append((a(i, 0, j), a(i, 0, j + 1), a(i, 1, j + 1), a(i, 1, j))); c.append(col(min(i, k - 2), j))
    return solid(v, f, c)
def flip(o):
    """зеркальная копия через X = 0"""
    dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg); me.transform(Matrix.Scale(-1, 4, (1, 0, 0))); me.flip_normals(); me.materials.clear(); me.materials.append(bpy.data.materials["Own"]); return _new("k", me)
def both(*obs): return [q for o in obs for q in (o, flip(o))]
def onhead(az, el, r=HR):
    """точка на голове: az 0 — лицо, 180 — затылок, + влево героя; el — вверх от экватора"""
    a, e = math.radians(az), math.radians(el); return HEAD + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * r
def item(name, bone, *obs): return add(fuse([q for o in obs for q in (o if isinstance(o, list) else [o])], name), bone)

# ---- накладки
_pos = {}
def posmap(kind, S_=1024):
    if kind in _pos: return _pos[kind]
    P = np.zeros((S_, S_, 3), np.float32); O = np.full((S_, S_), -1, np.int8)
    for k, name in enumerate(("Body",) if kind == "body" else ("Shirt", "Shorts")):
        me = bpy.data.objects[name].data; V = np.array([v.co[:] for v in me.vertices]); F = np.array([p.vertices[:] for p in me.polygons]); U = np.array([q.uv[:] for q in me.uv_layers[0].data]).reshape(-1, 3, 2) * S_
        for u, f in zip(U, F):
            lo = np.floor(u.min(0)).astype(int); hi = np.ceil(u.max(0)).astype(int); A = np.c_[u, np.ones(3)].T
            if abs(np.linalg.det(A)) < 1e-9: continue
            X, Z = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1)); q = np.linalg.solve(A, np.stack([X.ravel() + .5, Z.ravel() + .5, np.ones(X.size)])); ok = (q > -.02).all(0) & (X.ravel() >= 0) & (X.ravel() < S_) & (Z.ravel() >= 0) & (Z.ravel() < S_); P[Z.ravel()[ok], X.ravel()[ok]] = (q[:, ok].T @ V[f]); O[Z.ravel()[ok], X.ravel()[ok]] = k
    _pos[kind] = P, O; return P, O
class Skinmap:
    """x, y, z — точка тела для каждого пикселя; arm, leg, head — части; s — вдоль руки от плеча, a — угол вокруг части (0 — спереди, ±π — сзади)"""
    def __init__(q, kind):
        q.kind = kind; P, q.o = posmap(kind); q.on = q.o >= 0; q.x, q.y, q.z = P[..., 0], P[..., 1], P[..., 2]; ax = np.abs(q.x); q.s = ((ax - .15) + (.985 - q.z)) * .7071; p = ((ax - .15) - (.985 - q.z)) * .7071
        q.arm = q.on & (q.s > .035) & (np.abs(p) < .11) & (ax > .17); q.head = q.on & (q.z > 1.13); q.leg = q.on & ~q.arm & (q.z < .60); q.torso = q.on & ~q.arm & ~q.head & ~q.leg
        cx = np.where(q.leg, np.sign(q.x) * .095, 0); q.a = np.where(q.arm, np.arctan2(p, -q.y), np.arctan2(q.x - cx, -q.y)); q.ax = ax; q.C = np.zeros(P.shape, np.float32); q.A = np.zeros(q.on.shape, np.float32); q.shirt = (q.o == 0) if kind == "cloth" else q.on & False; q.shorts = q.o == 1
    def lay(q, m, h): m = m & q.on; q.C[m] = [(h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255]; q.A[m] = 1; return q
    def save(q, id):
        from scipy.ndimage import distance_transform_edt  # во встроенном Python Blender scipy нет, нужен только для накладок
        A = q.A; C = q.C; S_ = len(A); near = lambda m: distance_transform_edt(~m, return_distances=False, return_indices=True)
        if not (A > 0).any(): return
        i = near(q.on); A = A[i[0], i[1]]; C = C[i[0], i[1]]; i = near(A > 0); C = np.where((A > 0)[..., None], C, C[i[0], i[1]]); d = lambda x: x.reshape(S_ // 2, 2, S_ // 2, 2, -1).mean((1, 3)); im = picture(id, q.kind); im.pixels.foreach_set(np.concatenate([d(C), d(A)], -1).astype(np.float32).ravel()); im.update(); im.pack(); return im
