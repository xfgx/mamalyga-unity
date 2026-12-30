"""Весь мир игры для художника: дома, зелень, предметы, дорога, места, препятствия, животные, машины — один .blend с упакованными текстурами, FBX по одному, картинки-каталог и список.
usage: dotnet run -c Release --project Tools/Preview -- -world -out dump -startlevel 3
       export_world.py <tex.bytes> <dump> <папка> blend|fbx|cards [номер/всего]   (Python 3.11, pip install bpy==4.2.* numpy pillow)
blend пишет Mamalyga_World.blend, textures/ и objects.json; fbx и cards — после blend, их можно делить: 1/4, 2/4…"""
import bpy, sys, json, struct, pathlib, math, numpy as np
from mathutils import Matrix, Vector
texf, dump, out, what = pathlib.Path(sys.argv[1]).resolve(), pathlib.Path(sys.argv[2]).resolve(), pathlib.Path(sys.argv[3]).resolve(), sys.argv[4]; part, parts = map(int, (sys.argv[5] if len(sys.argv) > 5 else "1/1").split("/")); here = pathlib.Path(__file__).parent
MAIN = out / "Mamalyga_World.blend"; TEX, FBX, CARD = out / "textures", out / "FBX", out / "preview"
for d in (out, TEX, FBX, CARD): d.mkdir(parents=True, exist_ok=True)
TX = "None Asphalt Concrete Plaster Brick Planks Wood Card Paint Rib Cloth Grass Soil Dirt Roof Tile Pave Rust Straw Leaf Rock Leather Bark Knit Corn Moon Siding Stone Old".split()
SIZE = [1, 3.4, 3.6, 3.0, 2.0, 1.7, 1.3, .9, 1.6, 1.7, .42, 2.4, 5.5, 3.6, 2.6, 2.0, 2.4, 2.2, 1.8, 1.7, 3.2, .5, 1.3, .36, .55, 6.0, 2.0, 2.3, 3.6]
C = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]], float); C4 = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # игра → Blender
GROUP = {"01_houses": "Дома и постройки", "02_nature": "Зелень, камни, небо", "03_yard": "Двор, стройка, парк, рынок", "04_road": "Дорога", "05_events": "Места, куда герой заходит", "06_obstacles": "Препятствия на дороге", "07_transport_animals": "Животные и машины", "08_items": "Предметы", "09_finale_chaos": "Финиш и внезапности"}

# ---------------------------------------------------------------- материалы
def materials():
    b = texf.read_bytes(); n, s = struct.unpack_from("<2i", b, 0); o = 8; M = {}
    def mat(name, im, glow=0, alpha=False):
        m = bpy.data.materials.new(name); m.use_nodes = True; m.use_fake_user = True; N, L = m.node_tree.nodes, m.node_tree.links; p = next(x for x in N if x.type == "BSDF_PRINCIPLED"); p.inputs["Roughness"].default_value = .75; p.inputs["Specular IOR Level"].default_value = .25
        v = N.new("ShaderNodeVertexColor"); v.layer_name = "Col"; v.location = (-900, 100); src = v.outputs[0]
        if im: t = N.new("ShaderNodeTexImage"); t.image = im; t.name = "Tex"; t.location = (-900, 400); x = N.new("ShaderNodeVectorMath"); x.operation = "MULTIPLY"; x.location = (-560, 260); L.new(t.outputs[0], x.inputs[0]); L.new(v.outputs[0], x.inputs[1]); y = N.new("ShaderNodeVectorMath"); y.operation = "MULTIPLY"; y.inputs[1].default_value = (4.59,) * 3; y.location = (-340, 260); L.new(x.outputs[0], y.inputs[0]); src = y.outputs[0]  # в игре цвет × картинка × 2 без перевода в линейный цвет, отсюда 2^2.2
        L.new(src, p.inputs["Base Color"])
        if glow: L.new(src, p.inputs["Emission Color"]); p.inputs["Emission Strength"].default_value = glow
        if alpha: L.new(v.outputs[1], p.inputs["Alpha"]); m.surface_render_method = "BLENDED"; m.use_backface_culling = False
        M[name] = m; return m
    for i in range(n):
        l = struct.unpack_from("<i", b, o)[0]; d = b[o + 4:o + 4 + l]; o += 4 + l; f = TEX / (TX[i + 1] + (".png" if d[:4] == b"\x89PNG" else ".jpg")); f.write_bytes(d); im = bpy.data.images.load(str(f)); im.name = TX[i + 1]; im.pack(); mat(TX[i + 1], im)
    mat("Plain", None); mat("Glow", None, 1.2); mat("Glass", None, 0, True); return M

# ---------------------------------------------------------------- сетки
def build(name, V, N, col, lay, T, flat, M):
    """V, N — координаты игры; одинаковые точки сварены, изнанка листов убрана, острые рёбра отмечены, развёртка — та же проекция по граням, что в шейдере"""
    T = T[:, [0, 2, 1]]; a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]; T = T[np.linalg.norm(np.cross(b - a, c - a), axis=1) > 1e-10]
    if not len(T): return None
    key = np.round(V * 5000).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); W = inv[T]; ok = (W[:, 0] != W[:, 1]) & (W[:, 1] != W[:, 2]) & (W[:, 0] != W[:, 2]); T, W = T[ok], W[ok]
    P = V[first]; seen, keep, k = {}, np.ones(len(W), bool), 0  # лист и ткань: лицо и изнанка на одних точках. Оставить лицо, с двух сторон его покажет игра
    while k < len(W):
        two = k + 1 < len(W) and T[k][0] == T[k + 1][0] and T[k][1] == T[k + 1][2]; step = 2 if two else 1; f = tuple(sorted(set(W[k:k + step].ravel().tolist())))
        if f in seen: keep[k:k + step] = False
        seen[f] = 1; k += step
    T, W = T[keep], W[keep]
    used, W2 = np.unique(W, return_inverse=True); W = W2.reshape(-1, 3); P = P[used]
    me = bpy.data.meshes.new(name); me.vertices.add(len(P)); me.vertices.foreach_set("co", (P @ C.T).astype(np.float32).ravel()); me.loops.add(len(W) * 3); me.loops.foreach_set("vertex_index", W.ravel().astype(np.int32)); me.polygons.add(len(W)); me.polygons.foreach_set("loop_start", np.arange(0, len(W) * 3, 3, dtype=np.int32)); me.update(calc_edges=True)
    L = T.ravel(); gl, la, rep = lay[L, 0], np.round(lay[L, 1]).astype(int), lay[L, 2]; pos = V[L]; fn = N[T].sum(1); ax = np.abs(fn); ax = np.where((ax[:, 1] > ax[:, 0]) & (ax[:, 1] > ax[:, 2]), 1, np.where(ax[:, 0] > ax[:, 2], 0, 2)); ax = np.repeat(ax, 3); r = np.where(rep == 0, 1, np.abs(rep))
    uv = np.where((ax == 1)[:, None], pos[:, [0, 2]], np.where((ax == 0)[:, None], pos[:, [2, 1]], pos[:, [0, 1]])) * r[:, None]; uv[rep < 0] = uv[rep < 0][:, ::-1]; uv = uv.reshape(-1, 3, 2); uv -= np.floor(uv.min(1, keepdims=True)); me.uv_layers.new(name="UVMap").data.foreach_set("uv", uv.astype(np.float32).ravel())
    ca = me.color_attributes.new("Col", "BYTE_COLOR", "CORNER"); ca.data.foreach_set("color_srgb", (col[L] / 255).astype(np.float32).ravel()); me.color_attributes.render_color_index = 0
    fl, fg = la.reshape(-1, 3)[:, 0], gl.reshape(-1, 3).max(1); kind = np.where(flat, "Glass", np.where((fl == 0) & (fg > .4), "Glow", np.where(fl == 0, "Plain", np.array(TX)[fl]))); names = list(dict.fromkeys(kind.tolist()))
    for k in names: me.materials.append(M[k])
    me.polygons.foreach_set("material_index", np.array([names.index(k) for k in kind], np.int32)); me.polygons.foreach_set("use_smooth", np.ones(len(W), bool))
    # острые рёбра: там, где у соседних граней разные нормали в общей точке
    ed = np.zeros(len(me.edges) * 2, np.int32); me.edges.foreach_get("vertices", ed); le = np.zeros(len(me.loops), np.int32); me.loops.foreach_get("edge_index", le); ed = ed.reshape(-1, 2); vi = W.ravel(); NN = N[L]; nxt = np.arange(len(L)).reshape(-1, 3)[:, [1, 2, 0]].ravel(); sharp = np.zeros(len(ed), bool); acc = {}
    lo, hi = ed[le, 0], ed[le, 1]; nl = np.where((vi == lo)[:, None], NN, NN[nxt]); nh = np.where((vi == lo)[:, None], NN[nxt], NN); od = np.argsort(le, kind="stable"); e = le[od]; same = np.nonzero(e[1:] == e[:-1])[0]; A, B = od[same], od[same + 1]; bad = ((nl[A] * nl[B]).sum(1) < .985) | ((nh[A] * nh[B]).sum(1) < .985); sharp[le[A[bad]]] = True
    at = me.attributes.new("sharp_edge", "BOOLEAN", "EDGE"); at.data.foreach_set("value", sharp); me.update()
    fb = np.zeros(len(W) * 3); me.polygons.foreach_get("normal", fb); good = ((fb.reshape(-1, 3) * (fn @ C.T)).sum(1) > 0).mean(); good > .97 or print(f"{name}: нормалей не в ту сторону {1 - good:.0%}"); quads(me); return me
def quads(me):
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.join_triangles(bm, faces=bm.faces[:], cmp_uvs=True, cmp_vcols=True, cmp_materials=True, cmp_sharp=True, angle_face_threshold=math.radians(1.5), angle_shape_threshold=math.radians(60)); bm.to_mesh(me); bm.free()
def tris(me): return sum(len(p.vertices) - 2 for p in me.polygons)

def pack():
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.name = "Мир"; sc.unit_settings.system = "METRIC"; sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"; M = materials(); J = json.loads((dump / "world.json").read_text(encoding="utf8")); raw = (dump / "world.bin").read_bytes(); cache, items = {}, {}; scenes = {j["id"]: j for j in J if j["kind"] == "scene"}
    top = {}
    for g, ru in GROUP.items(): c = bpy.data.collections.new(g); sc.collection.children.link(c); top[g] = c
    def item(j): 
        i = j["scene"] or j["id"]
        if i not in items: s = scenes.get(i, j); c = bpy.data.collections.new(i); top[j["group"]].children.link(c); root = None; items[i] = dict(id=i, group=j["group"], ru=s["ru"], coll=c, objs=[], scene=i in scenes)
        return items[i]
    for j in J:
        if j["kind"] == "mesh":
            nv, nt, o = j["nv"], j["nt"], j["at"]; V = np.frombuffer(raw, "<f4", nv * 3, o).reshape(-1, 3).astype(float); o += nv * 12; N = np.frombuffer(raw, "<f4", nv * 3, o).reshape(-1, 3).astype(float); o += nv * 12; K = np.frombuffer(raw, "u1", nv * 4, o).reshape(-1, 4).astype(float); o += nv * 4; Y = np.frombuffer(raw, "<f4", nv * 3, o).reshape(-1, 3); o += nv * 12; T = np.frombuffer(raw, "<i4", nt, o).reshape(-1, 3).astype(int); m = j["m"]
            G = Matrix([[m[c * 3 + r] for c in range(4)] for r in range(3)] + [[0, 0, 0, 1]])
            if j["still"]: V = V + np.array(m[9:12]); G = Matrix.Identity(4)
            cuts = j["cuts"]; spans = [(j["id"], 0, nt)] if not cuts else ([(j["id"], 0, cuts[0][1])] if cuts[0][1] else []) + [((j["scene"] or j["id"]) + "__" + n, a, cuts[k + 1][1] if k + 1 < len(cuts) else nt) for k, (n, a) in enumerate(cuts)]; it = item(j)
            for name, a, b in spans:
                t = T[a // 3:b // 3]
                if not len(t): continue
                h = hash((V[t].tobytes(), K[t].tobytes(), j["flat"])); me = cache.get(h)
                if me is None: me = cache[h] = build(name, V, N, K, Y, t, j["flat"], M)
                if me is None: continue
                ob = bpy.data.objects.new(name, me); it["coll"].objects.link(ob); ob.matrix_world = C4 @ G @ C4.inverted(); it["objs"].append(ob); ob["ru"] = j["ru"]
        elif j["kind"] == "text":  # где игра сама пишет слова
            it = item(dict(scene=j["scene"], id=j["scene"], group=j["group"])); x0, y0, x1, y1 = j["box"]; m = j["m"]; G = Matrix([[m[c * 3 + r] for c in range(4)] for r in range(3)] + [[0, 0, 0, 1]]); me = bpy.data.meshes.new("TEXT"); me.from_pydata([C @ np.array(p) for p in ((x0, y0, 0), (x1, y0, 0), (x1, y1, 0), (x0, y1, 0))], [(0, 1), (1, 2), (2, 3), (3, 0)], []); ob = bpy.data.objects.new(f"TEXT__{j['scene']}_{j['n']}", me); it["coll"].objects.link(ob); ob.matrix_world = C4 @ G @ C4.inverted(); ob.hide_render = True; it["objs"].append(ob)
    # раскладка рядами по группам
    bpy.context.view_layer.update(); y = 0; info = []
    def bounds(objs): P = [ob.matrix_world @ Vector(c) for ob in objs if not ob.name.startswith("TEXT") for c in ob.bound_box]; return [min(p[i] for p in P) for i in range(3)], [max(p[i] for p in P) for i in range(3)]
    for g in GROUP:
        x = 0; deep = 0; its = [i for i in items.values() if i["group"] == g]
        cu = bpy.data.curves.new("title_" + g, "FONT"); cu.body = f"{g}"; cu.size = 1.6; t = bpy.data.objects.new("title_" + g, cu); t.location = (-2, y + 2.4, .02); t.rotation_euler = (0, 0, math.pi); t.hide_render = True; t.location.x = 0; top[g].objects.link(t)
        for it in its:
            lo, hi = bounds(it["objs"]); w, d = hi[0] - lo[0], hi[1] - lo[1]; gap = max(1.2, .12 * w)
            if x > 0 and x + w > 95: x = 0; y -= deep + 2.5; deep = 0
            root = bpy.data.objects.new(it["id"] + "__root" if it["scene"] else it["id"] + "__at", None); off = Vector((-(x + w) - lo[0], y - hi[1], 0)); x += w + gap; deep = max(deep, d)
            if it["scene"]:
                root.empty_display_type = "ARROWS"; root.location = off; it["coll"].objects.link(root)
                for ob in it["objs"]: q = ob.matrix_world.copy(); ob.parent = root; ob.matrix_parent_inverse = Matrix.Identity(4); ob.matrix_basis = q
            else:
                bpy.data.objects.remove(root)
                for ob in it["objs"]: ob.location += off
            n = sum(tris(o.data) for o in it["objs"] if not o.name.startswith("TEXT")); size = [round(hi[0] - lo[0], 2), round(hi[1] - lo[1], 2), round(hi[2] - lo[2], 2)]
            info.append(dict(id=it["id"], group=g, ru=it["ru"], size=size, low=round(lo[2], 2), tris=n, scene=it["scene"], parts=[dict(name=o.name, ru=o.get("ru", ""), tris=tris(o.data), pivot=[round(v, 2) for v in (o.matrix_basis.translation if it["scene"] else (0, 0, 0))]) for o in it["objs"] if not o.name.startswith("TEXT")], materials=sorted({m.name for o in it["objs"] if not o.name.startswith("TEXT") for m in o.data.materials})))
        y -= deep + 7
    # рост героя для сравнения
    import bmesh
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=.33, matrix=Matrix.Translation((0, 0, 1.34))); bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=.16, radius2=.24, depth=1.0, matrix=Matrix.Translation((0, 0, .5))); me = bpy.data.meshes.new("HERO_1.67m"); bm.to_mesh(me); bm.free(); me.materials.append(M["Plain"]); c = bpy.data.collections.new("00_scale"); sc.collection.children.link(c); 
    for k, x in enumerate((2.2,)): o = bpy.data.objects.new("HERO_1.67m", me); o.location = (x, 0, 0); c.objects.link(o)
    t = bpy.data.texts.new("mama_world.py"); t.write((here / "world_tools.py").read_text(encoding="utf8")); t2 = bpy.data.texts.new("objects.json"); js = json.dumps(info, ensure_ascii=False, indent=1); t2.write(js); (out / "objects.json").write_text(js, encoding="utf8"); bpy.ops.wm.save_as_mainfile(filepath=str(MAIN), compress=True)
    print(f"предметов {len(info)}, объектов {sum(len(i['parts']) for i in info)}, треугольников {sum(i['tris'] for i in info)}; материалов {len(M)}, картинок {len(bpy.data.images)}, все внутри: {all(i.packed_file for i in bpy.data.images)}")

def fbx():
    bpy.ops.wm.open_mainfile(filepath=str(MAIN)); info = json.loads(bpy.data.texts["objects.json"].as_string())[part - 1::parts]
    for m in bpy.data.materials:  # FBX понимает только картинку, воткнутую прямо в цвет; цвет вершин уходит отдельным слоем
        t = m.node_tree and m.node_tree.nodes.get("Tex")
        if t: m.node_tree.links.new(t.outputs[0], next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED").inputs["Base Color"])
    for im in bpy.data.images: im.filepath = str(next(TEX.glob(im.name + ".*")))
    for it in info:
        bpy.ops.object.select_all(action="DESELECT"); obs = [o for o in bpy.data.collections[it["id"]].objects if not o.name.startswith("TEXT")]; root = [o for o in obs if o.type == "EMPTY"]
        for o in obs: o.select_set(True)
        for o in root or obs: o.location = (0, 0, 0)
        bpy.ops.export_scene.fbx(filepath=str(FBX / f"{it['id']}.fbx"), use_selection=True, object_types={"MESH", "EMPTY"}, use_mesh_modifiers=False, mesh_smooth_type="EDGE", colors_type="SRGB", path_mode="RELATIVE", bake_anim=False, axis_forward="-Z", axis_up="Y")
    print("FBX:", len(info))

def cards():
    """картинка каждого предмета 300×300, потом склейка листами по группам"""
    from PIL import Image
    bpy.ops.wm.open_mainfile(filepath=str(MAIN)); info = json.loads(bpy.data.texts["objects.json"].as_string()); sc = bpy.context.scene; one = CARD / "one"; one.mkdir(exist_ok=True); sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 20; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 3; sc.render.threads_mode = "FIXED"; sc.render.threads = max(1, 4 // parts); sc.render.resolution_x = sc.render.resolution_y = 320; sc.render.film_transparent = False; sc.render.use_persistent_data = False
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.62, .72, .86, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .75; s = bpy.data.lights.new("sun", "SUN"); s.energy = 3.1; s.angle = .05; so = bpy.data.objects.new("sun", s); so.rotation_euler = (math.radians(48), 0, math.radians(142)); sc.collection.objects.link(so); cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 60; cam.data.clip_end = 2000; cols = {c.name: c for c in bpy.data.collections if c.name in {i["id"] for i in info}}; bpy.data.collections["00_scale"].hide_render = True
    for c in cols.values(): c.hide_render = True
    for it in info[part - 1::parts]:
        c = cols[it["id"]]; c.hide_render = False; P = np.array([(o.matrix_world @ Vector(b))[:] for o in c.objects if o.type == "MESH" and not o.name.startswith("TEXT") for b in o.bound_box]); lo, hi = P.min(0), P.max(0); m = Vector((lo + hi) / 2); r = np.linalg.norm(hi - lo) / 2
        d = Vector((-.7, -1 if it["group"][:2] == "07" and it["id"] != "bus" else 1, .42)).normalized(); cam.location = m + d * (r * 3.9); cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = str(one / f"{it['id']}.png"); sc.render.image_settings.file_format = "PNG"; bpy.ops.render.render(write_still=True); c.hide_render = True
    print("картинок:", len(info[part - 1::parts]))
def sheets():
    from PIL import Image, ImageDraw, ImageFont
    info = json.loads((out / "objects.json").read_text(encoding="utf8")); F = lambda s: ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", s); one = CARD / "one"
    for g, ru in GROUP.items():
        its = [i for i in info if i["group"] == g]; n = 6; rows = math.ceil(len(its) / n); im = Image.new("RGB", (n * 330 + 10, rows * 380 + 60), (24, 30, 44)); d = ImageDraw.Draw(im); d.text((14, 12), f"{g} — {ru}", fill=(255, 210, 90), font=F(28))
        for k, it in enumerate(its): x, y = 10 + k % n * 330, 58 + k // n * 380; im.paste(Image.open(one / f"{it['id']}.png").convert("RGB"), (x, y)); d.text((x + 4, y + 324), it["id"], fill=(255, 255, 255), font=F(17)); d.text((x + 4, y + 347), f"{it['size'][0]}×{it['size'][1]}×{it['size'][2]} м, {it['tris']} тр.", fill=(150, 170, 200), font=F(14))
        im.save(CARD / f"{g}.jpg", quality=88)
    print("листы готовы")
dict(blend=pack, fbx=fbx, cards=cards, sheets=sheets)[what]()
