#!/usr/bin/env python3
"""SDF-атлас: Nunito Black (кириллица, OFL) + Noto Emoji (монохромные значки, OFL). Формат — см. Game/Gfx/TextKit.cs.
usage: make_font.py <Nunito[wght].ttf> <NotoEmoji[wght].ttf> <out.bytes> [preview.png]"""
import sys, struct, numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import distance_transform_edt as edt
EM, SPREAD, SS = 54, 9, 5
W, HT = 1024, 1024
txt = "".join(chr(c) for c in range(32, 127)) + "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя" + "«»—–…№×÷°±•·’“”₽"
emo = "👆📦🔊🔇🏆🔥💀👍👎🐦🎉⭐❤🧠📱🔔✨💪😎👑🥖🚌🥤🤡🗿👀🎁🔁✅❌🎲🙂😐😡💬⚡📳🎵🧢🛑⏸▶🔒🌽"
def load(path, wght, size):
    f = ImageFont.truetype(path, size); f.set_variation_by_axes([wght]); return f
fT, fE = load(sys.argv[1], 900, EM * SS), load(sys.argv[2], 700, int(EM * SS * .86))
gl = []
for ch, f in [(c, fT) for c in txt] + [(c, fE) for c in emo]:
    adv = f.getlength(ch) / (EM * SS)
    x0, y0, x1, y1 = f.getbbox(ch, anchor="ls")
    if x1 <= x0 or y1 <= y0: gl.append((ord(ch), None, 0, 0, adv)); continue
    pad = SPREAD * SS; w = (x1 - x0 + 2 * pad + SS - 1) // SS * SS; h = (y1 - y0 + 2 * pad + SS - 1) // SS * SS
    im = Image.new("L", (int(w), int(h)), 0); ImageDraw.Draw(im).text((pad - x0, pad - y0), ch, font=f, fill=255, anchor="ls")
    a = np.asarray(im) > 127; d = (edt(a) - edt(~a)) / SS
    d = d.reshape(d.shape[0] // SS, SS, d.shape[1] // SS, SS).mean((1, 3))
    g = np.clip(127.5 + d / SPREAD * 127.5, 0, 255).astype(np.uint8)
    dy = 0.04 if f is fE else 0
    gl.append((ord(ch), g, (x0 - pad) / (EM * SS), (-(y0 - pad)) / (EM * SS) + dy, adv))
atlas = np.zeros((HT, W), np.uint8); x = y = rowh = 1; rec = {}
for cp, g, ox, oy, adv in sorted(gl, key=lambda t: -(t[1].shape[0] if t[1] is not None else 0)):
    if g is None: rec[cp] = (0, 0, 0, 0, 0., 0., adv); continue
    h, w = g.shape
    if x + w + 1 > W: x = 1; y += rowh + 1; rowh = 1
    assert y + h < HT, "атлас переполнен"
    atlas[y:y + h, x:x + w] = g; rec[cp] = (x, y, w, h, ox, oy, adv); x += w + 1; rowh = max(rowh, h)
asc, desc = fT.getmetrics(); print("glyphs", len(rec), "used rows", y + rowh, "asc/desc", asc / EM / SS, desc / EM / SS)
used = (y + rowh + 7) // 4 * 4; atlas = atlas[:used]
out = struct.pack("<4i2f", W, used, EM, SPREAD, 1.18, len(rec))
for cp, r in sorted(rec.items()): out += struct.pack("<i4h3f", cp, *r)
open(sys.argv[3], "wb").write(out + atlas.tobytes())
if len(sys.argv) > 4: Image.fromarray(atlas).save(sys.argv[4])
