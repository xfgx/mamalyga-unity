"""Карточки и общий лист из кадров skin_photo.py. usage: skin_cards.py <папка кадров> <sheet/parts.json> <куда>"""
from PIL import Image, ImageDraw, ImageFont, ImageFilter; import sys, json, pathlib
raw, partsf, out = map(pathlib.Path, sys.argv[1:4]); out.mkdir(parents=True, exist_ok=True); J = json.loads(partsf.read_text(encoding="utf8"))["skins"]
IDS = "regular courier customer local pigeon mamalyga cone gardener chef corn winter grandma martian influencer parcel birthday saint cauldron king".split()
F = lambda z: ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", z); ink = (34, 49, 95)
def put(A, n, k, x, y, s=1.):
    im = Image.open(raw / f"{n}_{k}.png").convert("RGBA"); im = im.resize((int(im.width * s), int(im.height * s)), Image.LANCZOS) if s != 1 else im; b = im.getchannel("A").getbbox()
    sh = Image.new("L", im.size, 0); cx = im.width // 2; fy = b[3] - 12 * s; ImageDraw.Draw(sh).ellipse((cx - 105 * s, fy - 20 * s, cx + 105 * s, fy + 22 * s), fill=70); sh = sh.filter(ImageFilter.GaussianBlur(9 * s)); A.paste(ink, (x, y), sh); A.paste(im, (x, y), im)
for i, n in enumerate(IDS):
    A = Image.new("RGB", (1560, 780), (222, 235, 250)); [put(A, n, k, 520 * k, 80) for k in range(3)]; d = ImageDraw.Draw(A); d.text((32, 22), f"{i + 1}. {J[i]['ru']}", font=F(44), fill=ink); A.save(out / f"{i + 1:02d}_{n}.jpg", quality=92)
W, H = 560, 430; A = Image.new("RGB", (W * 4, H * 5), (222, 235, 250)); d = ImageDraw.Draw(A)
for i, n in enumerate(IDS):
    x, y = i % 4 * W, i // 4 * H; [put(A, n, k, x + 5 + 270 * k, y + 52, .53) for k in range(2)]; d.text((x + 22, y + 16), f"{i + 1}. {J[i]['ru']}", font=F(28), fill=ink)
A.save(out / "00_all.jpg", quality=90)
