"""Помощники для Mamalyga_World.blend. В Blender: exec(bpy.data.texts["mama_world.py"].as_string())
  only("bench")        — оставить на виду один предмет, only() — показать всё
  check()              — проверить весь файл перед отправкой, check("bench") — один предмет"""
import bpy, json
INFO = {i["id"]: i for i in json.loads(bpy.data.texts["objects.json"].as_string())}
def limit(n): return max(300, int(n * 1.5 / 50 + 1) * 50)
def meshes(id): c = bpy.data.collections.get(id); return [o for o in c.objects if o.type == "MESH" and not o.name.startswith("TEXT")] if c else []
def only(id=None):
    for i in INFO: c = bpy.data.collections.get(i); c.hide_viewport = c.hide_render = id is not None and i != id
def count(o):
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = e.to_mesh(); m.calc_loop_triangles(); n = len(m.loop_triangles); e.to_mesh_clear(); return n
def check(id=None):
    bad = []
    for i in ([id] if id else INFO):
        it = INFO[i]; obs = meshes(i); names = {o.name for o in obs}
        if not obs: bad.append(f"{i}: предмет пропал"); continue
        if it["scene"]: bad += [f"{i}: нет части {p['name']}" for p in it["parts"] if p["name"] not in names]
        n = sum(map(count, obs))
        if n > limit(it["tris"]): bad.append(f"{i}: {n} треугольников, можно {limit(it['tris'])}")
        for o in obs:
            if any(abs(s - 1) > .001 for s in o.scale) and not it["scene"]: bad.append(f"{o.name}: примени масштаб (Ctrl+A)")
            if not o.data.uv_layers: bad.append(f"{o.name}: нет развёртки")
            if not o.data.materials: bad.append(f"{o.name}: нет материала")
        if not it["scene"]:
            P = [o.matrix_basis.to_3x3() @ v.co for o in obs for v in o.data.vertices]; s = [max(p[k] for p in P) - min(p[k] for p in P) for k in range(3)]; z = min(p.z for p in P)
            if any(abs(a - b) > max(.05, .12 * b) for a, b in zip(s, it["size"])): bad.append(f"{i}: размер {[round(x, 2) for x in s]}, был {it['size']}")
            if abs(z - it["low"]) > .06: bad.append(f"{i}: низ на {z:.2f}, был на {it['low']} — точка опоры сдвинута")
    for im in bpy.data.images:
        if im.source == "FILE" and not im.packed_file: bad.append(f"картинка {im.name} не упакована (File → External Data → Pack Resources)")
    print("всё в порядке" if not bad else "замечания:\n  " + "\n  ".join(bad)); return bad
