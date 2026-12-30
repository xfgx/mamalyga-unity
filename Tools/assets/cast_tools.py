"""Помощники для анимации. Внутри Blender:  exec(bpy.data.texts["mama_anim.py"].as_string())
  names()               — персонажи и движения
  play("king", "Run")   — включить движение персонажу; play("*", "Run") — всем сразу; play("*") — поза А
  only("king")          — показать одного персонажа, only() — всех
  check()               — проверить все Action: имена костей, лишний масштаб и сдвиги, смыкание циклов"""
import bpy, json
from mathutils import Matrix
CAST = json.loads(bpy.data.texts["cast.json"].as_string()); BONES = [b.name for b in bpy.data.objects["Rig_regular"].data.bones]
def rigs(id="*"): return [o for o in bpy.data.objects if o.type == "ARMATURE" and o.get("character") and id in ("*", o["character"])]
def names(): print("Персонажи:", ", ".join(c["id"] for c in CAST["characters"])); print("Движения:", ", ".join(a.name for a in bpy.data.actions))
def play(id="*", clip=None):
    for r in rigs(id):
        r.animation_data_create()
        if clip is None: r.animation_data.action = None; [setattr(b, "matrix_basis", Matrix.Identity(4)) for b in r.pose.bones]; continue
        a = bpy.data.actions[clip]; r.animation_data.action = a
        if getattr(a, "slots", None): r.animation_data.action_slot = a.slots[0]  # Blender 4.4 и новее
    if clip: s = bpy.context.scene; s.frame_start, s.frame_end = int(bpy.data.actions[clip].frame_range[0]), int(bpy.data.actions[clip].frame_range[1]); s.frame_set(s.frame_start)
def only(id="*"):
    for r in rigs():
        for o in (r, *r.children): o.hide_viewport = o.hide_render = id not in ("*", r["character"])
def curves(a): return a.fcurves if hasattr(a, "fcurves") else [c for l in a.layers for s in l.strips for b in s.channelbags for c in b.fcurves]
def check():
    bad = []; loops = {c["name"]: c["loop"] for c in CAST["clips"]}
    for a in bpy.data.actions:
        lo, hi = a.frame_range
        for c in curves(a):
            p = c.data_path; n = p.split('"')[1] if '"' in p else None; k = p.split(".")[-1]
            if n not in BONES: bad.append(f"{a.name}: дорожка {p} — такой кости в игре нет, запеки движение на 19 костей"); continue
            v = [c.evaluate(f) for f in range(int(lo), int(hi) + 1)]
            if k == "scale" and max(abs(x - 1) for x in v) > .01: bad.append(f"{a.name}: {n} — масштаб кости занят игрой (большая голова, живот)")
            if k == "location" and n != "Hips" and max(map(abs, v)) > .003: bad.append(f"{a.name}: {n} сдвинута — двигать можно только Hips, остальное вращением")
            if (loops.get(a.name) or a.use_cyclic) and k.startswith("rotation") and abs(v[0] - v[-1]) > .12 and abs(v[0] + v[-1]) > .12: bad.append(f"{a.name}: {n} — первый и последний кадр цикла не совпадают")
    bad = sorted(set(bad)); print("Всё в порядке" if not bad else "\n".join(bad)); return bad
