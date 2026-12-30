#!/usr/bin/env python3
"""SDF-атлас: Nunito Black (кириллица, OFL) + Noto Emoji (монохромные значки, OFL). Формат — см. Game/Gfx/TextKit.cs.
usage: make_font.py <Nunito[wght].ttf> <NotoEmoji[wght].ttf> <out.bytes> [preview.png]"""
import sys, struct, numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import distance_transform_edt as edt
EM, SPREAD, SS = 54, 9, 5
W, HT = 1024, 1600
txt = "".join(chr(c) for c in range(32, 127)) + "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя" + "«»—–…№×÷°±•·’“”₽"
emo = "👆📦🔊🔇🏆🔥💀👍👎🐦🎉⭐❤🧠📱🔔✨💪😎👑🥖🚌🥤🤡🗿👀🎁🔁✅❌🎲🙂😐😡💬⚡📳🎵🧢🛑⏸▶🔒🌽🍺🎣👵🛹🛒⚙🏠◀🧲🦘👕💰💳📺👽🐄🐶⚽🎤🕺💃🏗🎡🏘🏪🌃🚀🔧📷🌀❄💤👂🧦🍲🧵😭😱🤔🥳😴🥶🤯🙏👋🤝🥁🪩🛸🐷📈🍀💎🧾🫧🐟👢🥟🧅🧄🚗⏩🔋☁🌙☀🌧🚪🍞🎈👑👁⏳✋👇👉👈🎯📋🏅🏁🥇🥈🥉🗺🧹🐮🚦🪂🏐🎪🥾⏰🎖"
def load(path, wght, size):
    f = ImageFont.truetype(path, size); f.set_variation_by_axes([wght]); return f
fT, fE = load(sys.argv[1], 900, EM * SS), load(sys.argv[2], 700, int(EM * SS * .86))
emo = "".join(dict.fromkeys(emo)); gl = []
from fontTools.ttLib import TTFont
miss = [c for c in emo if ord(c) not in TTFont(sys.argv[2]).getBestCmap()]; assert not miss, miss
MAMA = "\ue000"  # свой значок валюты: круглая мамалыга, вынут клин
def mama():
    """Силуэт: каравай сверху-сбоку, разрезы ниткой и вынутый кусок."""
    n = int(EM * SS * 1.02); im = Image.new("L", (n, n), 0); d = ImageDraw.Draw(im); k = n / 100
    e = lambda x0, y0, x1, y1, c: d.ellipse([x0 * k, y0 * k, x1 * k, y1 * k], fill=c)
    pg = lambda c, *p: d.polygon([(x * k, y * k) for x, y in p], fill=c); ln = lambda w, *p: d.line([(x * k, y * k) for x, y in p], fill=0, width=int(w * k))
    e(1, 58, 99, 96, 255); e(6, 58, 94, 90, 0); e(9, 44, 91, 88, 255); d.rectangle([9 * k, 40 * k, 91 * k, 66 * k], fill=255); e(9, 14, 91, 66, 255)
    c = (50, 40); pg(0, c, (74, 74), (100, 66), (100, 44)); pg(255, (54, 46), (73, 62), (73, 84), (54, 66))
    for a in ((50, 14), (13, 28), (12, 54), (40, 66)): ln(4.2, c, a)
    return im, 0, -n * .86
for ch, f in [(MAMA, None)] + [(c, fT) for c in txt] + [(c, fE) for c in emo]:
    if f is None:
        im0, bx, by = mama(); pad = SPREAD * SS; w = (im0.width + 2 * pad + SS - 1) // SS * SS; h = (im0.height + 2 * pad + SS - 1) // SS * SS; im = Image.new("L", (w, h), 0); im.paste(im0, (pad, pad)); x0, y0, adv = bx, by, 1.06
    else: im = None; adv = f.getlength(ch) / (EM * SS)
    if im is None: x0, y0, x1, y1 = f.getbbox(ch, anchor="ls")
    if im is None and (x1 <= x0 or y1 <= y0): gl.append((ord(ch), None, 0, 0, adv)); continue
    if im is None:
        pad = SPREAD * SS; w = (x1 - x0 + 2 * pad + SS - 1) // SS * SS; h = (y1 - y0 + 2 * pad + SS - 1) // SS * SS
        im = Image.new("L", (int(w), int(h)), 0); ImageDraw.Draw(im).text((pad - x0, pad - y0), ch, font=f, fill=255, anchor="ls")
    a = np.asarray(im) > 127; d = (edt(a) - edt(~a)) / SS
    d = d.reshape(d.shape[0] // SS, SS, d.shape[1] // SS, SS).mean((1, 3))
    g = np.clip(127.5 + d / SPREAD * 127.5, 0, 255).astype(np.uint8)
    dy = 0.04 if f is fE or f is None else 0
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
