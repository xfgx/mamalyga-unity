"""Все персонажи для аниматора: общий .blend (19 персонажей, у каждого свой Rig с одними и теми же костями, все движения игры отдельными Action), FBX на каждого и FBX со всеми движениями.
usage: dotnet run -c Release --project Tools/Preview -- -skins -autotest -out dump -w 2800 -h 1440
       make_blend.py <hero.bytes> dump/parts.json hero.blend;  export_cast.py <hero.blend> <dump/clips.json> <папка> blend|fbx
blend пишет Mamalyga_Characters.blend и textures/, fbx (после blend) — FBX/.   (Python 3.11, pip install bpy==4.2.* numpy)"""
import bpy, sys, json, pathlib, numpy as np
from mathutils import Matrix, Vector
src, clips, out, what = pathlib.Path(sys.argv[1]).resolve(), pathlib.Path(sys.argv[2]), pathlib.Path(sys.argv[3]).resolve(), sys.argv[4]; here = pathlib.Path(__file__).parent; tex = out / "textures"; fbx = out / "FBX"
for d in (out, tex, fbx): d.mkdir(parents=True, exist_ok=True)
MAIN = out / "Mamalyga_Characters.blend"; COLS = 7
srgb = lambda h: np.array([(h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255], np.float32)

def png(name, a):
    """a — (высота, ширина, 3), строка 0 снизу; PNG рядом и внутри .blend"""
    im = bpy.data.images.new(name, a.shape[1], a.shape[0]); im.pixels.foreach_set(np.concatenate([a, np.ones(a.shape[:2] + (1,), np.float32)], 2).astype(np.float32).ravel()); im.update(); im.file_format = "PNG"; im.pack(); f = tex / f"{name}.png"; f.write_bytes(im.packed_file.data); return im
def material(name, im, closest=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; p = next(x for x in N if x.type == "BSDF_PRINCIPLED"); p.inputs["Roughness"].default_value = .55; p.inputs["Specular IOR Level"].default_value = .3; t = N.new("ShaderNodeTexImage"); t.image = im; t.location = (-320, 300)
    if closest: t.interpolation = "Closest"
    L.new(t.outputs[0], p.inputs["Base Color"]); return m
def face_colours(o, tint, fix):
    """цвет каждой грани, sRGB 0..255: вершинный цвет, а у обуви и чуба — цвет скина"""
    me = o.data; n = len(me.polygons); st = np.zeros(n, int); me.polygons.foreach_get("loop_start", st); V = np.zeros(len(me.loops), int); me.loops.foreach_get("vertex_index", V)
    def layer(k):
        a = me.color_attributes.get(k)
        if not a: return None
        c = np.zeros(len(a.data) * 4); a.data.foreach_get("color_srgb", c); return c.reshape(-1, 4)[st if a.domain == "CORNER" else V[st], :3]
    c = layer("Col")
    if tint is not None: f = layer("Fix")[:, :1] if fix else 0; c = srgb(tint) * (1 - f) + c * f
    return np.round(np.clip(c, 0, 1) * 255).astype(int)
def palette(id, obs):
    """obs: [(предмет, цвета граней)] → картинка-палитра 16×16 клеток и развёртка в центр клетки"""
    al = np.concatenate([c for _, c in obs]); step = 1
    while len(u := np.unique(al // step, axis=0)) > 256: step += 1
    img = np.ones((128, 128, 3), np.float32)
    for i, k in enumerate(u): y, x = divmod(i, 16); img[y * 8:y * 8 + 8, x * 8:x * 8 + 8] = np.minimum(k * step + (step - 1) / 2, 255) / 255
    key = {tuple(k): i for i, k in enumerate(u)}; im = png(f"{id}_items", img); m = material(f"{id}_items", im, True)
    for o, c in obs:
        me = o.data; ix = np.array([key[tuple(k)] for k in c // step]); tot = np.zeros(len(me.polygons), int); me.polygons.foreach_get("loop_total", tot); cell = np.repeat(ix, tot); [me.uv_layers.remove(a) for a in list(me.uv_layers)]; uv = me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv", np.stack([(cell % 16 + .5) / 16, (cell // 16 + .5) / 16], 1).ravel()); [me.attributes.remove(me.attributes[k]) for k in ("Col", "Fix") if k in me.attributes]
        me.materials.clear(); me.materials.append(m)

def actions(rig):
    C4 = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1))); Ci = C4.inverted(); b = rig.data.bones; names = [x.name for x in b]; par = [names.index(x.parent.name) if x.parent else -1 for x in b]; order = json.loads(bpy.data.texts["data.json"].as_string())["bones"]
    head = {n: b[n].head_local for n in names}; off = {n: Matrix.Translation(-(Ci.to_3x3() @ head[n])) for n in names}; info = []
    for k in json.loads(clips.read_text(encoding="utf8")):
        F = len(k["m"]); Q = np.zeros((len(names), F, 4)); L = np.zeros((len(names), F, 3))
        for f, fr in enumerate(k["m"]):
            M = {}
            for n, m in zip(order, fr): M[n] = C4 @ Matrix([[m[c * 3 + r] for c in range(4)] for r in range(3)] + [[0, 0, 0, 1]]) @ off[n] @ Ci
            for i, n in enumerate(names):
                R = b[n].matrix_local; want = M[n] @ R; base = (M[names[par[i]]] @ R) if par[i] >= 0 else R; l, q, s = (base.inverted() @ want).decompose(); assert max(abs(x - 1) for x in s) < 3e-3, (k["name"], n, s[:])
                q = np.array(q[:]); Q[i, f] = -q if f and (Q[i, f - 1] @ q) < 0 else q; L[i, f] = l[:]
        a = bpy.data.actions.new(k["name"]); a.use_fake_user = True; a.use_frame_range = True; a.frame_start, a.frame_end = 1, F; a.use_cyclic = k["loop"]
        for i, n in enumerate(names):
            if n != "Hips": assert np.abs(L[i]).max() < 2e-3, (k["name"], n, np.abs(L[i]).max())
            for path, V in (("rotation_quaternion", Q[i]),) + ((("location", L[i]),) if n == "Hips" else ()):
                for j in range(V.shape[1]): c = a.fcurves.new(f'pose.bones["{n}"].{path}', index=j, action_group=n); c.keyframe_points.add(F); c.keyframe_points.foreach_set("co", np.stack([np.arange(1, F + 1), V[:, j]], 1).ravel()); c.keyframe_points.foreach_set("interpolation", [1] * F); c.update()
        info.append(dict(name=k["name"], loop=k["loop"], sec=k["sec"], frames=F))
    return info

if what == "blend":
    bpy.ops.wm.open_mainfile(filepath=str(src)); exec(bpy.data.texts["mamalyga.py"].as_string(), globals()); sc = bpy.context.scene; pose(); H = {o.name: o for o in bpy.data.collections["HERO"].objects}; rig0 = H["Rig"]; rig0.animation_data_clear(); rig0.data.pose_position = "POSE"
    for pb in rig0.pose.bones: pb.matrix_basis = Matrix.Identity(4); pb.rotation_mode = "QUATERNION"
    keep = set(); cast = []; ids = list(IDS)
    for n, id in enumerate(ids):
        s = info(id); own = parts(id); hat = any("_hat" in o.name for o in own); now = bpy.data.objects.get(f"now_{id}_hat"); col = bpy.data.collections.new(f"{n + 1:02d}_{id}"); sc.collection.children.link(col)
        rig = bpy.data.objects.new(f"Rig_{id}", rig0.data); col.objects.link(rig); rig.show_in_front = True; rig["character"] = id; keep.add(rig.name); bpy.context.view_layer.update()
        for pb in rig.pose.bones: pb.rotation_mode = "QUATERNION"
        def put(o, name, share=False):
            q = bpy.data.objects.new(name, o.data if share else o.data.copy()); q.data.name = q.data.name if share else name; col.objects.link(q)
            if not len(q.vertex_groups):
                for g in o.vertex_groups: q.vertex_groups.new(name=g.name)
            q.parent = rig; q.modifiers.new("Rig", "ARMATURE").object = rig; keep.add(q.name); return q
        def layer(kind, base):
            im = bpy.data.images.get(f"{id}_{kind}"); a = np.zeros(512 * 512 * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(512, 512, 4); im.name = f"old_{id}_{kind}"; return base * (1 - a[..., 3:]) + a[..., :3] * a[..., 3:]
        def slot(o, m): o.material_slots[0].link = "OBJECT"; o.material_slots[0].material = m
        slot(put(H["Body"], f"{id}_Body", True), material(f"{id}_body", png(f"{id}_body", layer("body", np.broadcast_to(srgb(s["body"]), (512, 512, 3))))))
        if s["shirt"] >= 0 or s["shorts"] >= 0:
            base = np.zeros((512, 512, 3), np.float32); base[:] = srgb(max(s["shirt"], 0)); y, x = np.mgrid[0:512, 0:512]; me = H["Shorts"].data; uv = np.zeros(len(me.loops) * 2); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 3, 2) * 512
            for t in uv:  # где на общей развёртке лежат шорты
                lo = np.maximum(np.floor(t.min(0)).astype(int) - 2, 0); hi = np.minimum(np.ceil(t.max(0)).astype(int) + 2, 511); A = np.stack([np.append(p, 1) for p in t], 1)
                if abs(np.linalg.det(A)) < 1e-6: continue
                Y, X = np.mgrid[lo[1]:hi[1] + 1, lo[0]:hi[0] + 1]; w = np.linalg.solve(A, np.stack([X.ravel() + .5, Y.ravel() + .5, np.ones(X.size)])); g = (w > -.5).all(0); base[Y.ravel()[g], X.ravel()[g]] = srgb(max(s["shorts"], 0))
            m = material(f"{id}_cloth", png(f"{id}_cloth", layer("cloth", base)))
            for k in ("Shirt", "Shorts"):
                if s[k.lower()] >= 0: slot(put(H[k], f"{id}_{k}", True), m)
        items = [(put(H["Face"], f"{id}_Face"), None, 0), (put(H["Shoes"], f"{id}_Shoes"), s["shoes"], 1), (put(H["Socks"], f"{id}_SocksWatch"), None, 0)]
        if s["hair"]: items.append((put(H["Hair"], f"{id}_Hair__Head"), s["hairc"], 0))
        if now and not hat: items.append((put(now, f"{id}_Hat__Head"), None, 0))
        for o in own: items.append((put(o, "cast_" + o.name), None, 0))
        def cols(o, t, fix): return face_colours(o, t, fix) if t is None or fix else np.tile(np.round(srgb(t) * 255).astype(int), (len(o.data.polygons), 1))
        palette(id, [(o, cols(o, t, f)) for o, t, f in items]); r, c = divmod(n, COLS); rig.location = ((c - (min(COLS, len(ids) - r * COLS) - 1) / 2) * 1.9, r * 3.2, 0); cast.append(dict(id=id, ru=s["ru"], en=s["en"]))
    for k in ("Body", "Shirt", "Shorts"): H[k].data.materials[0] = None
    acts = [a for a in bpy.data.actions]; info_ = actions(rig0); [bpy.data.actions.remove(a) for a in acts]
    for o in list(bpy.data.objects):
        if o.name not in keep: bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections):
        if not c.name[:2].isdigit(): bpy.data.collections.remove(c)
    for o in bpy.data.objects:
        if o.name.startswith("cast_"): o.name = o.name[5:]; o.data.name = o.name
    for t in list(bpy.data.texts): bpy.data.texts.remove(t)
    for m in list(sc.timeline_markers): sc.timeline_markers.remove(m)
    for k in list(sc.keys()): del sc[k]
    for g in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.cameras, bpy.data.lights):
        for x in list(g):
            if x.name.startswith("old_"): x.use_fake_user = False; g.remove(x)
            elif x.users == 0 or (x.use_fake_user and x.users == 1): g.remove(x)
    rigs_ = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    st = bpy.data.collections.new("Stage"); sc.collection.children.link(st)
    def cam(name, pos, look, size): c = bpy.data.cameras.new(name); o = bpy.data.objects.new(name, c); st.objects.link(o); o.location = pos; o.rotation_euler = (Vector(look) - Vector(pos)).to_track_quat("-Z", "Y").to_euler(); c.type = "ORTHO"; c.ortho_scale = size; return o
    sc.camera = cam("Cam_All", (-6, -24, 13), (0, 3.0, .7), 15.5); cam("Cam_AllBack", (6, 30, 13), (0, 3.0, .7), 15.5)
    for nm, e, r, col_ in (("Sun", 2.6, (48, 0, 28), (1, 1, 1)), ("Fill", 1.3, (50, 0, 200), (.75, .85, 1))): l = bpy.data.lights.new(nm, "SUN"); l.energy = e; l.color = col_; o = bpy.data.objects.new(nm, l); st.objects.link(o); o.rotation_euler = [np.radians(x) for x in r]
    sc.render.fps = 30; sc.frame_start, sc.frame_end = 1, 60; sc.frame_set(1); sc.name = "Mamalyga"
    d = bpy.data.texts.new("cast.json"); d.write(json.dumps(dict(characters=cast, clips=info_), ensure_ascii=False, indent=1)); d.use_fake_user = True; t = bpy.data.texts.new("mama_anim.py"); t.write((here / "cast_tools.py").read_text(encoding="utf8")); t.use_fake_user = True
    sys.path.insert(0, str(here)); import cast_moves
    for f, s in (("README.md", cast_moves.readme(cast, [b.name for b in rigs_[0].data.bones], len(info_))), ("MOVES.md", cast_moves.moves(info_))): (out / f).write_text(s, encoding="utf8"); t = bpy.data.texts.new(f); t.write(s); t.use_fake_user = True
    bpy.ops.wm.save_as_mainfile(filepath=str(MAIN), compress=True)
    for i in bpy.data.images: i.filepath_raw = f"//textures/{i.name}.png"  # путь относительно готового файла; сами картинки упакованы внутрь
    bpy.ops.wm.save_mainfile(compress=True); print("blend:", len(cast), "персонажей,", len(info_), "движений,", MAIN.stat().st_size // 1024, "КБ")
else:
    bpy.ops.wm.open_mainfile(filepath=str(MAIN)); sc = bpy.context.scene; rigs = [o for o in bpy.data.objects if o.type == "ARMATURE"]; kw = dict(use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, apply_scale_options="FBX_SCALE_ALL", path_mode="COPY", embed_textures=True, use_armature_deform_only=False)
    want = sys.argv[5].split(",") if len(sys.argv) > 5 else [r["character"] for r in rigs]
    for r in rigs:
        if r["character"] not in want: continue
        bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in [r, *r.children]]; bpy.context.view_layer.objects.active = r; at = r.location.copy(); r.location = (0, 0, 0); f = fbx / f"{r['character']}.fbx"; bpy.ops.export_scene.fbx(filepath=str(f), bake_anim=False, **kw); r.location = at; print(f.name, f.stat().st_size // 1024, "КБ", flush=True)
    if "animations" in want:
        r = next(x for x in rigs if x["character"] == "regular"); bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in [r, *r.children]]; bpy.context.view_layer.objects.active = r; r.location = (0, 0, 0); r.animation_data_create(); r.animation_data.action = bpy.data.actions["Idle"]; f = fbx / "_all_animations.fbx"
        bpy.ops.export_scene.fbx(filepath=str(f), bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0, bake_anim_force_startend_keying=True, **kw); print(f.name, f.stat().st_size // 1024, "КБ")
