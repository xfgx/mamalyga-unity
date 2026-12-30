#!/usr/bin/env python3
"""Сцена Blender для художника: герой со скелетом, весами и развёрткой, лицо, обувь, нынешние шапки, 19 скинов, позы из игры, камеры, помощники.
Рядом с .blend кладёт uv_body.png и uv_cloth.png — подписанную развёртку.
usage: dotnet run -c Release --project Tools/Preview -- -skins -autotest -out sheet -w 2800 -h 1440
       make_blend.py <hero.bytes> <sheet/parts.json> <out.blend>   (Python 3.11, pip install bpy==4.2.* numpy scipy pillow)"""
import bpy, sys, struct, json, pathlib, numpy as np
from mathutils import Matrix, Vector
src, partsf, out = map(pathlib.Path, sys.argv[1:4]); J = json.loads(partsf.read_text(encoding="utf8")); here = pathlib.Path(__file__).parent
IDS = "regular courier customer local pigeon mamalyga cone gardener chef corn winter grandma martian influencer parcel birthday saint cauldron king".split(); assert len(IDS) == len(J["skins"])
C = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]], float)  # игра (x, y вверх, z вперёд, левая) → Blender (z вверх, лицо на −Y, правая)
def lin(h): return [(c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4) for c in ((h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255)] + [1.0]
b = src.read_bytes(); o = 0
def g(f):
    global o; r = struct.unpack_from("<" + f, b, o); o += struct.calcsize("<" + f); return r
assert g("i")[0] == 0x4D414D41; n = g("i")[0]; par, rest = [], []
for _ in range(n): r = g("i3f"); par.append(r[0]); rest.append(r[1:])
rest = np.array(rest); names = ["Hips", "Spine", "Chest", "Head", "Belly"] + [k + s for s in "LR" for k in ("Arm", "Fore", "Hand", "Fing", "Thigh", "Shin", "Foot")]; layers = []
for _ in range(g("i")[0]):
    v, i = g("ii"); a = np.frombuffer(b, dtype=[("p", "<f4", 3), ("n", "<f4", 3), ("i", "u1", 4), ("w", "<f4", 4)], count=v, offset=o); o += a.nbytes; t = np.frombuffer(b, "<u2", i, o).reshape(-1, 3); o += t.nbytes; layers.append((a, t.astype(int)))

bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.name = "Мамалыга"; sc.unit_settings.system = "METRIC"
sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"  # AgX и Filmic гасят цвета, в игре их нет
def coll(name): c = bpy.data.collections.new(name); sc.collection.children.link(c); return c
hero, hats, stage = coll("HERO"), coll("HATS_NOW"), coll("STAGE")
arm = bpy.data.armatures.new("Rig"); rig = bpy.data.objects.new("Rig", arm); hero.objects.link(rig); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode="EDIT")
tip = {"Head": (0, .45, 0), "Belly": (0, 0, .12), "FootL": (0, -.03, .13), "FootR": (0, -.03, .13), "FingL": (-.07, -.07, 0), "FingR": (.07, -.07, 0)}; kid = {"Hips": "Spine", "Spine": "Chest", "Chest": "Head"}
for s in "LR": kid.update({"Arm" + s: "Fore" + s, "Fore" + s: "Hand" + s, "Hand" + s: "Fing" + s, "Thigh" + s: "Shin" + s, "Shin" + s: "Foot" + s})
for i, nm in enumerate(names):
    e = arm.edit_bones.new(nm); e.head = C @ rest[i]; e.tail = C @ (rest[names.index(kid[nm])] if nm in kid else rest[i] + np.array(tip[nm]))
    if par[i] >= 0: e.parent = arm.edit_bones[names[par[i]]]
bpy.ops.object.mode_set(mode="OBJECT"); arm.display_type = "STICK"; rig.show_in_front = True

def material(name, colour, vcol=False, overlay=False, glow=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; m.use_fake_user = True; nt = m.node_tree; N, L = nt.nodes, nt.links; p = next(x for x in N if x.type == "BSDF_PRINCIPLED"); p.inputs["Roughness"].default_value = .55; p.inputs["Specular IOR Level"].default_value = .3; src_ = None
    if vcol: a = N.new("ShaderNodeVertexColor"); a.layer_name = "Col"; src_ = a.outputs[0]
    if colour is not None:
        t = N.new("ShaderNodeRGB"); t.name = "Tint"; t.outputs[0].default_value = lin(colour)
        if src_ is None: src_ = t.outputs[0]
        else: x = N.new("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = "MIX"; f = N.new("ShaderNodeVertexColor"); f.layer_name = "Fix"; L.new(f.outputs[0], x.inputs[0]); L.new(t.outputs[0], x.inputs[6]); L.new(src_, x.inputs[7]); src_ = x.outputs[2]
    if overlay: i = N.new("ShaderNodeTexImage"); i.name = "Overlay"; x = N.new("ShaderNodeMix"); x.data_type = "RGBA"; L.new(i.outputs[1], x.inputs[0]); L.new(src_, x.inputs[6]); L.new(i.outputs[0], x.inputs[7]); src_ = x.outputs[2]
    L.new(src_, p.inputs["Base Color"]); return m
mats = {"Skin": material("Skin", 0x12B4FF, overlay=True), "Shirt": material("Shirt", 0xFFFFFF, overlay=True), "Shorts": material("Shorts", 0x2447B5, overlay=True), "Shoe": material("Shoe", 0xFFFFFF, vcol=True), "Hair": material("Hair", 0x0F63B0), "Own": material("Own", None, vcol=True)}

def mesh(name, P, T, where, mat, col=None, fix=None):
    me = bpy.data.meshes.new(name); me.from_pydata((np.asarray(P).reshape(-1, 3) @ C.T).tolist(), [], np.asarray(T).reshape(-1, 3)[:, ::-1].tolist())
    for q in me.polygons: q.use_smooth = True
    if col is not None: a = me.color_attributes.new("Col", "BYTE_COLOR", "POINT"); a.data.foreach_set("color_srgb", np.c_[col, np.ones(len(col))].astype("f4").ravel())
    if fix is not None: a = me.color_attributes.new("Fix", "BYTE_COLOR", "POINT"); a.data.foreach_set("color_srgb", np.repeat(np.c_[fix], 4, 1).astype("f4").ravel()); me.color_attributes.active_color = me.color_attributes["Col"]
    me.materials.append(mats[mat]); ob = bpy.data.objects.new(name, me); where.objects.link(ob); return ob
def rigged(ob, idx, w):
    for i in sorted(set(idx[w > 0].tolist())): ob.vertex_groups.new(name=names[i])
    for v in range(len(idx)):
        for i, x in zip(idx[v], w[v]):
            if x > 0: ob.vertex_groups[names[i]].add([v], float(x), "REPLACE")
    ob.modifiers.new("Rig", "ARMATURE").object = rig; return ob

# ---- развёртка: остров = часть тела × перёд/зад, шов идёт по бокам
def islands(ob, idx, w, T, group):
    me = ob.data; P = np.array([v.co for v in me.vertices]); F = np.array([p.vertices[:] for p in me.polygons]); cen = P[F].mean(1); dom = idx[np.arange(len(idx)), w.argmax(1)]; head = np.array([C @ r for r in rest])
    gr = np.array([group[names[i]] for i in dom]); lab = np.zeros(len(F), int); axis = head[dom][:, 1]; back = cen[:, 1] > axis[F].mean(1) + .001
    for i, f in enumerate(F): v = np.bincount(gr[f]); lab[i] = v.argmax() * 2 + back[i]
    edges = {}
    for i, f in enumerate(F):
        for a, c in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])): edges.setdefault((min(a, c), max(a, c)), []).append(i)
    nb = [[] for _ in F]
    for fs in edges.values():
        for a in fs:
            for c in fs:
                if a != c: nb[a].append(c)
    for _ in range(12):  # выровнять зубцы шва
        new = lab.copy()
        for i in range(len(F)):
            c = np.bincount([lab[i]] + [lab[j] for j in nb[i]])
            if c.max() >= 2 and c.argmax() != lab[i] and sum(lab[j] == lab[i] for j in nb[i]) <= 1: new[i] = c.argmax()
        if (new == lab).all(): break
        lab = new
    seen = np.zeros(len(F), bool)  # крошечные островки отдать соседу
    for i in range(len(F)):
        if seen[i]: continue
        st, comp = [i], []; seen[i] = True
        while st:
            k = st.pop(); comp.append(k)
            for j in nb[k]:
                if not seen[j] and lab[j] == lab[i]: seen[j] = True; st.append(j)
        if len(comp) < 40:
            out_ = [lab[j] for k in comp for j in nb[k] if lab[j] != lab[i]]
            if out_: lab[comp] = np.bincount(out_).argmax()
    for e in me.edges: fs = edges.get(tuple(sorted(e.vertices)), []); e.use_seam = bool(len(fs) != 2 or lab[fs[0]] != lab[fs[1]])
    if not me.uv_layers: me.uv_layers.new(name="UVMap")
    labels[ob.name] = lab; return len(set(lab))
def unwrap(obs, back_scale=1):
    for q in bpy.context.view_layer.objects: q.select_set(q in obs)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.unwrap(method="ANGLE_BASED", margin=.01); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=False, margin=.012); bpy.ops.object.mode_set(mode="OBJECT")
G1 = {k: 0 for k in names}; G1.update({"Head": 1}); [G1.update({k + s: j + (s == "R") for k, j in (("Arm", 2), ("Fore", 2), ("Hand", 2), ("Fing", 2), ("Thigh", 4), ("Shin", 4), ("Foot", 4))}) for s in "LR"]
G2 = {k: 0 for k in names}; [G2.update({k + s: 1 + (s == "R") for k in ("Arm", "Fore")}) for s in "LR"]
G3 = {k: 0 for k in names}
obs, labels = {}, {}
for name, l, mat, gr in (("Body", 0, "Skin", G1), ("Shirt", 2, "Shirt", G2), ("Shorts", 3, "Shorts", G3)):
    a, t = layers[l]; ob = rigged(mesh(name, a["p"], t, hero, mat), a["i"].astype(int), a["w"]); print(name, len(t), "треугольников, островов", islands(ob, a["i"].astype(int), a["w"], t, gr)); obs[name] = ob
unwrap([obs["Body"]]); unwrap([obs["Shirt"], obs["Shorts"]])

def guide(items, file):
    from PIL import Image, ImageDraw, ImageFont
    W = 1024; im = Image.new("RGB", (W, W), (238, 241, 246)); d = ImageDraw.Draw(im); font = ImageFont.load_default(size=22); hue = [(120, 190, 255), (70, 130, 220), (255, 200, 120), (225, 150, 60), (150, 225, 160), (80, 170, 100), (200, 170, 250), (140, 110, 210), (255, 165, 185), (215, 95, 125), (150, 225, 225), (80, 165, 170)]; k = 0; area = 0; put = []
    for ob, part in items:
        me = ob.data; uv = np.array([q.uv[:] for q in me.uv_layers[0].data]).reshape(-1, 3, 2); u = np.c_[uv[..., 0].ravel() * W, (1 - uv[..., 1].ravel()) * W].reshape(-1, 3, 2); lab = labels[ob.name]; e1, e2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]; area += abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]).sum() / 2
        for l in sorted(set(lab)):
            for t in u[lab == l]: d.polygon([tuple(p) for p in t], fill=hue[k % 12], outline=tuple(int(c * .88) for c in hue[k % 12]))
            c = u[lab == l].mean((0, 1)); put.append((c, part[l // 2] + (" / back" if l % 2 else " / front"))); k += 1
    for c, tx in put: w = d.textlength(tx, font=font); d.text((min(max(c[0] - w / 2, 4), W - w - 4), c[1] - 12), tx, fill=(20, 32, 63), font=font, stroke_width=3, stroke_fill="white")
    im.save(file); print(file.name, f"занято {area:.0%}")
guide([(obs["Body"], ["torso", "head", "arm L", "arm R", "leg L", "leg R"])], out.parent / "uv_body.png"); guide([(obs["Shirt"], ["shirt", "sleeve L", "sleeve R"]), (obs["Shorts"], ["shorts"])], out.parent / "uv_cloth.png")

# ---- лицо, волосы, обувь, шапки
def part(ps, name, where, mat, fix=False):
    P, T, K, I = [], [], [], []; k = 0
    for p in ps: v = np.array(p["v"]).reshape(-1, 3); P.append(v); T.append(np.array(p["t"]).reshape(-1, 3) + k); K.append(np.array(p["c"]).reshape(-1, 3)); I += [p["bone"]] * len(v); k += len(v)
    P, T, K = np.concatenate(P), np.concatenate(T), np.concatenate(K); idx = np.zeros((len(P), 4), int); idx[:, 0] = I; w = np.zeros((len(P), 4)); w[:, 0] = 1
    return rigged(mesh(name, P, T, where, mat, K, F_ if (F_ := None if not fix else fix(ps)) is not None else None), idx, w)
S = [[p for p in J["parts"] if p["skin"] == s] for s in range(len(IDS))]; pick = lambda s, *k: [p for p in S[s] if p["name"] in k]
def shoe_fix(ps):  # верх красится цветом скина: сравниваем белые кроссовки «Обычного» с чёрными «С района»… берём любые два разных цвета
    a = np.concatenate([np.array(p["c"]).reshape(-1, 3) for p in pick(0, "shoe")]); c = np.concatenate([np.array(p["c"]).reshape(-1, 3) for p in pick(2, "shoe")]); return (np.abs(a - c).max(1) < .01).astype(float)
part(pick(0, "eyes", "pupils", "brow", "mouth"), "Face", hero, "Own"); part(pick(0, "hair"), "Hair", hero, "Hair"); part(pick(0, "shoe"), "Shoes", hero, "Shoe", shoe_fix); part(pick(0, "sock", "watch"), "Socks", hero, "Own")
meta = []
for s, id in enumerate(IDS):
    d = J["skins"][s]; h = [p for p in S[s] if p["name"] not in ("eyes", "pupils", "brow", "mouth", "hair", "shoe", "sock", "watch")]; hair = bool(pick(s, "hair")); hc = pick(s, "hair")[0]["c"][:3] if hair else [0, 0, 0]
    meta.append(dict(id=id, **d, hair=hair, hairc=int(sum(round(x * 255) << k for x, k in zip(hc, (16, 8, 0)))), hat=bool(h)))
    if h: x = part(h, f"now_{id}_hat", hats, "Own"); x.hide_viewport = x.hide_render = True

# ---- позы из игры: кадры таймлайна с метками
R = [Matrix.Translation(Vector(C @ r)) for r in rest]; C4 = Matrix.Identity(4)
for i in range(3):
    for j in range(3): C4[i][j] = C[i][j]
Ci = C4.inverted(); rig.animation_data_create(); rig.animation_data.action = bpy.data.actions.new("ИгровыеПозы"); rig.animation_data.action.use_fake_user = True
def key(f):
    for pb in rig.pose.bones: pb.rotation_mode = "QUATERNION"; [pb.keyframe_insert(q, frame=f) for q in ("location", "rotation_quaternion", "scale")]
key(0); sc.timeline_markers.new("A", frame=0)
for k, p in enumerate(J["poses"]):
    f = (k + 1) * 10; M = []
    for i, m in enumerate(p["m"]):
        W = Matrix.Identity(4)
        for c in range(4):
            for r in range(3): W[r][c] = m[c * 3 + r]
        M.append(C4 @ W @ Matrix.Translation(Vector(-rest[i])) @ Ci)  # смещение точки из позы А в позу кадра
    for i, nm in enumerate(names):  # родитель раньше ребёнка
        pb = rig.pose.bones[nm]; L = pb.bone.matrix_local; q = par[i]
        want = M[i] @ L; base = (M[q] @ L) if q >= 0 else L; pb.matrix_basis = base.inverted() @ want
    key(f); sc.timeline_markers.new(p["name"], frame=f)
def curves(a):
    if hasattr(a, "fcurves"): return a.fcurves
    return [c for l in a.layers for s in l.strips for b_ in s.channelbags for c in b_.fcurves]
for c in curves(rig.animation_data.action):
    for q in c.keyframe_points: q.interpolation = "CONSTANT"
sc.frame_start, sc.frame_end = 0, len(J["poses"]) * 10; sc.frame_set(0)

# ---- сцена
def cam(name, pos, look, size=None, fov=None):
    c = bpy.data.cameras.new(name); ob = bpy.data.objects.new(name, c); stage.objects.link(ob); ob.location = pos; ob.rotation_euler = (Vector(look) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    if size: c.type = "ORTHO"; c.ortho_scale = size
    else: c.angle = np.radians(fov)
    return ob
m = (0, 0, 1.0); cam("Cam_Front", (0, -8, 1.0), m, 2.7); cam("Cam_Back", (0, 8, 1.0), m, 2.7); cam("Cam_Side", (8, 0, 1.0), m, 2.7); cam("Cam_34", (-5, -6, 2.2), m, 2.7); cam("Cam_Back34", (3.2, 7, 3.0), (0, 0, .95), 2.9); cam("Cam_Run", (0, 7.6, 5.2), (0, -3.0, .4), fov=60); sc.camera = bpy.data.objects["Cam_Back34"]
sun = bpy.data.lights.new("Sun", "SUN"); sun.energy = 2.6; sun.angle = .3; so = bpy.data.objects.new("Sun", sun); stage.objects.link(so); so.rotation_euler = (np.radians(48), 0, np.radians(28)); fill = bpy.data.lights.new("Fill", "SUN"); fill.energy = 1.3; fill.color = (.75, .85, 1); fo = bpy.data.objects.new("Fill", fill); stage.objects.link(fo); fo.rotation_euler = (np.radians(50), 0, np.radians(200))
wd = bpy.data.worlds.new("Мир"); sc.world = wd; wd.use_nodes = True; bg = wd.node_tree.nodes.get("Background") or wd.node_tree.nodes.new("ShaderNodeBackground"); bg.inputs[0].default_value = lin(0xC9D2DE); bg.inputs[1].default_value = .75
t = bpy.data.texts.new("mamalyga.py"); t.write((here / "blend_tools.py").read_text(encoding="utf8")); t.use_fake_user = True; t = bpy.data.texts.new("data.json"); t.write(json.dumps({"bones": names, "skins": meta}, ensure_ascii=False, indent=1)); t.use_fake_user = True
exec(bpy.data.texts["mamalyga.py"].as_string(), globals())
t = bpy.data.texts.new("example_courier.py"); t.write((here / "blend_courier.py").read_text(encoding="utf8")); t.use_fake_user = True; exec(t.as_string(), globals()); print("пример:", check("courier"))
for f in ("kit", "skins"): t = bpy.data.texts.new(f + ".py"); t.write((here / f"blend_{f}.py").read_text(encoding="utf8")); t.use_fake_user = True; exec(t.as_string(), globals())
for f in ALL: f(); check(f.__name__)
assert not sc.collection.objects, "лишние предметы: " + str([o.name for o in sc.collection.objects])
skin("regular"); pose(); bpy.ops.wm.save_as_mainfile(filepath=str(out.resolve()), compress=True); print("сохранено", out, out.stat().st_size // 1024, "КБ, поз", len(poses()) - 1)
