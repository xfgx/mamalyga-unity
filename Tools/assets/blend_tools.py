"""Помощники для сцены mamalyga_hero.blend. Запуск внутри Blender:
exec(bpy.data.texts["mamalyga.py"].as_string())
  skin("courier")        — одеть героя как в игре (цвета, нынешняя шапка, картинки-накладки)
  begin("courier")       — завести коллекцию SKIN_courier и две прозрачные картинки 512×512
  paint(obj, 0xFFC62E)   — цвет всего предмета вершинами (или только граней: paint(obj, hex, [номера]))
  fuse([a, b, c], "bag") — слить куски в один предмет с одним материалом, модификаторы применить
  add(obj, "Chest")      — положить предмет в текущий скин и привязать к кости; имя станет courier_<имя>__Chest
                           (если в имени есть hat, предмет заменяет нынешнюю шапку)
  pose("Run_0.16")       — поза из игры; pose() — поза А; poses() — список имён
  check("courier")       — проверка правил и бюджета, возвращает список замечаний
  sheet("courier")       — лист: 4 ракурса и 8 поз → out/courier/courier_sheet.png
  export("courier")      — проверка, затем out/courier/courier.glb + картинки + копия .blend"""
import bpy, os, json, numpy as np
from mathutils import Matrix, Vector
DATA = json.loads(bpy.data.texts["data.json"].as_string()); IDS = [s["id"] for s in DATA["skins"]]; BONES = DATA["bones"]
MAX_PART, MAX_ALL = 1500, 4000
def lin(h): return [(c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4) for c in ((h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255)] + [1.0]
def info(id): return next((s for s in DATA["skins"] if s["id"] == id), None)
def folder(id):
    d = os.path.join(bpy.path.abspath("//") or os.getcwd(), "out", id); os.makedirs(d, exist_ok=True); return d
def parts(id): c = bpy.data.collections.get("SKIN_" + id); return [o for o in c.objects if o.type == "MESH"] if c else []
def colour(mat, h): bpy.data.materials[mat].node_tree.nodes["Tint"].outputs[0].default_value = lin(h)
def picture(id, kind):
    n = f"{id}_{kind}"; im = bpy.data.images.get(n)
    if not im: im = bpy.data.images.new(n, 512, 512, alpha=True); im.generated_color = (0, 0, 0, 0); im.use_fake_user = True
    return im
def begin(id):
    c = bpy.data.collections.get("SKIN_" + id)
    if not c: c = bpy.data.collections.new("SKIN_" + id); bpy.context.scene.collection.children.link(c)
    picture(id, "body"); picture(id, "cloth"); skin(id); return c
def skin(id, now=True):
    """now=False — без нынешней шапки, если для скина сделана новая."""
    s = info(id) or DATA["skins"][0]; colour("Skin", s["body"]); colour("Shoe", s["shoes"])
    for k, m in (("Shirt", "Shirt"), ("Shorts", "Shorts")):
        o = bpy.data.objects[k]; h = s[k.lower()]; o.hide_viewport = o.hide_render = h < 0
        if h >= 0: colour(m, h)
    colour("Hair", s["hairc"]); own = any("_hat" in o.name for o in parts(id)); hair = bpy.data.objects["Hair"]; hair.hide_viewport = hair.hide_render = not s["hair"]
    for o in bpy.data.collections["HATS_NOW"].objects: o.hide_viewport = o.hide_render = not (now and not own and o.name == f"now_{id}_hat")
    for c in bpy.data.collections:
        if c.name.startswith("SKIN_"): c.hide_viewport = c.hide_render = c.name != "SKIN_" + id
    for m, k in (("Skin", "body"), ("Shirt", "cloth"), ("Shorts", "cloth")): bpy.data.materials[m].node_tree.nodes["Overlay"].image = picture(id, k)
    bpy.context.scene["skin"] = id
def add(o, bone, id=None):
    id = id or bpy.context.scene["skin"]; assert bone in BONES, f"нет кости {bone}: {BONES}"; c = begin(id)
    for q in list(o.users_collection): q.objects.unlink(o)
    c.objects.link(o); base = o.name.split("__")[0].split(".")[0]; o.name = f"{base if base.startswith(id + '_') else id + '_' + base}__{bone}"; bind(o); skin(id); return o
def paint(o, h, faces=None):
    me = o.data; a = me.color_attributes.get("Col")
    if not a: a = me.color_attributes.new("Col", "BYTE_COLOR", "CORNER"); a.data.foreach_set("color_srgb", [1.0] * (4 * len(a.data)))
    me.color_attributes.active_color = a; me.color_attributes.render_color_index = me.color_attributes.active_color_index; c = [(h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255, 1]
    for p in me.polygons:
        if faces is None or p.index in faces:
            for i in (p.loop_indices if a.domain == "CORNER" else p.vertices): a.data[i].color_srgb = c
    me.materials.clear(); me.materials.append(bpy.data.materials["Own"]); return o
def fuse(obs, name, angle=40):
    dg = bpy.context.evaluated_depsgraph_get(); new = []
    for o in obs:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg); me.transform(o.matrix_world); me.materials.clear(); me.materials.append(bpy.data.materials["Own"]); q = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(q); new.append(q)
        if o.matrix_world.determinant() < 0: me.flip_normals()
    for o in obs: bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.object.select_all(action="DESELECT")
    for q in new: q.select_set(True)
    bpy.context.view_layer.objects.active = new[0]; bpy.ops.object.join(); q = new[0]; q.name = name
    for f in q.data.polygons: f.use_smooth = True
    if hasattr(q.data, "set_sharp_from_angle"): q.data.set_sharp_from_angle(angle=np.radians(angle))
    a = q.data.color_attributes.get("Col")
    if a: q.data.color_attributes.active_color = a; q.data.color_attributes.render_color_index = q.data.color_attributes.active_color_index
    return q
def bind(o):
    b = o.name.split("__")[-1].split(".")[0]; o.vertex_groups.clear(); o.vertex_groups.new(name=b).add(range(len(o.data.vertices)), 1, "REPLACE"); o.parent = None
    m = next((m for m in o.modifiers if m.type == "ARMATURE"), None) or o.modifiers.new("Rig", "ARMATURE"); m.object = bpy.data.objects["Rig"]
def poses(): return [m.name for m in bpy.context.scene.timeline_markers]
def pose(name="A"):
    bpy.context.scene.frame_set(next(m.frame for m in bpy.context.scene.timeline_markers if m.name == name)); bpy.context.view_layer.update()
def tris(o):
    d = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(d); m = e.to_mesh(); m.calc_loop_triangles(); n = len(m.loop_triangles); e.to_mesh_clear(); return n
def check(id):
    bad = []; total = 0; ps = parts(id); pose()
    for o in ps:
        n = tris(o); total += n; b = o.name.split("__")[-1].split(".")[0]
        if "__" not in o.name or b not in BONES: bad.append(f"{o.name}: имя должно кончаться на __Кость ({', '.join(BONES)})"); continue
        if not o.name.startswith(id + "_"): bad.append(f"{o.name}: имя должно начинаться с {id}_")
        if n > MAX_PART: bad.append(f"{o.name}: {n} треугольников, можно {MAX_PART}")
        if any(abs(o.matrix_world[i][j] - (i == j)) > 1e-4 for i in range(4) for j in range(4)): bad.append(f"{o.name}: примени трансформации (Ctrl+A)")
        if len(o.data.materials) != 1: bad.append(f"{o.name}: материалов {len(o.data.materials)}, нужен 1 (разные цвета — вершинами, атрибут Col)")
        if set(g.name for g in o.vertex_groups) != {b}: bad.append(f"{o.name}: веса не на одной кости, вызови bind(obj)")
        P = np.array([o.matrix_world @ v.co for v in o.data.vertices]); eye = (abs(P[:, 0]) < .17) & (P[:, 2] > 1.36) & (P[:, 2] < 1.54) & (P[:, 1] < -.27)
        if eye.any(): bad.append(f"{o.name}: заходит в зону глаз — допустимо, только если это шутка")
        if P[:, 2].min() < -.01 or P[:, 2].max() > 2.6: bad.append(f"{o.name}: выше 2,6 м или ниже пола")
    if total > MAX_ALL: bad.append(f"всего {total} треугольников, можно {MAX_ALL}")
    for k in ("body", "cloth"):
        im = bpy.data.images.get(f"{id}_{k}")
        if im and tuple(im.size) != (512, 512): bad.append(f"{im.name}: размер {tuple(im.size)}, нужен 512×512")
    print(f"{id}: предметов {len(ps)}, треугольников {total}/{MAX_ALL}; " + ("всё в порядке" if not bad else "замечания: " + "; ".join(bad))); return bad
def painted(im): a = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(a); return bool((a[3::4] > .003).any())
def shoot(cam, path, w, h):
    s = bpy.context.scene; s.camera = bpy.data.objects[cam]; r = s.render; r.resolution_x, r.resolution_y, r.resolution_percentage = w, h, 100; r.image_settings.file_format = "PNG"; r.filepath = path; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path, check_existing=False); a = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); os.remove(path); return a.reshape(h, w, 4)
def sheet(id, w=360, h=430, show=("Run_0", "Run_0.24", "Leap_0.2", "Tuck_0.3", "Kazachok_0.2", "Sit_0.5", "MUT_BigHead", "MUT_LongNeck")):
    skin(id); d = folder(id); tmp = os.path.join(d, "_.png"); rows = [[], [], []]
    for c in ("Cam_Front", "Cam_34", "Cam_Side", "Cam_Back"): pose(); rows[0].append(shoot(c, tmp, w, h))
    for i, p in enumerate(show): pose(p); rows[1 + i // 4].append(shoot("Cam_Back34", tmp, w, h))
    a = np.concatenate([np.concatenate(r, 1) for r in rows[::-1]], 0); im = bpy.data.images.new("_sheet", a.shape[1], a.shape[0], alpha=True); im.pixels.foreach_set(a.ravel()); p = os.path.join(d, f"{id}_sheet.png"); im.filepath_raw = p; im.file_format = "PNG"; im.save(); bpy.data.images.remove(im); pose(); print("лист:", p); return p
def export(id, force=False):
    bad = check(id)
    if bad and not force: print("не выгружено: исправь замечания или export(id, force=True) с объяснением"); return None
    d = folder(id); ps = parts(id); pose(); p = os.path.join(d, f"{id}.glb")
    if ps:
        hid = [(m, m.show_viewport) for o in ps for m in o.modifiers if m.type == "ARMATURE"]
        for m, _ in hid: m.show_viewport = False
        bpy.ops.object.select_all(action="DESELECT")
        for o in ps: o.select_set(True)
        kw = dict(filepath=p, export_format="GLB", use_selection=True, export_apply=True, export_yup=True, export_animations=False, export_skins=False, export_vertex_color="ACTIVE"); known = bpy.ops.export_scene.gltf.get_rna_type().properties.keys()
        bpy.ops.export_scene.gltf(**{k: v for k, v in kw.items() if k in known})
        for m, v in hid: m.show_viewport = v
    for k in ("body", "cloth"):
        im = bpy.data.images.get(f"{id}_{k}")
        if im and painted(im): q = os.path.join(d, f"{id}_{k}.png"); im.filepath_raw = q; im.file_format = "PNG"; im.save()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(d, f"{id}.blend"), copy=True, compress=True); print("готово:", sorted(os.listdir(d))); return d
