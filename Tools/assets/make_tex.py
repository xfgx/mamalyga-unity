"""Набор фактур для игры: фото-материалы ambientCG (CC0) → Resources/Data/tex.bytes.

    python3 -I make_tex.py <папка для скачанного> <tex.bytes> [лист.jpg]

Каждый слой — не цвет, а «чем поверхность отличается от ровной краски»: среднее по слою 0.5, шейдер умножает цвет вершины на слой×2.
Поэтому один кирпич годится и для красного дома, и для жёлтого. Рельеф и тень в швах запечены сюда же.
Файл: int32 число слоёв, int32 сторона, дальше для каждого int32 длина и JPEG. Порядок слоёв = enum Tx в Gfx/Tex.cs.
"""
import io, os, struct, sys, urllib.request, zipfile, concurrent.futures as cf
import numpy as np
from PIL import Image, ImageDraw

SIDE = 512
# имя в игре, материал, контраст, сколько оставить своего оттенка, сила рельефа, доля кадра (1 — весь)
L = [
    ("Asphalt", "Asphalt031", 1.00, 0.6, 0.55, 1), ("Concrete", "Concrete031", 0.95, 0.5, 0.40, 1), ("Plaster", "PaintedPlaster017", 1.10, 0.6, 0.55, 1), ("Brick", "Bricks101", 1.00, 1.0, 0.55, 1),
    ("Planks", "Planks021", 1.00, 0.9, 0.55, 1), ("Wood", "Wood095", 1.30, 1.0, 0.30, 1), ("Card", "Cardboard004", 1.25, 0.15, 0.60, 1), ("Paint", "PaintedMetal004", 0.20, 0.0, 0.22, 1),
    ("Rib", "CorrugatedSteel005", 0.80, 0.0, 0.50, 1), ("Cloth", "Fabric030", 1.20, 0.3, 0.60, 1), ("Grass", "Grass004", 1.00, 1.0, 0.55, 1), ("Soil", "Ground037", 0.90, 0.35, 0.45, 1),
    ("Dirt", "Ground103", 1.00, 1.0, 0.55, 1), ("Roof", "RoofingTiles012A", 1.00, 1.0, 0.65, 1), ("Tile", "Tiles107", 1.00, 0.6, 0.40, 1), ("Pave", "PavingStones128", 1.10, 1.0, 0.50, 1),
    ("Rust", "Rust009", 0.75, 0.55, 0.40, 1), ("Straw", "ThatchedRoof001A", 1.10, 1.0, 0.45, 1), ("Leaf", "Moss003", 1.00, 1.0, 0.70, 1), ("Rock", "Rock058", 0.95, 0.8, 0.60, 1),
    ("Leather", "Leather030", 1.20, 0.6, 0.70, 1), ("Bark", "Bark012", 1.00, 1.0, 0.55, 1), ("Knit", "Fabric026", 0.80, 0.0, 0.80, 1), ("Corn", "Ground079L", 1.25, 1.0, 0.60, 1),
    ("Moon", "Snow014", 1.10, 0.4, 0.80, 1), ("Siding", "WoodSiding009", 1.00, 0.8, 0.60, 1), ("Stone", "PavingStones150", 1.00, 1.0, 0.60, 1), ("Old", "PaintedPlaster015", 0.90, 0.9, 0.55, 1),
]

def fetch(d, i):
    f = os.path.join(d, i + ".zip")
    if not os.path.exists(f):
        q = urllib.request.Request(f"https://ambientcg.com/get?file={i}_1K-JPG.zip", headers={"User-Agent": "texture-fetch/1.0"})
        b = urllib.request.urlopen(q, timeout=180).read(); open(f, "wb").write(b)
    return f

def layer(f, con, sat, rel):
    z = zipfile.ZipFile(f); names = z.namelist()
    def pic(k, mode):
        n = [x for x in names if x.endswith(f"_{k}.jpg")]
        if not n: return None
        im = Image.open(io.BytesIO(z.read(n[0]))).convert(mode); s = min(im.size); return np.asarray(im.crop((0, 0, s, s)).resize((SIDE, SIDE), Image.LANCZOS), np.float32) / 255
    c = pic("Color", "RGB"); nm = pic("NormalGL", "RGB"); ao = pic("AmbientOcclusion", "L")
    lum = c @ np.array([0.299, 0.587, 0.114], np.float32); g = lum / max(1e-3, lum.mean()); t = c / np.maximum(1e-3, c.reshape(-1, 3).mean(0))
    x = t * sat + g[..., None] * (1 - sat); x = np.maximum(1 + (x - 1) * con, 0.02)
    if nm is not None: x = x * (1 + rel * ((nm[..., 1:2] * 2 - 1) * 0.75 - (nm[..., 0:1] * 2 - 1) * 0.45))
    if ao is not None: x = x * (0.45 + 0.55 * (ao / max(1e-3, ao.mean()))[..., None])
    x = np.clip(x, 0, 3); x /= x.reshape(-1, 3).mean(0); return np.clip(x * 0.5, 0, 1)

def main(d, out, sheet=None):
    os.makedirs(d, exist_ok=True); fs = list(cf.ThreadPoolExecutor(6).map(lambda q: fetch(d, q[1]), L)); blobs = []; ims = []
    for q, f in zip(L, fs):
        x = layer(f, *q[2:5]); im = Image.fromarray((x * 255 + 0.5).astype(np.uint8)); b = io.BytesIO(); im.save(b, "JPEG", quality=86, subsampling=0); blobs.append(b.getvalue()); ims.append(im); print(f"{q[0]:9} {q[1]:20} {len(blobs[-1]) // 1024} КБ, разброс {x.std():.3f}")
    with open(out, "wb") as o:
        o.write(struct.pack("<ii", len(blobs), SIDE))
        for b in blobs: o.write(struct.pack("<i", len(b))); o.write(b)
    print("всего", os.path.getsize(out) // 1024, "КБ")
    if sheet:
        w = 230; s = Image.new("RGB", (7 * w, 4 * (w + 14)), "white"); dr = ImageDraw.Draw(s)
        for i, im in enumerate(ims): s.paste(im.resize((w - 4, w - 4), Image.LANCZOS), (i % 7 * w, i // 7 * (w + 14))); dr.text((i % 7 * w + 3, i // 7 * (w + 14) + w - 3), f"{i + 1} {L[i][0]}", fill="black")
        s.save(sheet, quality=90)

if __name__ == "__main__": main(*sys.argv[1:])
