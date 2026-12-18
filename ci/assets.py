# Blender (3.6, без интерфейса): готовит героя «Customizable Stickman» (thcyrax, CC BY 4.0) для Unity Humanoid.
# Переименовывает кости Auto-Rig Pro в имена Mixamo (анимации пакета — Mixamo), оставляет тело, лица, шапки и очки.
# usage: blender -b --factory-startup --python ci/assets.py -- <in.fbx> <out.fbx>
import bpy, sys
src, dst = sys.argv[sys.argv.index("--") + 1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
M = {"root.x": "Hips", "spine_01.x": "Spine", "spine_02.x": "Spine1", "spine_03.x": "Spine2", "neck.x": "Neck", "head.x": "Head"}
for s, S in (("l", "Left"), ("r", "Right")):
    M.update({f"shoulder.{s}": f"{S}Shoulder", f"arm_stretch.{s}": f"{S}Arm", f"forearm_stretch.{s}": f"{S}ForeArm", f"hand.{s}": f"{S}Hand",
              f"thigh_stretch.{s}": f"{S}UpLeg", f"leg_stretch.{s}": f"{S}Leg", f"foot.{s}": f"{S}Foot", f"toes_01.{s}": f"{S}ToeBase"})
    for f, F in (("thumb", "Thumb"), ("index", "Index"), ("middle", "Middle"), ("ring", "Ring"), ("pinky", "Pinky")):
        for i in (1, 2, 3): M[f"c_{f}{i}.{s}"] = f"{S}Hand{F}{i}"
n = 0
for b in arm.data.bones:
    if b.name in M: b.name = "mixamorig:" + M[b.name]; n += 1
print("renamed", n)
keep = lambda name: name in ("Body",) or name.startswith(("Face_", "Hat_", "Glasses_"))
for o in list(bpy.data.objects):
    if o.type == "MESH" and not keep(o.name): bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.export_scene.fbx(filepath=dst, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=False,
                         path_mode="COPY", embed_textures=True, use_armature_deform_only=False)
print("exported", dst)
