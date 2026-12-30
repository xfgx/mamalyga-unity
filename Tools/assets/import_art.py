"""Готовые модели, скины и движения художника → игра (MamalygaUnity/Assets/Resources/Art, читает Gfx/Slots.cs).
usage: import_art.py <файл или папка>… [-out папка] [-all] [-only имя,имя] [-models] [-dry]      (Python 3.11, pip install bpy==4.2.* numpy pillow)
       import_art.py -base Mamalyga_World.blend Mamalyga_Characters.blend              — снять слепок исходных наборов в art_base.json
Понимает .blend, .fbx, .glb, .gltf, .obj; картинки ищет внутри файла и рядом. Имя предмета берётся из имени объекта, коллекции, родителя или файла.
То, что не менялось с исходного набора, пропускается (-all — взять всё). -models — без движений. Ничего не прислали — в игре остаётся прежняя модель."""
import bpy, sys, json, struct, pathlib, math, re, io, numpy as np
from mathutils import Matrix, Vector, Quaternion
from mathutils.bvhtree import BVHTree
from PIL import Image
here = pathlib.Path(__file__).resolve().parent; BASE = here / "art_base.json"
args = sys.argv[1:]; OUT = here.parent.parent / "MamalygaUnity/Assets/Resources/Art"; FORCE = "-all" in args; DRY = "-dry" in args; MAKE = "-base" in args; STILL = "-models" in args; ONLY = None; src = []
i = 0
while i < len(args):
    if args[i] == "-out": OUT = pathlib.Path(args[i + 1]); i += 1
    elif args[i] == "-only": ONLY = set(args[i + 1].split(",")); i += 1
    elif args[i][0] != "-": src.append(pathlib.Path(args[i]).resolve())
    i += 1
TX = "None Asphalt Concrete Plaster Brick Planks Wood Card Paint Rib Cloth Grass Soil Dirt Roof Tile Pave Rust Straw Leaf Rock Leather Bark Knit Corn Moon Siding Stone Old".split()
BONES = "Hips Spine Chest Head Belly ArmL ForeL HandL FingL ThighL ShinL FootL ArmR ForeR HandR FingR ThighR ShinR FootR".split(); PAR = [-1, 0, 1, 2, 1, 2, 5, 6, 7, 0, 9, 10, 2, 12, 13, 14, 0, 16, 17]
IDS = "regular courier customer local pigeon mamalyga cone gardener chef corn winter grandma martian influencer parcel birthday saint cauldron king".split(); EXTRA = "client lad1 lad2 lad3 baba".split()
MORE = {"MenuIdle": True, **dict.fromkeys("Idle_to_Run Run_to_Idle Run_to_Leap Land_to_Run Stumble_to_Run Stand_to_Sit Sit_to_Stand Flat_to_Run Leap_to_Tuck Tuck_to_Fall Jump_to_Fall Fall_to_Land MenuFidget_LookAround MenuFidget_Stretch MenuFidget_CheckWatch MenuFidget_Shrug MenuFidget_Wobble".split(), False)}  # движения, которых в исходном наборе не было
SEC = dict(Idle=3.14159, Run=.51502, Walk=.76624, Sneak=.76624, Fall=.83776, Hang=2.02683, Stand=3.14159, Sit=2.0944, Fly=.5712, Thrown=.5236, Push=.8976, Sad=3.14159, Ride=.69813, Balance=1.47147, Wave=3.14159, SitMug=3.14159, Stir=1.25664, Fish=3.92699, Flat=.5236)  # длина цикла в игре: в файле кадры целые, темп чуть другой
C = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]], float); C4 = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1))); Ci = C4.inverted()  # игра → Blender и обратно
LIVE = {"turnoff__street", "kvass__drink", "garage__drink", *(f"garage__drink_{i}" for i in (2, 3, 4))}  # рисует только игра: у улицы плитка повторяется и потому чётче
BIG = {"01_houses", "05_events", "04_road"}; base = json.loads(BASE.read_text(encoding="utf8")) if BASE.exists() else {}; notes = []
def note(s): notes.append(s); print("  !", s)
def plain(n): return re.sub(r"\.\d{3}$", "", n)
def srgb(c): c = np.clip(np.asarray(c, float), 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)

# ================================================================= чтение файлов
def load(f):
    e = f.suffix.lower(); bpy.ops.wm.read_factory_settings(use_empty=True)
    if e == ".blend": bpy.ops.wm.open_mainfile(filepath=str(f), use_scripts=False)
    elif e == ".fbx": bpy.ops.import_scene.fbx(filepath=str(f), use_anim=True)
    elif e in (".glb", ".gltf"): bpy.ops.import_scene.gltf(filepath=str(f))
    elif e == ".obj": bpy.ops.wm.obj_import(filepath=str(f))
    pics = {p.name.lower(): p for p in f.parent.rglob("*") if p.suffix.lower() in (".png", ".jpg", ".jpeg", ".tga", ".webp")} if e != ".blend" or any(not im.packed_file for im in bpy.data.images) else {}
    for im in bpy.data.images:  # картинка потерялась — поискать рядом по имени
        if im.source == "FILE" and not im.packed_file and not pathlib.Path(bpy.path.abspath(im.filepath)).exists():
            q = pics.get(pathlib.PureWindowsPath(im.filepath).name.lower())
            if q: im.filepath = str(q); im.reload()
            else: note(f"{f.name}: нет картинки {im.name}")
    for m in bpy.data.materials:  # FBX и OBJ без пути к картинке: взять по имени материала
        if e in (".fbx", ".obj") and m.use_nodes and not any(n.type == "TEX_IMAGE" for n in m.node_tree.nodes):
            q = next((pics[k] for k in (plain(m.name).lower() + x for x in (".png", ".jpg", ".jpeg", "_color.png", "_basecolor.png", "_albedo.png")) if k in pics), None)
            if q: t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(str(q)); m.node_tree.links.new(t.outputs[0], bsdf(m).inputs["Base Color"])
    for o in bpy.data.objects: o.hide_viewport = False
    for a in bpy.data.armatures: a.pose_position = "REST"
    for c in bpy.data.collections: c.hide_viewport = False
    def show(l): l.exclude = False; l.hide_viewport = False; [show(x) for x in l.children]
    show(bpy.context.view_layer.layer_collection); bpy.context.view_layer.update()

def bsdf(m): return next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None) if m and m.use_nodes else None
def pixels(im):
    w, h = im.size
    if not w: return None
    a = np.zeros(w * h * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(h, w, 4)
    return srgb(a) if im.is_float else a  # байтовые картинки уже в sRGB
def stamp(im): a = pixels(im); return None if a is None else [round(float(x), 3) for x in np.concatenate([a[..., :3].mean((0, 1)), a[..., :3].std((0, 1)), a[::max(1, a.shape[0] // 5), ::max(1, a.shape[1] // 5), 0][:4, :4].ravel()])]

# ================================================================= материалы
def source(m):
    """('fabric', слой) · ('glass',) · ('image', картинка, цвет вершин?, вырез?) · ('flat', цвет, цвет вершин?) · ('bake',); и сила свечения"""
    if m is None: return ("flat", (1, 1, 1, 1), True), 0
    n = plain(m.name); p = bsdf(m); glow = int(n.endswith("_GlassGlow"))  # лампы и вывески вынесены в отдельный материал
    if n in TX[1:]: return ("fabric", TX.index(n)), 0
    if n == "Plain": return ("flat", (1, 1, 1, 1), True), 0
    if n == "Glow": return ("flat", (1, 1, 1, 1), True), 1
    if n == "Glass": return ("glass", None), 0
    if p is None:
        e = next((x for x in m.node_tree.nodes if x.type == "EMISSION"), None) if m.use_nodes else None
        if e is None: return ("flat", tuple(srgb(m.diffuse_color[:3])) + (m.diffuse_color[3],), False), 0
        k, glow = e.inputs["Color"], 1
    else:
        k = p.inputs["Base Color"]; es, ec = p.inputs["Emission Strength"], p.inputs["Emission Color"]
        if es.default_value > .05 and (ec.is_linked or max(ec.default_value[:3]) > .02): glow = 1; k = ec if ec.is_linked and not k.is_linked or max(k.default_value[:3]) < .02 and not k.is_linked else k
        if p.inputs["Transmission Weight"].default_value > .5 or (not p.inputs["Alpha"].is_linked and p.inputs["Alpha"].default_value < .9): c = tuple(srgb(k.default_value[:3])); return ("glass", c + (max(.25, min(p.inputs["Alpha"].default_value, .6)),)), 0
    if not k.is_linked: return ("flat", tuple(srgb(k.default_value[:3])) + (1,), False), glow
    s = k.links[0].from_node; cut = p is not None and p.inputs["Alpha"].is_linked
    if s.type == "TEX_IMAGE" and s.image and not uvodd(s): return ("image", s.image, False, cut), glow
    if s.type in ("VERTEX_COLOR", "ATTRIBUTE"): return ("flat", (1, 1, 1, 1), True), glow
    if s.type in ("MIX", "MIX_RGB", "VECT_MATH") and getattr(s, "blend_type", getattr(s, "operation", "")) == "MULTIPLY":  # картинка × цвет вершин
        src_ = [l.links[0].from_node for l in s.inputs if l.is_linked]; im = [x for x in src_ if x.type == "TEX_IMAGE" and x.image]; vc = [x for x in src_ if x.type in ("VERTEX_COLOR", "ATTRIBUTE")]
        if len(im) == 1 and len(vc) == 1 and len(src_) == 2 and not uvodd(im[0]): return ("image", im[0].image, True, cut), glow
    return ("bake", None), glow
def uvodd(n):  # картинка наложена не простой развёрткой
    v = n.inputs["Vector"]; return n.projection != "FLAT" or (v.is_linked and not (v.links[0].from_node.type == "UVMAP" or v.links[0].from_node.type == "TEX_COORD" and v.links[0].from_socket.name == "UV"))

def bake(ob_list, size):
    """Сложные материалы (шум, градиенты, много картинок) — в одну картинку с новой развёрткой. Меняет копии объектов."""
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 1; sc.cycles.use_denoising = False; sc.render.bake.margin = 6; im = bpy.data.images.new("__bake", size, size, alpha=False); im.generated_color = (.5, .5, .5, 1)
    bpy.ops.object.select_all(action="DESELECT") if bpy.context.object is None or bpy.context.object.mode == "OBJECT" else None
    for o in ob_list: o.select_set(True); o.data.uv_layers.new(name="__art"); o.data.uv_layers.active = o.data.uv_layers["__art"]
    bpy.context.view_layer.objects.active = ob_list[0]; bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.006); bpy.ops.object.mode_set(mode="OBJECT"); done = set()
    for o in ob_list:
        if not o.data.materials: o.data.materials.append(bpy.data.materials.new("__white"))
        for m in o.data.materials:
            if m is None or m.name in done: continue
            done.add(m.name); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; p = bsdf(m); out_ = next((x for x in N if x.type == "OUTPUT_MATERIAL"), None) or N.new("ShaderNodeOutputMaterial"); e = N.new("ShaderNodeEmission")
            if p:
                b = p.inputs["Base Color"]
                if b.is_linked: L.new(b.links[0].from_socket, e.inputs[0])
                else: e.inputs[0].default_value = b.default_value
                L.new(e.outputs[0], out_.inputs[0])
            for x in N:
                if x.type == "TEX_IMAGE" and not x.inputs["Vector"].is_linked: u = N.new("ShaderNodeUVMap"); u.uv_map = next(l.name for l in o.data.uv_layers if l.name != "__art") if len(o.data.uv_layers) > 1 else "__art"; L.new(u.outputs[0], x.inputs["Vector"])
            t = N.new("ShaderNodeTexImage"); t.image = im; N.active = t; [setattr(x, "select", False) for x in N]; t.select = True
    bpy.ops.object.bake(type="EMIT", use_clear=True); bpy.ops.object.select_all(action="DESELECT"); return im

def spread(a):
    """Пустоту между кусками развёртки залить соседним цветом, чтобы издали на швы не лез чужой цвет"""
    c, w = a[..., :3], (a[..., 3:] > .5).astype(np.float32)
    if len(a) == 1: return c * w
    f = lambda x: (x[::2, ::2] + x[1::2, ::2] + x[::2, 1::2] + x[1::2, 1::2]); s = f(w); low = spread(np.concatenate([f(c * w) / np.maximum(s, 1), np.minimum(s, 1)], -1)); return c * w + (1 - w) * low.repeat(2, 0).repeat(2, 1)
def bakeskin(cs, size=1024, off=()):
    """Персонаж с процедурными материалами. Крупное — в общую картинку: цвет, рельеф ткани, тень в складках; мелочь GEODETAIL (швы, нитки) — в цвет вершин. Блеск и металл — по вершинам. off — то, что игра снимает (шапка): тень от него на голову не запекается."""
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 4; sc.cycles.use_denoising = False; sc.render.bake.margin = 3; vis = [o for o in bpy.data.objects if not o.hide_render and o not in cs]
    for o in vis: o.hide_render = True
    main = [o for o in cs if not o.name.startswith("__GEODETAIL")]; det = [o for o in cs if o not in main]; bpy.ops.object.select_all(action="DESELECT"); mats = {m.name: m for o in cs for m in o.data.materials if m}
    for o in main: o.select_set(True); o.data.uv_layers.new(name="__art"); o.data.uv_layers.active = o.data.uv_layers["__art"]
    bpy.context.view_layer.objects.active = main[0]; bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(80), island_margin=.0015); bpy.ops.object.mode_set(mode="OBJECT"); K = {}
    for o in main:  # верхняя полоска картинки остаётся белой: туда смотрит мелочь
        u = o.data.uv_layers["__art"].data; q = np.zeros(len(u) * 2); u.foreach_get("uv", q); q[1::2] *= .985; u.foreach_set("uv", q)
    for m in mats.values():
        N, L = m.node_tree.nodes, m.node_tree.links; b = bsdf(m); new = lambda t, **k: (lambda n: ([setattr(n, a, v) for a, v in k.items()], n)[1])(N.new(t))
        def put(i, to, L=L):
            if i.is_linked: L.new(i.links[0].from_socket, to)
            else: v = i.default_value; to.default_value = v if not hasattr(to.default_value, "__len__") else (tuple(v) if hasattr(v, "__len__") else (v,) * 3 + (1,))
        g = new("ShaderNodeNewGeometry"); d = new("ShaderNodeVectorMath", operation="SUBTRACT"); dot = new("ShaderNodeVectorMath", operation="DOT_PRODUCT"); dot.inputs[1].default_value = (.3, -.55, .78); L.new(d.outputs[0], dot.inputs[0]); L.new(g.outputs["Normal"], d.inputs[1]); nn = b.inputs["Normal"]; L.new(nn.links[0].from_socket if nn.is_linked else g.outputs["Normal"], d.inputs[0])
        half = new("ShaderNodeMath", operation="MULTIPLY_ADD"); half.inputs[1].default_value = half.inputs[2].default_value = .5; L.new(dot.outputs["Value"], half.inputs[0]); mix = new("ShaderNodeCombineColor"); L.new(half.outputs[0], mix.inputs[0]); put(b.inputs["Roughness"], mix.inputs[1]); put(b.inputs["Metallic"], mix.inputs[2]); ao = new("ShaderNodeAmbientOcclusion", samples=12); ao.inputs["Distance"].default_value = .11
        e = new("ShaderNodeEmission"); o_ = next(x for x in N if x.type == "OUTPUT_MATERIAL" and x.is_active_output); L.new(e.outputs[0], o_.inputs[0]); t = new("ShaderNodeTexImage"); N.active = t; K[m.name] = (e, t, b, mix, ao, put, L)
    def run(kind):
        for e, t, b, mix, ao, put, L in K.values():
            if kind == "col": put(b.inputs["Base Color"], e.inputs[0])
            else: L.new((mix if kind == "srf" else ao).outputs[0], e.inputs[0])
        im = bpy.data.images.new("__" + kind, size, size, float_buffer=True); im.generated_color = (0, 0, 0, 0); im.colorspace_settings.name = "Non-Color"
        for x in K.values(): x[1].image = im
        sets = [([o for o in cs if o not in off], off), (list(off), ())] if kind == "ao" and off else [(cs, ())]; sc.render.bake.margin = 0 if len(sets) > 1 else 3
        def bake(l, hide, **k):
            if not l: return
            for o in hide: o.hide_render = True
            bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active = l[0]; bpy.ops.object.bake(type="EMIT", **k)
            for o in hide: o.hide_render = False
        for l, h in sets: bake([o for o in l if o in main], h, target="IMAGE_TEXTURES", use_clear=False)
        a = np.zeros(size * size * 4, np.float32); im.pixels.foreach_get(a); out = [spread(a.reshape(size, size, 4))]
        for o in det:
            c = o.data.color_attributes.new("__" + kind, "FLOAT_COLOR", "CORNER"); o.data.color_attributes.active_color = c
        if det:
            for l, h in sets: bake([o for o in l if o in det], h, target="VERTEX_COLORS")
            for o in det: c = o.data.color_attributes["__" + kind]; q = np.zeros(len(c.data) * 4, np.float32); c.data.foreach_get("color", q); out.append(q.reshape(-1, 4)[:, :3])
        return out
    col, srf, ao = run("col"), run("srf"), run("ao"); done = [srgb(c) * (1 - .62 * (1 - np.clip(a[..., :1], 0, 1))) * np.clip(1 + 1.15 * (s[..., :1] * 2 - 1), .72, 1.25) for c, s, a in zip(col, srf, ao)]; a = np.ones((size, size, 4), np.float32); a[..., :3] = np.clip(done[0], 0, 1); a[int(size * .99):, :, :3] = 1
    im = bpy.data.images.new("__skin", size, size); im.pixels.foreach_set(a.ravel()); R = {}
    for o in cs:
        me = o.data; n = len(me.loops); vi = np.zeros(n, np.int32); me.loops.foreach_get("vertex_index", vi)
        if o in det: k = det.index(o) + 1; c, sf = np.clip(done[k], 0, 1), srf[k]; uv = np.tile([[.5, .996]], (n, 1))
        else: uv = np.zeros(n * 2); me.uv_layers["__art"].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2); q = np.clip((uv * size).astype(int), 0, size - 1); c = np.ones((n, 3)); sf = srf[0][q[:, 1], q[:, 0]]
        w = np.stack([np.bincount(vi, sf[:, j], len(me.vertices)) for j in (1, 2)], 1) / np.maximum(np.bincount(vi, minlength=len(me.vertices)), 1)[:, None]; w = np.stack([1 - w[:, 0], w[:, 1]], 1); R[o.name] = (c, uv, np.round(np.clip(w, 0, 1) * 20)[vi] / 20)
    for o in vis: o.hide_render = False
    return im, R
def emblem(m, rig, f, spots):
    """Впечатать картинку в ткань: spots — (x, высота, ширина, спина?) в осях скелета"""
    N, L = m.node_tree.nodes, m.node_tree.links; b = bsdf(m); base_ = b.inputs["Base Color"]; im = bpy.data.images.load(str(f)); g = N.new("ShaderNodeNewGeometry"); sn = N.new("ShaderNodeSeparateXYZ"); L.new(g.outputs["Normal"], sn.inputs[0])
    for x, z, w, back in spots:
        tc = N.new("ShaderNodeTexCoord"); tc.object = rig; p = N.new("ShaderNodeSeparateXYZ"); L.new(tc.outputs["Object"], p.inputs[0]); c = N.new("ShaderNodeCombineXYZ"); s = -1 if back else 1
        for k, (src_, a, o) in enumerate(((0, s / w, .5 - s * x / w), (2, 1 / w, .5 - z / w))): q = N.new("ShaderNodeMath"); q.operation = "MULTIPLY_ADD"; q.inputs[1].default_value = a; q.inputs[2].default_value = o; L.new(p.outputs[src_], q.inputs[0]); L.new(q.outputs[0], c.inputs[k])
        t = N.new("ShaderNodeTexImage"); t.image = im; t.extension = "CLIP"; L.new(c.outputs[0], t.inputs["Vector"]); side = N.new("ShaderNodeMath"); side.operation = "GREATER_THAN" if back else "LESS_THAN"; side.inputs[1].default_value = .1 if back else -.1; L.new(sn.outputs[1], side.inputs[0]); k = N.new("ShaderNodeMath"); k.operation = "MULTIPLY"; L.new(t.outputs["Alpha"], k.inputs[0]); L.new(side.outputs[0], k.inputs[1])
        mix = N.new("ShaderNodeMixRGB"); L.new(k.outputs[0], mix.inputs[0]); L.new(base_.links[0].from_socket, mix.inputs[1]) if base_.is_linked else setattr(mix.inputs[1], "default_value", base_.default_value); L.new(t.outputs["Color"], mix.inputs[2]); L.new(mix.outputs[0], base_)
def skinpieces(id, parts, weights):
    im, R = bakeskin([o for l in parts.values() for o, _ in l], off=[o for o, _ in parts.get("hat", ())]); d, _ = picture(id, im, 1024, False); out, total = {}, 0
    for part, l in parts.items():
        G = []
        for o, M in l:
            c, uv, sf = R[o.name]; o.data.uv_layers.active = o.data.uv_layers.get("__art") or o.data.uv_layers.active; r = rawmesh(o, M); total += len(r["p"]); li = r["li"]; w = weights(o); G.append((r["p"], r["n"], np.concatenate([c[li], np.ones(li.shape + (1,))], -1), np.concatenate([np.zeros(li.shape + (1,)), sf[li]], -1), uv[li], w[r["vi"]]))
        p, n, c, y, u, w = [np.concatenate([q[i] for q in G]).reshape(-1, q_) for i, q_ in enumerate((3, 3, 4, 3, 2, 8))]; c = np.round(np.clip(c, 0, 1) * 255).astype(np.uint8)
        row = np.ascontiguousarray(np.concatenate([np.round(p * 1e4), np.round(n * 60), c // 4, np.round(y * 255), np.round(u * 8192), w], 1).astype(np.int64)); _, first, inv = np.unique(row.view([("", row.dtype)] * row.shape[1]).ravel(), return_index=True, return_inverse=True); out[part] = [(0, p[first], n[first], c[first], y[first], u[first], w[first], inv.ravel().astype(np.int32))]
    return [(f"{id}__t", 2, d)], out, total

# ================================================================= сетка → куски
def grab(obs):
    """Копии объектов со всеми модификаторами, в мировых координатах"""
    dg = bpy.context.evaluated_depsgraph_get(); out = []
    for o in obs:
        e = o.evaluated_get(dg); me = bpy.data.meshes.new_from_object(e, preserve_all_data_layers=True, depsgraph=dg)
        for k, s in enumerate(o.material_slots):  # материал может висеть на объекте, а не на сетке
            if k < len(me.materials): me.materials[k] = s.material
        n = bpy.data.objects.new("__" + o.name, me); bpy.context.scene.collection.objects.link(n); n.matrix_world = o.matrix_world.copy()
        if not len(n.vertex_groups): [n.vertex_groups.new(name=g.name) for g in o.vertex_groups]
        n["src"] = o.name; out.append(n)
    bpy.context.view_layer.update(); return out
def colours(me):
    a = me.color_attributes.get("Col") or (me.color_attributes.active_color if len(me.color_attributes) else None)
    if a is None: return None
    c = np.zeros(len(a.data) * 4, np.float32); a.data.foreach_get("color_srgb", c); return c.reshape(-1, 4), a.domain
def rawmesh(o, M):
    """треугольники объекта: точки и нормали в осях игры (после M), развёртка, цвет, материал"""
    me = o.data; me.calc_loop_triangles(); n = len(me.loop_triangles)
    if not n: return None
    L = np.zeros(n * 3, np.int32); me.loop_triangles.foreach_get("loops", L); V = np.zeros(n * 3, np.int32); me.loop_triangles.foreach_get("vertices", V); mi = np.zeros(n, np.int32); me.loop_triangles.foreach_get("material_index", mi)
    P = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get("co", P); P = P.reshape(-1, 3); N = np.zeros(len(me.loops) * 3); me.corner_normals.foreach_get("vector", N); N = N.reshape(-1, 3); W = np.array(M @ o.matrix_world, float); R = np.linalg.inv(W[:3, :3]).T
    p = (P @ W[:3, :3].T + W[:3, 3]) @ C; nn = (N @ R.T) @ C; nn /= np.maximum(np.linalg.norm(nn, axis=1), 1e-9)[:, None]; uv = np.zeros((len(L), 2)); u = me.uv_layers.get("__art") or me.uv_layers.active
    if u: q = np.zeros(len(me.loops) * 2); u.data.foreach_get("uv", q); uv = q.reshape(-1, 2)[L]
    c = colours(me); col = np.ones((len(L), 4)) if c is None else c[0][L if c[1] == "CORNER" else V]; idx = np.arange(n * 3).reshape(-1, 3)
    if np.linalg.det(W[:3, :3]) > 0: idx = idx[:, [0, 2, 1]]  # перевод осей зеркалит, порядок вершин надо вернуть; у зеркального объекта он уже обратный
    return dict(p=p[V][idx.ravel()].reshape(-1, 3, 3), n=nn[L][idx.ravel()].reshape(-1, 3, 3), uv=uv[idx.ravel()].reshape(-1, 3, 2), c=col[idx.ravel()].reshape(-1, 3, 4), m=mi, vi=V[idx.ravel()].reshape(-1, 3), li=L[idx.ravel()].reshape(-1, 3), me=me, has=c is not None)
def mend(r):
    """Осколки развёртки: одиночные треугольники посреди гладкой поверхности, уехавшие на картинке в чужое место (видны клиньями другого цвета). Если продолжение развёртки двух и более соседей сходится — ставим треугольник на место."""
    k = np.round(r["p"], 4); u = r["uv"]; n = len(k)
    if n < 20: return 0
    pt = [[tuple(k[i, j]) for j in range(3)] for i in range(n)]; ut = [[tuple(np.round(u[i, j], 4)) for j in range(3)] for i in range(n)]; E = {}; par = list(range(n)); N = np.cross(k[:, 1] - k[:, 0], k[:, 2] - k[:, 0]); L = np.linalg.norm(N, axis=1); N /= np.maximum(L, 1e-12)[:, None]
    def find(a):
        while par[a] != a: par[a] = par[par[a]]; a = par[a]
        return a
    for i in range(n):
        for j in range(3): E.setdefault(frozenset((pt[i][j], pt[i][(j + 1) % 3])), []).append((i, j))
    same = lambda i, j, q, w: dict(zip(pt[i], ut[i])).get(pt[i][j]) == dict(zip(pt[q], ut[q])).get(pt[i][j]) and dict(zip(pt[i], ut[i])).get(pt[i][(j + 1) % 3]) == dict(zip(pt[q], ut[q])).get(pt[i][(j + 1) % 3])
    for l in E.values():
        for x in range(1, len(l)):
            if same(*l[0], *l[x]): par[find(l[0][0])] = find(l[x][0])
    root = [find(i) for i in range(n)]; size = np.bincount(root, minlength=n); done = 0
    def go(q, pts):  # продолжить развёртку треугольника q на точки
        a = np.c_[k[q], np.zeros(3)]; e1, e2 = k[q, 1] - k[q, 0], k[q, 2] - k[q, 0]; g = np.array([[e1 @ e1, e1 @ e2], [e1 @ e2, e2 @ e2]]); d = np.linalg.det(g)
        if abs(d) < 1e-14: return None
        v = pts - k[q, 0]; w = np.linalg.solve(g, np.stack([v @ e1, v @ e2])); return u[q, 0] + w[0][:, None] * (u[q, 1] - u[q, 0]) + w[1][:, None] * (u[q, 2] - u[q, 0])
    for _ in range(3):
        todo = []
        for i in range(n):
            if size[root[i]] > 6 or L[i] < 1e-9: continue
            v = [go(q, k[i]) for j in range(3) for q, w in E[frozenset((pt[i][j], pt[i][(j + 1) % 3]))] if q != i and size[root[q]] > 40 and N[i] @ N[q] > .7]; v = [x for x in v if x is not None]
            if len(v) >= 2 and max(np.abs(v[0] - x).max() for x in v) < .004: todo.append((i, np.mean(v, 0)))
        if not todo: break
        for i, x in todo: u[i] = x; q = next(q for j in range(3) for q, w in E[frozenset((pt[i][j], pt[i][(j + 1) % 3]))] if q != i and size[root[q]] > 40); root[i] = root[q]; done += 1
    return done
def sheets(r):
    """тонкие листы, ткань, трава: дублировать изнанку. Коробки и наклейки на стенах не трогаем"""
    F = r["vi"]; n = len(F); key = np.round(r["p"].reshape(-1, 3) * 2000).astype(np.int64); _, w = np.unique(key, axis=0, return_inverse=True); W = w.ravel().reshape(-1, 3); par = np.arange(W.max() + 1)
    def find(a):
        while True:
            b = par[a]
            if (b == a).all(): return a
            par[a] = par[b]; a = par[b]
    for _ in range(64):
        a, b, c = find(W[:, 0]), find(W[:, 1]), find(W[:, 2]); lo = np.minimum(np.minimum(a, b), c)
        if (a == lo).all() and (b == lo).all() and (c == lo).all(): break
        for x in (a, b, c): np.minimum.at(par, x, lo)
    comp = np.unique(find(W[:, 0]), return_inverse=True)[1].ravel(); fn = np.cross(r["p"][:, 1] - r["p"][:, 0], r["p"][:, 2] - r["p"][:, 0]); ar = np.linalg.norm(fn, axis=1); k = comp.max() + 1; S = np.stack([np.bincount(comp, fn[:, i], k) for i in range(3)], 1); A = np.bincount(comp, ar, k); f = np.linalg.norm(S, axis=1) / np.maximum(A, 1e-12); thin = (f > .5) & ~((f > .995) & (A > 5));  # большая ровная плоскость — стена, сквозь неё с изнанки смотрит камера
    pick = np.nonzero(thin[comp])[0]
    if not len(pick): return
    ok = ar > 1e-10; T = BVHTree.FromPolygons([Vector(x) for x in r["p"].reshape(-1, 3)], [tuple(range(q * 3, q * 3 + 3)) for q in range(n) if ok[q]]); back = []
    for q in pick:
        if not ok[q]: continue
        u = fn[q] / ar[q]; m = r["p"][q].mean(0)
        if T.ray_cast(Vector(m - u * 1e-3), Vector(-u), .07)[0] is None: back.append(q)
    if back:
        b = np.array(back)
        for k_ in ("p", "n", "uv", "c", "vi"): x = r[k_][b][:, [0, 2, 1]]; r[k_] = np.concatenate([r[k_], -x if k_ == "n" else x])
        r["m"] = np.concatenate([r["m"], r["m"][b]])

pics = {}
def picture(name, im, size, cut, q=91):
    """картинка → JPG или PNG, стороны степень двойки, не больше size"""
    a = pixels(im)
    if a is None: note(f"{name}: картинка {im.name} пустая"); a = np.full((4, 4, 4), .7, np.float32)
    x = Image.fromarray(np.round(np.clip(a[::-1], 0, 1) * 255).astype(np.uint8), "RGBA"); f = lambda v: min(size, 2 ** max(2, round(math.log2(max(4, v))))); w, h = f(x.width), f(x.height); cut = cut and np.asarray(x)[..., 3].min() < 100
    if (w, h) != x.size: x = x.resize((w, h), Image.LANCZOS if x.width > 128 else Image.NEAREST)
    b = io.BytesIO()
    if cut: x.save(b, "PNG", optimize=True)
    else: x.convert("RGB").save(b, "JPEG" if w > 128 else "PNG", **(dict(quality=q, subsampling=0 if q > 88 else 2, optimize=True) if w > 128 else {}))
    return b.getvalue(), cut

def pieces(id, parts, size, limit, weights=None):
    """parts: {имя: [(копия объекта, матрица)]} → (картинки, {имя: куски})"""
    every = [o for l in parts.values() for o, _ in l]; kinds = {m.name if m else None: source(m) for o in every for m in (list(o.data.materials) or [None])}; ims = {k[0][1].name for k in kinds.values() if k[0][0] == "image"}
    if any(k[0][0] == "bake" for k in kinds.values()) or len(ims) > 3:
        own = [o for o in every if any(kinds[m.name if m else None][0][0] in ("bake", "image", "flat") and not plain(m.name if m else "") in ("Plain", "Glow") for m in (list(o.data.materials) or [None]))]; print(f"    {id}: запекаю {len(own)} объектов в одну картинку"); im = bake(own, size)
        for o in own: o["baked"] = 1
    else: im = None
    tex, names, out, total = {}, [], {}, 0
    def slot(image, cut):
        k = image.name
        if k not in tex: d, cut = picture(id, image, size, cut, 91 if weights else 86); nm = f"{id}__{'t' if not tex else 't' + str(len(tex) + 1)}"; tex[k] = len(names); names.append((nm, cut, d))
        return tex[k]
    for part, l in parts.items():
        G = {}
        for o, M in l:
            r = rawmesh(o, M)
            if r is None: continue
            if weights is None: nm_ = mend(r); nm_ and print(f"  {o.name}: осколков развёртки на место {nm_}"); sheets(r)
            mats = list(o.data.materials) or [None]; r["m"] = np.minimum(r["m"], len(mats) - 1); w = weights(o) if weights else None
            for k in np.unique(r["m"]):
                f = r["m"] == k; s, glow = kinds[mats[k].name if mats[k] else None]; n = int(f.sum()); c = r["c"][f].copy(); lay = np.zeros((n, 3, 3)); lay[..., 0] = glow; lay[..., 2] = 1
                if o.get("baked"): s = ("image", im, False, False)
                if s[0] == "fabric":
                    p, u = r["p"][f], r["uv"][f]; fn = np.abs(r["n"][f].sum(1)); ax = np.where((fn[:, 1] > fn[:, 0]) & (fn[:, 1] > fn[:, 2]), 1, np.where(fn[:, 0] > fn[:, 2], 0, 2)); q = np.where((ax == 1)[:, None, None], p[:, :, [0, 2]], np.where((ax == 0)[:, None, None], p[:, :, [2, 1]], p[:, :, [0, 1]])); dq, du = q - q[:, :1], u - u[:, :1]
                    a = (dq ** 2).sum((1, 2)); s1, s2 = (dq * du).sum((1, 2)), (dq[..., ::-1] * du).sum((1, 2)); e1, e2 = [((du - dq_ * (s_ / np.maximum(a, 1e-12))[:, None, None]) ** 2).sum((1, 2)) for dq_, s_ in ((dq, s1), (dq[..., ::-1], s2))]; rep = np.sqrt((du ** 2).sum((1, 2)) / np.maximum(a, 1e-12)); rep = np.where(rep < 1e-4, 1, np.clip(rep, .05, 40)); rep = np.where(np.abs(rep * 100 - np.round(rep * 100)) < .02, np.round(rep, 2), rep)
                    lay[..., 1] = s[1]; lay[..., 2] = np.where(e2 < e1 * .5, -rep, rep)[:, None]; t = -1
                elif s[0] == "glass": t = -2; c = c if s[1] is None else np.broadcast_to(np.array(s[1]), c.shape)
                elif s[0] == "image": t = slot(s[1], s[3]); c = c if s[2] else np.ones_like(c)
                else: t = -1; c = c * np.array(s[1]) if s[2] and r["has"] else np.broadcast_to(np.array(s[1]), c.shape)
                G.setdefault(t, []).append((r["p"][f], r["n"][f], c, lay, r["uv"][f], w[r["vi"][f]] if w is not None else None)); total += n
        P = []
        for t, x in sorted(G.items(), key=lambda q: q[0]):
            p, n, c, y, u = [np.concatenate([q[i] for q in x]).reshape(-1, q_) for i, q_ in enumerate((3, 3, 4, 3, 2))]; w = np.concatenate([q[5] for q in x]).reshape(-1, 8) if weights else None; c = np.round(np.clip(c, 0, 1) * 255).astype(np.uint8)
            if t != -2: c[:, 3] = 255
            row = np.concatenate([np.round(p * 1e4), np.round(n * 200), c, np.round(y * 1e3)] + ([np.round(u * 8192)] if t >= 0 else []) + ([w] if weights else []), 1).astype(np.int64); row = np.ascontiguousarray(row); _, first, inv = np.unique(row.view([("", row.dtype)] * row.shape[1]).ravel(), return_index=True, return_inverse=True)
            P.append((t, p[first], n[first], c[first], y[first], u[first], w[first] if weights else None, inv.ravel().astype(np.int32)))
        if P: out[part] = P
    if limit and total > limit * 1.6: note(f"{id}: {total} треугольников при лимите {limit}")
    return names, out, total
def write(id, names, parts):
    b = bytearray(struct.pack("<2i", 0x32414D4D, len(names)))
    def s(x): x = x.encode(); return struct.pack("<i", len(x)) + x
    for n, cut, _ in names: b += s(n) + struct.pack("<i", int(cut))
    b += struct.pack("<i", len(parts))
    for part, P in parts.items():
        b += s(part) + struct.pack("<i", len(P))
        for t, p, n, c, y, u, w, T in P:
            if t >= 0 and names[t][1] == 2:  # персонаж: точки и развёртка в 16 бит, слой — байты «свечение, блеск, металл»
                lo, sz = p.min(0), np.maximum(p.max(0) - p.min(0), 1e-6); b += struct.pack("<4i", t, 8 + int(w is not None) + 4 * (len(p) < 65536), len(p), len(T)) + np.concatenate([lo, sz]).astype("<f4").tobytes() + np.round((p - lo) / sz * 65535).astype("<u2").tobytes() + np.round(np.clip(n, -1, 1) * 127).astype(np.int8).tobytes() + c.tobytes() + np.round(np.clip(y, 0, 1) * 255).astype(np.uint8).tobytes() + np.round(np.clip(u, 0, 1) * 65535).astype("<u2").tobytes()
                b += (w.astype(np.uint8).tobytes() if w is not None else b"") + T.astype("<u2" if len(p) < 65536 else "<i4").tobytes(); continue
            y = y.astype("<f4"); one = bool((y == y[0]).all()); small = len(p) < 65536; b += struct.pack("<4i", t, int(w is not None) + 2 * one + 4 * small, len(p), len(T)) + p.astype("<f4").tobytes() + np.round(np.clip(n, -1, 1) * 127).astype(np.int8).tobytes() + c.tobytes() + (y[:1] if one else y).tobytes()
            if t >= 0: b += u.astype("<f4").tobytes()
            if w is not None: b += w.astype(np.uint8).tobytes()
            b += T.astype("<u2" if small else "<i4").tobytes()
    if DRY: return
    OUT.mkdir(parents=True, exist_ok=True); [f.unlink() for f in OUT.glob(f"{id}__t*.bytes")]; (OUT / f"{id}.bytes").write_bytes(b); [(OUT / f"{n}.bytes").write_bytes(d) for n, _, d in names]

# ================================================================= слепок: менялся ли объект
def prints(o):
    """размер, площадь, цвет, материалы — одинаковы в .blend и в FBX"""
    r = rawmesh(o, Matrix.Identity(4))
    if r is None: return None
    p = r["p"]; e = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]); a = np.linalg.norm(e, axis=1) / 2; A = a.sum(); m = p.mean(1); q = p.reshape(-1, 3); lo = q.min(0); mid = (m * a[:, None]).sum(0) / max(A, 1e-9); sp = np.sqrt((((m - mid) ** 2) * a[:, None]).sum(0) / max(A, 1e-9)); col = (r["c"][..., :3].mean(1) * a[:, None]).sum(0) / max(A, 1e-9); u = r["uv"]; d1, d2 = u[:, 1] - u[:, 0], u[:, 2] - u[:, 0]; ua = np.abs(d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]).sum() / 2
    return dict(t=len(p), v=[round(float(x), 4) for x in (*(q.max(0) - lo), *(mid - lo), *sp, math.sqrt(A))], c=[round(float(x), 3) for x in col], u=round(math.sqrt(float(ua)), 3), m=sorted({plain(m.name) for m in o.data.materials if m}))
def same(a, b): return a and b and a["t"] == b["t"] and a["m"] == b["m"] and max(abs(x - y) for x, y in zip(a["v"], b["v"])) < 2e-3 + 1e-3 * max(b["v"]) and max(abs(x - y) for x, y in zip(a["c"], b["c"])) < .012 and abs(a["u"] - b["u"]) < .01 + .01 * b["u"]

# ================================================================= предметы и места
def skip(o): return o.name.startswith(("TEXT", "title_", "HERO_1.67", "__")) or o.type not in ("MESH", "CURVE", "FONT", "SURFACE", "META")
def world(f):
    O = base["objects"]; owner = {p["name"]: i for i, x in O.items() for p in x["parts"]}; found = {}
    def look(o):
        """(предмет, часть) по имени объекта, родителей, коллекций, файла"""
        n = plain(o.name)
        if n in owner: return owner[n], n
        if n in O: return n, n
        up = o.parent; path = []
        while up: path.append(plain(up.name).replace("__root", "").replace("__at", "")); up = up.parent
        path += [plain(c.name) for c in o.users_collection] + [plain(f.stem)]; low = n.lower().replace(" ", "_").replace("-", "_")
        for q in path:
            if q in O: return q, None
            if q in owner: return owner[q], q
        best = max((i for i in list(owner) + list(O) if low.startswith(i.lower())), key=len, default=None)
        return (owner.get(best, best), best) if best else (None, None)
    for o in bpy.data.objects:
        if skip(o) or any(m.type == "ARMATURE" for m in o.modifiers): continue
        i, p = look(o)
        if i is None: note(f"{f.name}: не понял, что это: {o.name}"); continue
        found.setdefault(i, []).append((o, p))
    for id, l in found.items():
        if ONLY and id not in ONLY: continue
        x = O[id]; B = {p["name"]: p for p in x["parts"]}; cs = grab([o for o, _ in l]); by = {}
        for (o, p), c in zip(l, cs): by.setdefault(p if p in B else None, []).append((c, o))
        for p in [p for p in by if p in LIVE or p and "Glass" in B[p]["print"]["m"]]: del by[p]  # стекло, вода и напитки живые: уровень, наклон и прозрачность считает игра
        if not by: continue
        if not FORCE:
            for p in list(by):
                if p and len(by[p]) == 1 and same(prints(by[p][0][0]), B[p]["print"]): del by[p]
            if not by: continue
        P = np.concatenate([(np.array([(c.matrix_world @ Vector(v))[:] for v in c.bound_box]) @ C) for c in cs]); lo, hi = P.min(0), P.max(0); blo, bhi = map(np.array, (x["lo"], x["hi"])); full = set(B) <= {p for _, p in l} or not x["scene"]
        # где у присланного предмета начало координат: выбираем то, при котором он совпадает с прежним
        names = [o for o in bpy.data.objects if plain(o.name) in (id, id + "__root", id + "__at")]; cand = [np.array(o.matrix_world.translation) @ C for o in names if x["scene"] == (plain(o.name) == id + "__root") or o.type == "EMPTY"] + [np.zeros(3), np.array(x["at"])]; diag = np.linalg.norm(bhi - blo)
        if x["scene"] and not full:  # прислали только часть места: сравниваем по этим частям
            q = [B[p] for p in {p for _, p in l} if p in B]
            if q: blo, bhi = np.min([p["lo"] for p in q], 0), np.max([p["hi"] for p in q], 0)
        off = lambda a: np.linalg.norm((lo + hi) / 2 - a - (blo + bhi) / 2) + abs(lo[1] - a[1] - blo[1]); at = min(cand, key=off)
        if off(at) > .3 * diag: at = np.array([(lo[0] + hi[0] - blo[0] - bhi[0]) / 2, lo[1] - blo[1], (lo[2] + hi[2] - blo[2] - bhi[2]) / 2]); note(f"{id}: опора не на месте, поставил по прежним границам")
        k = (hi - lo) / np.maximum(bhi - blo, .02)
        if (id != "bus") and (k.max() > 1.35 or k[np.array(bhi - blo) > .1].min() < .7): note(f"{id}: размер отличается от прежнего: ×{k[0]:.2f} ×{k[1]:.2f} ×{k[2]:.2f} (ширина, высота, глубина)")
        T0 = Matrix.Translation(Vector((C @ -at)[:])); parts = {}; first = next((p["name"] for p in x["parts"] if p["still"]), x["parts"][0]["name"])
        for p, cl in by.items():
            name = p or first
            if p is None and x["scene"]: note(f"{id}: лишние части {', '.join(o.name for _, o in cl[:4])} прикреплены к {first}")
            G = C4 @ Matrix(B[name]["m"]) @ Ci if x["scene"] and not B[name]["still"] else Matrix.Identity(4)
            parts.setdefault(name, []).extend((c, G.inverted() @ T0) for c, _ in cl)
        names_, out, n = pieces(id, parts, 1024 if x["group"] in BIG or diag > 6 else 512, x["limit"])
        write(id, names_, out); print(f"  {id}: частей {len(out)}, треугольников {n}, картинок {len(names_)}")
        for c in cs: bpy.data.objects.remove(c, do_unlink=True)

# ================================================================= персонажи и движения
def cast(f):
    rigs = [o for o in bpy.data.objects if o.type == "ARMATURE" and {"Hips", "Spine", "Head"} <= {plain(b.name) for b in o.data.bones}]
    for rig in rigs:
        n = plain(rig.name); id = rig.get("character") or next((i for i in IDS + EXTRA if n.lower() in (i, "rig_" + i)), None) or next((i for i in IDS + EXTRA if f.stem.lower() == i), None)
        if id is None: note(f"{f.name}: скелет {n} — непонятно, чей он"); continue
        if f.stem.startswith("_all"): continue
        if ONLY and id not in ONLY: continue
        obs = [o for o in bpy.data.objects if o.type == "MESH" and (o.parent == rig or any(m.type == "ARMATURE" and m.object == rig for m in o.modifiers)) and not re.search(r"_face$|_mouth", plain(o.name), re.I)]; B = base["cast"].get(id, {})
        if not obs: continue  # только скелет с движениями
        cs = grab(obs); new = [c for c in cs if not same(prints(c), B.get(plain(c["src"])))] ; pic = {plain(im.name): stamp(im) for c in cs for m in c.data.materials if m and m.use_nodes for im in [x.image for x in m.node_tree.nodes if x.type == "TEX_IMAGE" and x.image]}
        fresh = [k for k, v in pic.items() if v and max(abs(a - b) for a, b in zip(v, base["pics"].get(k, [9] * 99))) > .012]
        if not (FORCE or new or fresh or len(cs) != len(B)): [bpy.data.objects.remove(c, do_unlink=True) for c in cs]; continue
        W = rig.matrix_world.inverted(); head = np.array(rig.data.bones["Head"].head_local) @ C; ref = np.array(base["rest"]); err = max(np.linalg.norm(np.array(rig.data.bones[b].head_local) @ C - ref[i]) for i, b in enumerate(BONES) if b in rig.data.bones)
        if err > .004: note(f"{id}: суставы сдвинуты на {err * 100:.1f} см — игра считает по прежним")
        hats = [c for c in cs if re.search(r"_hat(__Head)?$|_(flaps|furhat|drip|ladle|lamp|silk|sprout|steam|wire|marks)__Head$|^mamalyga_cream__Head$", plain(c["src"]), re.I)]; parts = {"skin": [(c, W) for c in cs if c not in hats]}
        if hats: parts["hat"] = [(c, Matrix.Translation(Vector((C @ -ref[3])[:])) @ W) for c in hats]
        def weights(o):
            g = {v.index: BONES.index(plain(v.name)) for v in o.vertex_groups if plain(v.name) in BONES}; m = re.search(r"__(\w+)$", plain(o["src"])); lone = BONES.index(m[1]) if m and m[1] in BONES else 2; w = np.zeros((len(o.data.vertices), 8), np.uint8); lost = 0
            for v in o.data.vertices:
                q = sorted(((e.weight, g[e.group]) for e in v.groups if e.group in g and e.weight > 1e-3), reverse=True)[:4]
                if not q: q = [(1, lone)]; lost += 1
                s = sum(a for a, _ in q); k = [int(round(a / s * 255)) for a, _ in q]; k[0] += 255 - sum(k)
                for j, ((_, b), a) in enumerate(zip(q, k)): w[v.index, j] = b; w[v.index, 4 + j] = a
            if lost and len(g): note(f"{id}: у {plain(o['src'])} {lost} вершин без костей, повесил на {BONES[lone]}")
            return w
        if id == "regular" and (sh := next((c for c in cs if plain(c["src"]) == "regular_Shirt"), None)) and (q := bsdf(sh.data.materials[0])) and q.inputs["Base Color"].is_linked: emblem(sh.data.materials[0], rig, here / "print_mamalyga.png", [(0, .925, .205, True), (-.062, .945, .092, False)])  # фирменная мамалыга на спине и на груди
        hard = any(source(m)[0][0] == "bake" for c in cs for m in c.data.materials); names, out, n = skinpieces("skin_" + id, parts, weights) if hard else pieces("skin_" + id, parts, 1024 if id not in EXTRA else 512, 32000, weights)
        if hard and n > 60000: note(f"{id}: {n} треугольников, это много для телефона")
        if "hat" in out: out["hat"] = [(t, p, nn, c, y, u, None, T) for t, p, nn, c, y, u, _, T in out["hat"]]
        write("skin_" + id, names, out); print(f"  персонаж {id}: треугольников {n}, картинок {len(names)}, новое: {', '.join([plain(c['src']) for c in new] + fresh)[:160] or 'всё'}"); [bpy.data.objects.remove(c, do_unlink=True) for c in cs]
    moves(rigs, f) if rigs and bpy.data.actions and not STILL else None
def sample(rig, a, times):
    sc = bpy.context.scene; rest = {b: rig.data.bones[b].matrix_local.copy() for b in BONES}; hd = {b: Ci @ rest[b].translation for b in BONES}; out = np.zeros((len(times), 79)); rig.animation_data_create(); rig.animation_data.action = a
    for k, t in enumerate(times):
        sc.frame_set(math.floor(t), subframe=t % 1); W = [Ci @ (rig.pose.bones[b].matrix @ rest[b].inverted()) @ C4 @ Matrix.Translation(hd[b]) for b in BONES]; out[k, :3] = (W[0].translation - hd["Hips"])[:]
        for j in range(19):
            q = ((W[PAR[j]].inverted() @ W[j]) if PAR[j] >= 0 else W[j]).to_quaternion(); q = np.array((q.x, q.y, q.z, q.w)); p = out[k - 1, 3 + j * 4:7 + j * 4]; out[k, 3 + j * 4:7 + j * 4] = -q if k and p @ q < 0 else q
    return out
def moves(rigs, f):
    known = base["clips"]; clean = {}
    for a in bpy.data.actions:
        n = plain(a.name).split("|")[-1]; n = plain(n); c = n.split("__")[0]; m = {k.lower(): k for k in (*known, *MORE)}
        if c.lower() in m: clean[m[c.lower()] + n[len(c):].lower()] = a
        else: note(f"{f.name}: движение {a.name} игре не знакомо")
    if ONLY: clean = {k: a for k, a in clean.items() if k in ONLY}
    if not clean: return
    rig = next((r for r in rigs if r.get("character") == "regular"), rigs[0]); keep = rig.matrix_world.copy(); hidden = [o for o in bpy.data.objects if o.type == "MESH"]
    for o in hidden: o.hide_viewport = True
    for r in rigs: r.data.pose_position = "POSE" if r.data == rig.data else "REST"
    for r in rigs:
        if r != rig: r.hide_viewport = True
        for b in r.pose.bones: b.matrix_basis = Matrix.Identity(4)
    fps = bpy.context.scene.render.fps / bpy.context.scene.render.fps_base; got = readmoves(); new = []
    for n, a in sorted(clean.items()):
        for b in rig.pose.bones: b.matrix_basis = Matrix.Identity(4)
        lo, hi = a.frame_range; F = max(1, round((hi - lo) / fps * 30)); times = lo + np.arange(F + 1) * (hi - lo) / F; b = known.get(n); top = n.split("__")[0]
        if b and not FORCE and b["n"] == F + 1:
            pick = sample(rig, a, times[np.array(b["at"])])
            if np.abs(np.abs(pick) - np.abs(np.array(b["v"]))).max() < .012: continue
        rate = 60 if F <= 31 else 30  # быстрое — вдвое чаще
        if rate == 60: times = lo + np.arange(F * 2 + 1) * (hi - lo) / F / 2
        q = sample(rig, a, times); loop = a.use_cyclic or (MORE[top] if top in MORE else known[top]["loop"])
        if loop and np.abs(np.abs(q[0]) - np.abs(q[-1])).max() > .03: note(f"движение {n}: первый и последний кадр цикла не сходятся, свёл сам"); k = np.linspace(0, 1, min(6, len(q)))[1:, None]; z = q[0].copy(); z[3:] *= np.where((q[-1, 3:] * q[0, 3:]).reshape(19, 4).sum(1) < 0, -1, 1).repeat(4); q[-len(k):] = q[-len(k):] * (1 - k) + z * k
        got[n] = (loop, rate, SEC.get(top, F / 30) if loop else F / 30, q); new.append(n)
    for o in hidden: o.hide_viewport = False
    for r in rigs: r.data.pose_position = "REST"; r.hide_viewport = False
    print(f"  движений: {len(new)} — {', '.join(new)[:300]}") if new else None
    if new and not DRY: writemoves(got)
def readmoves():
    f = OUT / "anims.bytes"; out = {}
    if not f.exists(): return out
    b = f.read_bytes(); n, o = struct.unpack_from("<i", b)[0], 4
    for _ in range(n): l = struct.unpack_from("<i", b, o)[0]; name = b[o + 4:o + 4 + l].decode(); o += 4 + l; loop, F, rate, sec = struct.unpack_from("<3if", b, o); o += 16; h = np.frombuffer(b, "<f4", F * 3, o).reshape(F, 3); o += F * 12; q = np.frombuffer(b, "<i2", F * 76, o).reshape(F, 76) / 32767; o += F * 152; out[name] = (bool(loop), rate, sec, np.concatenate([h, q], 1))
    return out
def writemoves(d):
    b = bytearray(struct.pack("<i", len(d)))
    for n, (loop, rate, sec, q) in sorted(d.items()): x = n.encode(); b += struct.pack("<i", len(x)) + x + struct.pack("<3if", int(loop), len(q), rate, sec) + q[:, :3].astype("<f4").tobytes() + np.round(np.clip(q[:, 3:], -1, 1) * 32767).astype("<i2").tobytes()
    OUT.mkdir(parents=True, exist_ok=True); (OUT / "anims.bytes").write_bytes(b)

def fabrics():
    """перерисованные общие материалы (Brick, Wood…) меняются сразу во всей игре"""
    for im in bpy.data.images:
        n = plain(im.name); n = pathlib.PurePath(n).stem
        if n in TX[1:] and n in base["pics"] and (s := stamp(im)) and max(abs(a - b) for a, b in zip(s, base["pics"][n])) > .02 and not (ONLY and n not in ONLY):
            d, _ = picture(n, im, 512, False); print(f"  материал {n}: новая картинка"); DRY or (OUT.mkdir(parents=True, exist_ok=True), (OUT / f"fabric_{TX.index(n)}.bytes").write_bytes(d))

# ================================================================= слепок исходных наборов
def makebase():
    J = dict(objects={}, cast={}, pics={}, clips={}); wf, cf = src; load(wf); info = json.loads(bpy.data.texts["objects.json"].as_string()); r4 = lambda v: [round(float(x), 4) for x in v]
    for it in info:
        obs = [o for o in bpy.data.collections[it["id"]].objects if o.type == "MESH" and not o.name.startswith("TEXT")]; root = bpy.data.objects.get(it["id"] + "__root"); at = np.array((root or next((o for o in obs if o.name == it["id"]), obs[0])).matrix_world.translation) @ C; cs = grab(obs); L, H, parts = [], [], []
        for o, c in zip(obs, cs):
            M = Matrix.Translation(Vector((C @ -at)[:])); p = np.array([(M @ c.matrix_world @ Vector(v))[:] for v in c.bound_box]) @ C; lo, hi = p.min(0), p.max(0); L.append(lo); H.append(hi); m = Ci @ (M @ o.matrix_world) @ C4; still = max(abs(m[i][j] - (i == j)) for i in range(4) for j in range(4)) < 1e-5
            parts.append(dict(name=o.name, still=still, lo=r4(lo), hi=r4(hi), print=prints(c), **({} if still else dict(m=[r4(x) for x in m]))))
        J["objects"][it["id"]] = dict(group=it["group"], scene=it["scene"], limit=max(300, int(it["tris"] * 1.5 / 50 + 1) * 50), at=r4(at), lo=r4(np.min(L, 0)), hi=r4(np.max(H, 0)), parts=parts); [bpy.data.objects.remove(c, do_unlink=True) for c in cs]
    J["pics"].update({im.name: stamp(im) for im in bpy.data.images if im.name in TX}); load(cf); rigs = [o for o in bpy.data.objects if o.type == "ARMATURE"]; J["rest"] = [r4(np.array(rigs[0].data.bones[b].head_local) @ C) for b in BONES]
    for r in rigs: cs = grab([o for o in r.children if o.type == "MESH" and not o.name.lower().endswith("_face")]); J["cast"][r["character"]] = {plain(c["src"]): prints(c) for c in cs}; [bpy.data.objects.remove(c, do_unlink=True) for c in cs]
    J["pics"].update({im.name: stamp(im) for im in bpy.data.images}); rig = next(r for r in rigs if r["character"] == "regular")
    for r in rigs: r.data.pose_position = "POSE"; r.hide_viewport = r != rig
    for o in bpy.data.objects:
        if o.type == "MESH": o.hide_viewport = True
    for a in bpy.data.actions: lo, hi = a.frame_range; F = int(hi - lo); k = sorted({0, F // 4, F // 2, F * 3 // 4, F}); J["clips"][a.name] = dict(loop=a.use_cyclic, n=F + 1, at=k, v=[[round(float(x), 3) for x in q] for q in sample(rig, a, lo + np.array(k))])
    BASE.write_text(json.dumps(J, ensure_ascii=False, separators=(",", ":")), encoding="utf8"); print("слепок:", len(J["objects"]), "предметов,", len(J["cast"]), "персонажей,", len(J["clips"]), "движений,", BASE.stat().st_size // 1024, "КБ")

if __name__ == "__main__":
    if MAKE: makebase(); sys.exit()
    files = [f for s in src for f in ([s] if s.is_file() else sorted(p for p in s.rglob("*") if p.suffix.lower() in (".blend", ".fbx", ".glb", ".gltf", ".obj")))]
    for f in files:
        print(f.name); load(f); fabrics(); cast(f); world(f)
    if not DRY and OUT.exists(): print(f"\nв игре: {len(list(OUT.glob('*.bytes')))} файлов, {sum(f.stat().st_size for f in OUT.glob('*.bytes')) / 1048576:.1f} МБ")
    if notes: print("\nПроверить:"); [print(" -", n) for n in dict.fromkeys(notes)]
