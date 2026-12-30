"""Кадры всех скинов на прозрачном фоне. usage: skin_photo.py <scene.blend> <папка кадров> <id,id,…>; три запуска с разными id можно вести параллельно. Затем skin_cards.py"""
import bpy,sys,numpy as np
bpy.ops.wm.open_mainfile(filepath=sys.argv[1]); exec(bpy.data.texts["mamalyga.py"].as_string(),globals()); s=bpy.context.scene; s.render.engine="CYCLES"; s.cycles.samples=20; s.cycles.use_denoising=True; s.cycles.device="CPU"; s.render.film_transparent=True; s.render.image_settings.color_mode="RGBA"; s.render.threads_mode="FIXED"; s.render.threads=2
for c in ("Cam_34","Cam_Back34"): bpy.data.objects[c].data.ortho_scale=2.35
for n in sys.argv[3].split(","):
    skin(n)
    for k,(c,p) in enumerate((("Cam_34","A"),("Cam_Back34","A"),("Cam_34","Leap_0.2"))):
        pose(p); s.camera=bpy.data.objects[c]; r=s.render; r.resolution_x,r.resolution_y,r.resolution_percentage=520,700,100; r.image_settings.file_format="PNG"; r.filepath=f"{sys.argv[2]}/{n}_{k}.png"; bpy.ops.render.render(write_still=True)
