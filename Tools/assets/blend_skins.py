"""Скины героя: предметы на костях и накладки. Каждая функция — один скин; запускает make_blend.py. Инструменты — blend_kit.py."""
import math, numpy as np
rad = math.radians
def leaf(L, w, n=5): a = [(w * math.sin(math.pi * (i / n) ** .8), L * i / n) for i in range(n + 1)]; return a + [(-x, y) for x, y in a[-2:0:-1]]
def disc(r, n=14): return [(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n)) for i in range(n)]
def rnd(i): return (math.sin(i * 127.1) * 43758.5453) % 1

def regular():
    begin("regular"); q = Skinmap("cloth"); q.lay(q.shirt & (q.z < .70), 0xCFE0F5).lay(q.shirt & (q.s > .115) & (q.ax > .2), 0xCFE0F5).lay(q.shorts & (q.ax > .115) & (np.abs(q.y) < .028), W).lay(q.shorts & (q.z < .445), W).save("regular")
    item("bag", "Hips", [box((0, .165, .715), (.21, .085, .105), Y, .03, 3), box((0, .213, .725), (.15, .012, .014), N, .004, 1), ring((0, .012, .735), (.168, .150), .017, N, n=22)])

def customer():
    begin("customer"); P = [(0, .150, 1.075), (0, .172, 1.0), (0, .186, .90), (0, .200, .80), (0, .222, .70), (0, .262, .60), (0, .325, .525), (0, .400, .505), (0, .445, .550), (0, .430, .605), (0, .385, .600)]
    bars = {1: 0x7C8AA8, 3: 0x7C8AA8, 5: 0x7C8AA8}; item("check", "Chest", [ribbon(P, .215, .008, W, 4, 0)] + [box((x, y, z), (w, .008, .012), c, 0, 1, (r, 0, 0)) for x, y, z, w, c, r in ((-.02, .190, .955, .13, N, .13), (-.035, .195, .925, .10, 0x8FA0C0, .13), (-.02, .200, .893, .13, 0x8FA0C0, .13), (-.045, .206, .860, .08, 0x8FA0C0, .15), (-.01, .212, .826, .15, R, .18))] + [box((-.07 + .017 * i, .232, .715), (.006 + .005 * (i % 3), .008, .06), N, 0, 1, (.28, 0, 0)) for i in range(9)])
    item("tape", "Chest", box((0, .158, 1.062), (.15, .012, .05), Y, .004, 1, (.25, .08, 0)))
    item("sack", "HandR", [lathe([(.0, 0), (.085, .005), (.105, .07), (.095, .17), (.035, .235), (.045, .262)], [0xF4F7FC, 0xF4F7FC, 0xF4F7FC, R, 0xF4F7FC], (-.49, 0, .39), n=12), tube([(-.52, 0, .63), (-.50, 0, .68), (-.46, 0, .68), (-.455, 0, .63)], .009, R, 5)])

def local():
    begin("local"); q = Skinmap("cloth"); st = lambda v, w=.0075: sum((np.abs(v - k * .021) < w) for k in (-1, 0, 1)) > 0
    q.lay(q.shirt & q.arm & st(np.abs(q.a) * .062 - .097), W).lay(q.shorts & (q.ax > .10) & st(q.y), W).lay(q.shirt & (np.abs(q.x) < .006) & (q.y < 0) & ~q.arm, Y).lay(q.shirt & (q.z > 1.028) & (q.ax < .1), W).lay(q.shirt & (q.z < .692), W).save("local")
    item("chain", "Chest", [ring((0, -.055, 1.030), (.112, .135), .013, Y, (rad(38), 0, 0), 20, 6), ball((0, -.178, .945), (.034, .014, .034), Y, seg=12, rings=6)])
    item("bag", "Chest", [box((.035, .178, .855), (.215, .075, .155), N, .035, 3), box((.035, .218, .885), (.165, .010, .012), Y, .003, 1), box((.035, .219, .825), (.12, .012, .06), 0x3A4C85, .012, 2), tube([(-.06, .165, .93), (-.12, .11, 1.045), (-.125, 0, 1.075), (-.09, -.12, 1.02), (0, -.165, .92), (.10, -.145, .80), (.168, -.02, .735), (.155, .12, .78)], .014, 0x4A5C98, 6)])
    item("seeds", "HandR", [cyl((-.50, -.015, .555), (-.50, -.055, .74), .004, .062, 0xF3E9D2, 0, 12)] + [ball((-.50 + .032 * math.cos(i * 1.1), -.056 + .032 * math.sin(i * 1.1), .742 + .008 * (i % 2)), (.017, .012, .010), N if i % 2 else 0x3A4470, (0, .4 * i, i), 6, 4) for i in range(7)])
    item("shell", "Chest", [ball((.11 + .03 * i, .02 - .03 * (i % 2), 1.062 - .022 * i), (.016, .010, .006), 0xF3E9D2, (0, .3, i * 1.3), 6, 4) for i in range(3)])

def pigeon():
    begin("pigeon"); A, B, D = 0x9AA7BC, 0x7C8AA6, 0x4C5878; s7 = .70711
    def feathers(o, along, n, L, w, col, tilt):  # перья вниз от руки
        r = []
        for i in range(n): p = Vector(o) + Vector(along) * i; r.append(plate(leaf(L * (1 - .08 * abs(i - n / 2)), w), .016, col[i % len(col)], p + Vector((0, .012 * (i % 2), 0)), (s7, 0, -s7), (-s7 * .55 + tilt, .16, -s7), .006))
        return r
    wa = item("wingupL", "ArmL", feathers((.185, .035, .955), (.048, 0, -.048), 3, .24, .050, (B, A), .05)); wf = item("wingL", "ForeL", feathers((.325, .035, .815), (.044, 0, -.044), 4, .27, .046, (A, D, B), .10))
    for o, b_ in ((wa, "ArmR"), (wf, "ForeR")): item(o.name.split("_")[1][:-1] + "R", b_, flip(o))
    item("tail", "Hips", [plate(leaf(.34, .055), .016, (D if i % 2 else B), (0, .125 + .008 * abs(i), .695), (math.cos(rad(17 * i)), 0, -math.sin(rad(17 * i))), (math.sin(rad(17 * i)) * .8, .80, -.42), .006) for i in range(-2, 3)] + [ball((0, .125, .70), (.10, .07, .06), B, seg=12, rings=7)])
    item("beak", "Head", [cyl((0, -.250, 1.338), (0, -.425, 1.296), .070, .010, 0xFFA63D, .008, 12), cyl((0, -.245, 1.292), (0, -.375, 1.272), .052, .010, 0xE8852A, .006, 10)] + both(ball((.026, -.300, 1.385), (.034, .034, .024), W, (rad(12), 0, 0), 10, 6)))
    q = Skinmap("body"); w = q.z + .012 * np.sin(q.a * 9); neck = ~q.arm & (w > .985) & (q.z < 1.165); q.lay(neck, 0x2FAF8F).lay(neck & (np.sin(q.a * 5 + q.z * 60) > .15), 0x8E5BD0).lay(neck & (np.sin(q.a * 5 + q.z * 60) > .75), 0xE06AB8).lay(q.torso & (q.z < .80) & (q.y < 0) & (np.sin(q.a * 11) * .012 + q.z < .79), 0xC3CDDD).lay(q.leg & (q.z < .40), 0xFF7A4F).save("pigeon")

def mamalyga():
    begin("mamalyga"); q = Skinmap("body"); g = np.random.default_rng(3); P = np.stack([q.x, q.y, q.z], -1)[q.on]; from_ = P[g.integers(0, len(P), 620)]; from scipy.spatial import cKDTree; d, i = cKDTree(from_).query(P); m = np.zeros(q.on.shape, bool)
    for lim, sel, h in ((.0105, 0, 0xFFE58A), (.0085, 1, 0xE89F12), (.0065, 2, 0xFFF3C4)): m = np.zeros(q.on.shape, bool); m[q.on] = (d < lim) & (i % 3 == sel); q.lay(m, h)
    q.save("mamalyga"); red, wh = 0xE0283C, 0xFFFFFF
    item("napkin", "Chest", [ring((0, -.005, 1.075), (.092, .096), .032, red, (rad(6), 0, 0), 18, 7), ribbon([(0, -.105, 1.085), (0, -.160, 1.02), (0, -.172, .94), (0, -.172, .86), (0, -.170, .785)], [.13, .22, .19, .11, .015], .010, lambda i, j: red if (i + j) % 2 else wh, 6, -.10)])
    item("fork", "Chest", [cyl((.02, .10, .90), (.06, .40, 1.10), .015, .019, 0xC9D6EA, .004, 10), ball((.062, .415, 1.11), (.026, .034, .026), 0xC9D6EA, (rad(-30), 0, 0), 10, 6), ball((.02, .128, .912), (.075, .030, .075), 0xFFE58A, (rad(-30), 0, 0), 12, 7)])
    item("steam", "Head", [tube([(x + .030 * math.sin(k * 1.5 + x * 9), y, 1.83 + .055 * k) for k in range(6)], [.004, .019, .022, .019, .013, .003], W, 6, sub=2) for x, y in ((-.10, .03), (.02, -.04), (.12, .05))])
    item("cream", "Head", [lathe([(0, .0), (.11, .0), (.125, .018), (.09, .045), (.05, .062), (.055, .078), (.02, .105), (0, .112)], W, (0, 0, 1.795), n=14)] + [box((.09 * math.cos(a), .09 * math.sin(a), 1.842), (.03, .028, .028), 0xF7F1DF, .005, 1, (a, a, 0)) for a in (.4, 1.9, 3.3, 4.8)])

def cone():
    begin("cone"); O = 0xFF7A1F; q = Skinmap("cloth"); q.lay(q.shirt & ~q.arm & (q.z > .79) & (q.z < .90), O).lay(q.shirt & ~q.arm & (q.z > .825) & (q.z < .865), 0xFFE14A).lay(q.shirt & (q.s > .10) & q.arm, O).lay(q.shorts & (q.z < .50) & (q.z > .455), W).save("cone")
    b = Skinmap("body"); b.lay(b.leg & (b.z < .37) & (b.z > .29), W).lay(b.arm & (b.s > .30) & (b.s < .36), W).save("cone")
    item("skirt", "Hips", [box((0, 0, .705), (.50, .46, .038), O, .018, 3), lathe([(.215, .70), (.175, .765), (.172, .80)], [O, O], n=18), lathe([(.196, .735), (.182, .758)], W, n=18)] + [box((sx * .225, sy * .205, .682), (.06, .06, .02), N, .008, 1) for sx in (-1, 1) for sy in (-1, 1)])
    a = [(-.018, .08), (-.018, -.01), (-.062, -.01), (0, -.085), (.062, -.01), (.018, -.01), (.018, .08)]; c, s = math.cos(rad(40)), math.sin(rad(40)); ar = [(x * c - y * s, x * s + y * c) for x, y in a]
    item("sign", "Chest", [cyl((0, .150, .955), (0, .176, .955), .172, .172, W, .006, 24), cyl((0, .158, .955), (0, .186, .955), .152, .152, 0x2F5BE8, .004, 24), plate(ar, .016, W, (0, .190, .955), (-1, 0, 0), (0, 0, 1), .004)])
    item("lamp", "Head", [cyl((0, 0, 2.0), (0, 0, 2.035), .042, .042, N, .006, 12), lathe([(.036, 0), (.040, .03), (.030, .066), (0, .078)], 0xFFB81F, (0, 0, 2.032), n=12)])

def gardener():
    begin("gardener"); C, D = 0x35B77A, 0x23875A; q = Skinmap("cloth"); chk = (np.floor(q.x / .035) + np.floor(q.z / .035)) % 2 == 0; q.lay(q.shorts & (q.x > .03) & (q.x < .135) & (q.z > .49) & (q.z < .585) & (q.y > 0) & chk, 0xE0283C).lay(q.shorts & (q.x > .03) & (q.x < .135) & (q.z > .49) & (q.z < .585) & (q.y > 0) & ~chk, W)
    q.lay(q.shorts & (q.x < -.04) & (q.x > -.13) & (q.z > .60) & (q.z < .68) & (q.y < 0), 0x35B7F5).lay(q.shirt & (np.abs(q.ax - .085) < .017) & ~q.arm, 0x6FA34A).save("gardener")
    y = .275; item("can", "Chest", [lathe([(0, .74), (.115, .74), (.122, .76), (.122, .93), (.112, .955), (.112, .955), (.09, .955)], [D, C, C, D, D, D], (0, y, 0), n=16), ring((0, y, .845), .124, .010, Y, n=18, m=5), cyl((.095, y, .79), (.255, y + .015, 1.0), .034, .020, C, 0, 10), cyl((.250, y + .015, .985), (.285, y + .02, 1.035), .022, .058, Y, .004, 12), tube([(-.10, y, .80), (-.205, y, .82), (-.215, y, .92), (-.105, y, .955)], .016, D, 6), tube([(-.075, y, .95), (-.05, y, 1.04), (.05, y, 1.04), (.075, y, .95)], .014, D, 6)])
    item("straps", "Chest", both(tube([(.085, .16, 1.03), (.10, .09, 1.075), (.10, -.03, 1.07), (.095, -.145, .97), (.09, -.165, .84), (.08, -.158, .74)], .0125, 0x8A5A2B, 6)))
    item("pot", "Hips", [lathe([(0, 0), (.040, 0), (.056, .085), (.062, .085), (.062, .105), (.050, .105), (0, .095)], [0xD9693A] * 4 + [0x7A4A2B] * 2, (-.215, -.02, .585), n=12), tube([(-.215, -.02, .68), (-.213, -.02, .73), (-.217, -.022, .765)], .008, D, 5)] + [plate(leaf(.075, .024, 4), .008, C, (-.215, -.02, .745 + .012 * i), (math.cos(i * 2.1), math.sin(i * 2.1), 0), (math.cos(i * 2.1 + 1.57) * .8, math.sin(i * 2.1 + 1.57) * .8, .6), .003) for i in range(3)])
    item("sprout", "Head", [tube([(0, 0, 1.80), (.012, 0, 1.87), (0, 0, 1.93)], .012, D, 6)] + [plate(leaf(.15, .048), .014, C, (0, 0, 1.915), (0, 1, 0), (sx, 0, .55), .006) for sx in (-1, 1)])

def chef():
    begin("chef"); q = Skinmap("cloth"); ap = ((q.shirt & ~q.arm & (q.ax < .105) & (q.z < .97)) | (q.shorts & (q.ax < .16))) & (q.y < 0); q.lay(ap, 0xE0283C).lay(ap & (np.abs((q.x / .042) % 1 - .5) < .17), W).lay((q.shirt & (q.z < .715) & (q.z > .685)) , 0xB01C2E).save("chef")
    item("bow", "Hips", both(ball((.105, .195, .735), (.105, .040, .062), R, (0, rad(-16), 0), 12, 8), ribbon([(.03, .185, .72), (.055, .215, .64), (.085, .245, .56), (.105, .262, .50)], [.05, .065, .075, .08], .014, R, 2)) + [ball((0, .205, .735), (.036, .042, .042), 0xB01C2E, seg=10, rings=7)])
    item("scarf", "Chest", [ring((0, -.005, 1.075), (.092, .096), .030, R, (rad(6), 0, 0), 18, 7), ball((0, -.125, 1.045), (.03, .026, .026), 0xB01C2E, seg=10, rings=6)] + both(plate([(0, 0), (.035, -.075), (-.012, -.085)], .014, R, (.012, -.142, 1.04), (1, 0, 0), (.15, 0, 1), .005)))
    item("ladle", "Chest", [cyl((-.150, .170, .72), (.105, .195, 1.13), .015, .013, 0xC9D6EA, 0, 8), lathe([(0, -.055), (.045, -.046), (.072, -.015), (.078, .012), (.066, .012), (.038, -.018), (0, -.025)], [0xC9D6EA] * 4 + [Y, Y], (.135, .20, 1.185), (rad(-62), rad(20), 0), 14), ring((-.158, .170, .705), .020, .008, 0xC9D6EA, (rad(90), 0, 0), 10, 5)])
    item("moustache", "Head", both(tube([(.006, -.300, 1.288), (.055, -.300, 1.268), (.108, -.272, 1.283), (.135, -.250, 1.325), (.112, -.268, 1.345)], [.017, .025, .018, .011, .006], N, 7)))

def corn():
    begin("corn"); q = Skinmap("body"); rows = np.floor(q.z / .036); per = np.where(q.head, 26, np.where(q.arm, 9, np.where(q.leg, 11, 16))); u = q.a / (2 * np.pi) * per + (rows % 2) * .5; v = q.z / .036
    r2 = q.s / .034; v = np.where(q.arm, r2, v); du = (u % 1 - .5) * 2; dv = (v % 1 - .5) * 2; e = np.abs(du) ** 3 + np.abs(dv) ** 3; cap = q.head & (q.z > 1.60); hsh = (np.sin(np.floor(u) * 12.9 + np.floor(v) * 78.2) * 43758.5) % 1; face = q.head & (q.y < -.14) & (q.ax < .20) & (q.z > 1.20)
    q.lay(~cap & ~face & (e > .62), 0xDFA316).lay(~cap & ~face & (e <= .62) & (hsh > .72), 0xFFE773).lay(~cap & ~face & (e <= .62) & (hsh < .16), 0xF2B92A).save("corn")
    c = Skinmap("cloth"); c.lay(c.shirt & (np.abs((c.a * 5 / np.pi) % 1 - .5) < .05) & ~c.arm, 0x3E8E37).lay(c.shirt & (c.z < .70 + .02 * np.sin(c.a * 10)), 0x3E8E37).save("corn")
    g, d = 0x58B947, 0x3E8E37; L = lambda x, w, z0, bend, col: ribbon([(x, .150, 1.075), (x * 1.25, .185 + bend * .2, .98), (x * 1.6, .205 + bend * .5, .86), (x * 1.9, .235 + bend * .9, .74), (x * 2.1, .290 + bend * 1.3, z0 + .03), (x * 2.2, .345 + bend * 1.6, z0)], [w * .45, w * .9, w, w * .85, w * .45, .008], .012, lambda i, j: d if j in (2, 3) else col, 6, .10)
    item("husk", "Chest", [L(0, .20, .62, .02, g)] + both(L(.062, .17, .60, .0, 0x7BCB5A)))
    item("collar", "Chest", [plate(leaf(.17, .050), .012, g if i % 2 else 0x7BCB5A, (.075 * math.sin(a), -.075 * math.cos(a), 1.065), (math.cos(a), math.sin(a), 0), (math.sin(a) * .9, -math.cos(a) * .9, .32), .005) for i, a in enumerate(2 * math.pi * k / 9 for k in range(9))])
    item("silk", "Head", [tube([(.03 * math.cos(a), .03 * math.sin(a), 1.66), (.07 * math.cos(a), .07 * math.sin(a), 1.83), (.12 * math.cos(a), .12 * math.sin(a), 1.90), (.17 * math.cos(a), .17 * math.sin(a), 1.86 + .02 * (i % 2))], [.012, .012, .010, .004], 0xE9A03A if i % 2 else 0xC9702A, 5, sub=2) for i, a in enumerate(2 * math.pi * k / 7 for k in range(7))])

def winter():
    begin("winter"); F1, F2, C = 0x8A5A3A, 0xA8734B, 0x3E6B4F
    dome = lathe([(.297, 1.455), (.300, 1.50), (.275, 1.585), (.21, 1.665), (.11, 1.71), (0, 1.722)], C, n=20)
    fur = [ring((0, 0, 1.500), (.284, .284), .060, F1, (rad(-5), 0, 0), 24, 8), ring((0, 0, 1.545), (.272, .272), .040, F2, (rad(-5), 0, 0), 24, 6)]
    front = [ball(onhead(0, 47, .300), (.175, .060, .105), F1, (rad(-30), 0, 0), 16, 9), ball(onhead(0, 50, .318), (.135, .050, .072), F2, (rad(-32), 0, 0), 14, 8)]
    item("hat", "Head", [dome] + front); item("furhat", "Head", fur)
    item("flaps", "Head", both(ball((.345, .02, 1.335), (.050, .092, .150), F1, (0, rad(-24), 0), 12, 8), ball((.375, .02, 1.225), (.046, .078, .062), F2, (0, rad(-30), 0), 10, 6), tube([(.395, .02, 1.18), (.425, .02, 1.10), (.418, .03, 1.03)], .009, N, 5)) + [ball(onhead(0, 48, .374), (.040, .018, .034), Y, (rad(-40), 0, 0), 10, 6)])
    stripe = lambda i, j: W if i % 3 == 2 else R
    item("scarf", "Chest", [ring((0, 0, 1.085), (.115, .118), .050, R, (rad(5), 0, 0), 20, 8), ribbon([(.06, .12, 1.09), (.075, .195, 1.04), (.085, .225, .95), (.09, .245, .85), (.095, .275, .75), (.10, .320, .66), (.105, .375, .60), (.11, .425, .585)], .115, .026, stripe, 3)] + [cyl((.11 + x, .420, .588), (.112 + x * 1.1, .475, .578), .011, .008, W, 0, 5) for x in (-.044, -.015, .015, .044)])
    m = both(ball((.525, -.012, .615), (.082, .098, .118), R, (0, rad(-45), 0), 12, 8), ball((.462, -.092, .655), (.036, .046, .040), R, (0, rad(-45), 0), 8, 6), cyl((.408, -.010, .727), (.452, -.010, .683), .064, .070, W, .010, 14)); item("mittenL", "HandL", m[0::2]); item("mittenR", "HandR", m[1::2])
    q = Skinmap("cloth"); z = q.z; t = np.abs(((q.a * 7 / np.pi) % 1) - .5) * 2; q.lay(q.shirt & ~q.arm & (z > .80) & (z < .93), W).lay(q.shirt & ~q.arm & (np.abs(z - .865 - (t - .5) * .05) < .013), C).lay(q.shirt & ~q.arm & ((np.abs(z - .785) < .006) | (np.abs(z - .945) < .006)), W).lay(q.shirt & (z < .695), 0x9E2C3D).lay(q.shirt & (q.s > .112) & q.arm, W).save("winter")

def grandma():
    begin("grandma"); q = Skinmap("cloth"); u = (np.abs(((q.a * 9 / np.pi) % 1) - .5) * 2); knit = q.shirt & ~q.arm; q.lay(knit & (np.abs(((q.z + u * .012) / .030) % 1 - .5) < .10), 0xF08CC4).lay(q.shirt & (q.z < .70), 0xF7B4DA).lay(q.shirt & q.arm & (q.s > .11), 0xF7B4DA).lay(q.shirt & (q.ax < .014) & (q.y < 0), 0xF7B4DA)
    for z0 in (.74, .81, .88, .95): q.lay(q.shirt & (q.y < 0) & (q.x ** 2 + (q.z - z0) ** 2 < .011 ** 2), Y)
    q.lay(q.shorts & (((q.x / .045 + np.floor(q.z / .045) * .5) % 1 - .5) ** 2 + ((q.z / .045) % 1 - .5) ** 2 < .045), 0xFFE58A).save("grandma")
    V, F = 0x7A4FA0, (0xE0283C, 0xFFC62E, 0xFF8AC0); sh = ribbon([(0, .100, 1.095), (0, .165, 1.03), (0, .188, .95), (0, .200, .86), (0, .212, .77), (0, .226, .685)], [.24, .44, .36, .26, .15, .02], .014, lambda i, j: 0x9266BC if j in (0, 7) else V, 8, .16)
    fl = [q_ for k, (x, y, z) in enumerate(((0, .200, .955), (-.092, .186, .985), (.092, .186, .985), (0, .216, .845))) for q_ in [cyl((x + .022 * math.cos(a), y - .004, z + .022 * math.sin(a)), (x + .022 * math.cos(a), y + .008, z + .022 * math.sin(a)), .017, .015, F[k % 3], 0, 6) for a in (2 * math.pi * i / 5 for i in range(5))] + [cyl((x, y, z), (x, y + .013, z), .013, .011, W, 0, 6)]]
    item("shawl", "Chest", [sh] + fl); item("shawlfront", "Chest", both(ribbon([(.105, .02, 1.085), (.115, -.08, 1.05), (.085, -.150, .97), (.035, -.178, .90)], [.09, .10, .085, .04], .014, V, 2)) + [ball((0, -.185, .905), (.028, .020, .024), F[1], seg=10, rings=6)])
    item("glasses", "Head", both(ring((.100, -.300, 1.435), .075, .010, 0xC9893A, (rad(90), 0, rad(18)), 18, 5), tube([(.172, -.268, 1.445), (.245, -.17, 1.45), (.285, -.04, 1.45)], .009, 0xC9893A, 5)) + [tube([(-.03, -.318, 1.44), (0, -.325, 1.452), (.03, -.318, 1.44)], .009, 0xC9893A, 5)])
    c = Vector((-.50, 0, .455)); net = [tube([c + Vector((.095 * math.cos(a + t * .9) * math.sin(rad(28 + 130 * t)), .075 * math.sin(a + t * .9) * math.sin(rad(28 + 130 * t)), .10 * math.cos(rad(28 + 130 * t)))) for t in (0, .33, .66, 1)], .0055, 0x35B77A, 4, sub=2) for a0 in range(7) for a in [a0 * 2 * math.pi / 7]]; net += [tube([c + Vector((.095 * math.cos(a - t * .9) * math.sin(rad(28 + 130 * t)), .075 * math.sin(a - t * .9) * math.sin(rad(28 + 130 * t)), .10 * math.cos(rad(28 + 130 * t)))) for t in (0, .5, 1)], .0055, 0x35B77A, 4, sub=2) for a in (i * 2 * math.pi / 7 for i in range(7))]
    item("net", "HandR", net + [tube([(-.535, 0, .545), (-.52, 0, .66), (-.47, 0, .67), (-.465, 0, .545)], .008, 0x35B77A, 5)]); item("pies", "HandR", [ball(c + Vector(p), (.052, .036, .030), k, (0, r_, r_ * 2), 10, 6) for p, r_, k in (((-.030, .012, -.035), .3, 0xD98E3A), ((.034, -.008, -.030), -.4, 0xE7A24C), ((0, .010, .020), .1, 0xD98E3A), ((.012, -.014, .062), .7, 0xE7A24C))])

def martian():
    begin("martian"); M, D = 0xC9D6EA, 0x8FA0C0; y = .27; q = Skinmap("cloth"); q.lay(q.shirt & (np.abs(np.abs(q.x) - .075 - (q.z - .85) * .2) < .008) & ~q.arm, 0x57E08A).lay(q.shirt & (q.z < .705), 0x57E08A).lay(q.shirt & q.arm & (q.s > .108), 0x57E08A).lay(q.shorts & (q.z < .455), 0x57E08A).save("martian")
    item("saucer", "Chest", [lathe([(0, -.050), (.07, -.052), (.175, -.012), (.200, .004), (.175, .022), (.095, .052)], [D, D, M, M, M], (0, y, .90), (rad(-90), 0, 0), 24), lathe([(.095, .045), (.085, .085), (.050, .112), (0, .120)], 0x7DE8F2, (0, y, .90), (rad(-90), 0, 0), 16)] + [ball((.148 * math.cos(a), y + .032, .90 + .148 * math.sin(a)), .020, (Y, R, 0x57E08A)[k % 3], seg=8, rings=5) for k, a in enumerate(2 * math.pi * i / 9 for i in range(9))])
    item("jets", "Chest", both(cyl((.085, y - .01, .735), (.085, y - .01, .665), .030, .044, D, .005, 12), lathe([(.036, 0), (.040, -.03), (.022, -.085), (0, -.125)], [Y, 0xFF9A2E, 0xFF6A2E], (.085, y - .01, .668), n=10)))
    item("eye", "Head", [ball(onhead(180, 8, .262), (.092, .046, .092), W, seg=16, rings=10), ball(onhead(180, 8, .302), (.044, .016, .050), N, seg=12, rings=8), ball(onhead(176, 12, .316), (.012, .006, .012), W, seg=6, rings=5), lathe([(.100, 0), (.092, .036), (.060, .062), (0, .074)], 0x43B53A, onhead(180, 24, .250), (rad(-62), 0, 0), 14)])

def influencer():
    begin("influencer"); q = Skinmap("cloth"); d = q.shirt & ~q.arm; st = np.abs(((q.x + q.z * .6) / .07) % 1 - .5) < .14; q.lay(d & (q.z < .80) & st, 0xFF9ACB).lay(q.shirt & (q.z < .69), 0xB7E84F).lay(q.shirt & q.arm & (q.s > .112), 0xB7E84F).lay(q.shorts & (q.ax > .11) & (np.abs(q.y) < .03), 0xB7E84F).save("influencer")
    c = (0, .30, 1.43); item("ring", "Chest", [ring(c, .385, .034, 0xFFF6DC, (rad(90), 0, 0), 30, 8), ring((0, .325, 1.43), .385, .026, 0x4A5878, (rad(90), 0, 0), 30, 6)])
    item("stand", "Chest", [cyl((0, .325, 1.04), (0, .235, .84), .017, .020, 0x4A5878, 0, 8), box((0, .185, .86), (.17, .085, .21), 0x4A5878, .03, 3), box((0, .232, .90), (.09, .012, .012), 0xB7E84F, .003, 1), box((0, .232, .87), (.09, .012, .012), W, .003, 1)] + both(tube([(.07, .16, .96), (.10, .08, 1.08), (.10, -.05, 1.07), (.10, -.150, .96), (.115, -.12, .84), (.13, .04, .79), (.08, .16, .80)], .012, 0x4A5878, 6)))
    item("stick", "HandR", [tube([(-.475, .03, .66), (-.50, -.06, .655), (-.535, -.30, .70)], .011, 0x4A5878, 6), cyl((-.476, .05, .660), (-.495, -.045, .655), .019, .019, 0xFF5CA8, .005, 10), box((-.54, -.325, .735), (.085, .014, .155), N, .010, 2, (rad(12), 0, 0)), box((-.54, -.317, .735), (.070, .010, .135), 0x7DE8F2, .003, 1, (rad(12), 0, 0)), ball((-.54, -.310, .752), (.016, .006, .015), R, seg=8, rings=5)])

def parcel():
    begin("parcel"); T, D = 0xF0DDB8, 0x7A4A16; b = Skinmap("body"); x, z = b.x, b.z; t = b.torso & ((np.abs(x - (z - .87) * .75) < .024) | (np.abs(x + (z - .87) * .75) < .024)); b.lay(t, T).lay(b.arm & (np.abs(b.s - .17) < .02), T).lay(b.leg & (np.abs(b.z - .33) < .018), T).save("parcel")
    c = Skinmap("cloth"); c.lay(c.shorts & (np.abs(c.z - .60) < .022), T).lay(c.shorts & (c.ax < .02), T).save("parcel")
    B, L = 0xD9B98C, 0xC9A472; o = [box((sx * .345, .01, 1.52), (.018, .66, .50), B, .006, 1) for sx in (-1, 1)] + [box((0, .335, 1.52), (.69, .018, .50), B, .006, 1), box((0, -.325, 1.70), (.69, .018, .14), B, .006, 1)]
    o += [box((sx * .455, .01, 1.835), (.25, .66, .014), L, .005, 1, (0, rad(-28 * sx), 0)) for sx in (-1, 1)] + [box((0, .455, 1.822), (.69, .25, .014), L, .005, 1, (rad(22), 0, 0)), box((0, -.445, 1.825), (.69, .25, .014), L, .005, 1, (rad(-24), 0, 0)), box((0, .347, 1.52), (.075, .008, .50), T, .002, 1)]
    item("hat", "Head", o); yb = .349; X, Z = (-1, 0, 0), (0, 0, 1); up = [(-.014, -.055), (-.014, .012), (-.040, .012), (0, .060), (.040, .012), (.014, .012), (.014, -.055)]
    glass = [(-.040, .055), (.040, .055), (.030, .005), (.007, -.010), (.007, -.042), (.028, -.055), (-.028, -.055), (-.007, -.042), (-.007, -.010), (-.030, .005)]; umb = [(.058 * math.cos(a), .058 * math.sin(a)) for a in (math.pi * i / 8 for i in range(9))]
    item("marks", "Head", [plate(up, .008, D, (x, yb, 1.615), X, Z, 0) for x in (-.245, -.150)] + [box((-.1975, yb, 1.545), (.18, .008, .012), D, 0, 1), plate(glass, .008, R, (.195, yb, 1.60), X, Z, 0), plate(umb, .008, D, (.195, yb, 1.415), X, Z, 0), tube([(.195, yb, 1.415), (.195, yb, 1.375), (.212, yb, 1.362), (.222, yb, 1.378)], .006, D, 4), box((-.195, yb, 1.42), (.17, .010, .10), W, .004, 1)] + [box((-.255 + .017 * i, yb + .006, 1.415), (.005 + .004 * (i % 3 == 0), .006, .060), N, 0, 1) for i in range(8)])
    g = []; 
    for k in range(3):
        for i in range(13): a = 2 * math.pi * (i + .5 * (k % 2)) / 13; g.append(ball((.200 * math.sin(a), .170 * -math.cos(a), .700 + .046 * k), .026, 0xBFE9FF if (i + k) % 2 else 0xE3F6FF, seg=6, rings=4))
    item("bubble", "Hips", g)

def birthday():
    begin("birthday"); q = Skinmap("cloth"); g = np.random.default_rng(5); P = np.stack([q.x, q.y, q.z], -1)[q.on]; from scipy.spatial import cKDTree; d, i = cKDTree(P[g.integers(0, len(P), 130)]).query(P)
    for k, h in enumerate((0xE0283C, 0xFFE14A, W, 0x57E08A, 0x8E4DFF)): m = np.zeros(q.on.shape, bool); m[q.on] = (d < .0115) & (i % 5 == k); q.lay(m, h)
    q.save("birthday"); hub = Vector((0, .20, 1.0)); cols = (0xE0283C, 0xFFE14A, 0x35B7F5, 0x57E08A, 0x8E4DFF); pos = ((-.30, .34, 1.72), (.02, .40, 1.98), (.32, .33, 1.70), (-.15, .52, 1.50), (.20, .52, 1.46))
    for k, (p, c) in enumerate(zip(pos, cols)): p = Vector(p); d_ = (p - hub).normalized(); r = look(d_); item("balloon%d" % k, "Chest", [lathe([(0, -.165), (.022, -.160), (.012, -.142), (.075, -.100), (.125, -.020), (.130, .045), (.095, .110), (.045, .138), (0, .145)], c, p, r, 14), tube([hub, hub.lerp(p, .45) + Vector((.02, .01, 0)), p - d_ * .155], .0045, W, 4, sub=2)])
    item("gift", "Chest", [box((0, .205, .93), (.20, .115, .17), 0x8E4DFF, .018, 2), box((0, .205, .93), (.042, .121, .176), Y, .005, 1), box((0, .205, .93), (.206, .042, .176), Y, .005, 1)] + both(ball((.040, .205, 1.036), (.040, .018, .026), Y, (0, rad(-24), 0), 10, 6)))
    item("cream", "Head", [ball((0, -.322, 1.352), (.046, .036, .040), W, seg=12, rings=8), ball((.012, -.352, 1.376), (.020, .017, .018), W, seg=8, rings=6), ball((.125, -.262, 1.30), (.030, .016, .024), W, (0, 0, .4), 8, 6)])

def saint():
    begin("saint"); g_ = 0xFFC62E; q = Skinmap("cloth"); q.lay(q.shirt & (q.z < .70), g_).lay(q.shirt & q.arm & (q.s > .110), g_).lay(q.shorts & (q.z < .452), g_).lay(q.shirt & (q.z > 1.03) & (q.ax < .1), g_).lay(q.shirt & (q.y < 0) & (((q.ax / .040) ** 2 + ((q.z - .885) / .036) ** 2 - 1) ** 3 - (q.ax / .040) ** 2 * ((q.z - .885) / .036) ** 3 < 0), 0xE0283C).save("saint")
    lobe = lambda o, d, L, w, c: ball(Vector(o) + Vector(d).normalized() * L * .5, (w, .030, L * .56), c, Vector(d).to_track_quat("Z", "X"), 12, 8); W2, B2 = 0xFFFFFF, 0xDCE9FA
    wing = [lobe((.05, .185, .93), (1, .22, .95), .48, .098, W2), lobe((.05, .195, .91), (1, .26, .45), .44, .092, B2), lobe((.05, .190, .89), (1, .24, .02), .37, .085, W2), lobe((.05, .195, .87), (1, .20, -.45), .28, .070, B2)]
    item("wingL", "Chest", wing + [ball((.055, .175, .91), (.062, .042, .085), W2, seg=12, rings=8)]); w = parts("saint")[-1]; item("wingR", "Chest", flip(w))
    item("handles", "Chest", both(tube([(.375, .28, 1.27), (.385, .29, 1.35), (.425, .295, 1.365), (.45, .295, 1.29)], .012, W2, 6)))
    item("wire", "Head", [tube([(0, .262, 1.52), (.012, .305, 1.60), (-.014, .300, 1.66), (.012, .262, 1.72), (0, .215, 1.775), (0, .200, 1.80)], .009, 0x8FA0C0, 5), box((0, .278, 1.500), (.085, .016, .045), 0xF3D9A8, .005, 1, (rad(-28), 0, .15))])

def cauldron():
    begin("cauldron"); I, D, M = 0x3C4A6E, 0x2B3354, 0xFFC62E; b = Skinmap("body"); riv = lambda z0, n, r=.011: (((b.a * n / (2 * np.pi)) % 1 - .5) * 2 * np.pi / n * .135) ** 2 + (b.z - z0) ** 2 < r * r
    b.lay(b.torso & (np.abs(b.z - .985) < .022), 0x6A7AA2).lay(b.torso & (np.abs(b.z - .79) < .018), 0x6A7AA2).lay(b.torso & (riv(.985, 12) | riv(.79, 12, .009)), 0xC9D6EA).lay(b.arm & (np.abs(b.s - .30) < .018), 0x6A7AA2).save("cauldron")
    item("lid", "Chest", [lathe([(0, .0), (.215, .0), (.228, .014), (.215, .030), (.12, .062), (0, .072)], [I, 0x6A7AA2, 0x6A7AA2, 0x56658F, 0x56658F], (0, .165, .90), (rad(-90), 0, 0), 24), ring((0, .200, .90), .150, .009, 0x8FA0C0, (rad(90), 0, 0), 22, 5), cyl((0, .23, .90), (0, .262, .90), .020, .024, D, 0, 10), ball((0, .282, .90), (.048, .026, .048), 0xE09A2B, seg=12, rings=8)])
    item("handles", "Chest", both(tube([(.13, -.02, 1.02), (.21, -.03, 1.05), (.245, -.02, .985), (.205, -.01, .93), (.14, -.01, .94)], .019, D, 7)))
    dr = []
    for k, (a, L) in enumerate(((20, .045), (56, .17), (100, .12), (140, .22), (172, .27), (205, .15), (238, .21), (300, .15), (338, .06))): p = [onhead(a, 47 - t * L / .285 * 57, .292) for t in (0, .35, .7, 1)]; dr += [tube([onhead(a, 56, .27)] + p, [.026, .030, .026, .024, .030], M, 6, sub=1), ball(p[-1], .031, M, seg=8, rings=6)]
    item("drip", "Head", dr + [ring((0, 0, 1.605), .205, .030, M, n=20, m=6)])
    item("ladle", "Head", [cyl((.08, .03, 1.78), (.22, .10, 2.05), .012, .012, 0xC9D6EA, 0, 8), tube([(.22, .10, 2.05), (.24, .11, 2.09), (.27, .125, 2.085), (.275, .13, 2.05)], .012, 0xC9D6EA, 6)])

def king():
    begin("king"); q = Skinmap("cloth"); q.lay(q.shirt & (q.ax < .022) & (q.y < 0), Y).lay(q.shirt & (q.z < .705), Y).lay(q.shirt & q.arm & (q.s > .108), Y).lay(q.shorts & (q.z < .455), Y).save("king")
    C, E = 0xC4162F, 0xFFF6E6; path = [(0, .115, 1.085), (0, .175, 1.02), (0, .205, .92), (0, .235, .81), (0, .275, .70), (0, .330, .60), (0, .400, .53), (0, .455, .505)]; wd = [.26, .36, .42, .47, .52, .56, .58, .59]
    sp = [cyl((x, y - .002, z), (x, y + .014, z + .004), .014, .010, 0xE09A2B, 0, 6) for x, y, z in ((-.22, .425, .515), (-.11, .432, .52), (0, .436, .522), (.11, .432, .52), (.22, .425, .515))]
    item("cape", "Chest", [ribbon(path, wd, .016, lambda i, j: E if j in (0, 9) or i == 6 else C, 10, .20)] + sp)
    fur = [ring((0, .005, 1.075), (.150, .140), .046, E, (rad(8), 0, 0), 20, 8)] + [ball((.185 * math.sin(a), -.175 * math.cos(a) + .005, 1.085 + .02 * -math.cos(a) * -1), (.013, .013, .020), 0xE09A2B, seg=6, rings=5) for a in (2 * math.pi * i / 9 for i in range(9))]
    item("fur", "Chest", fur + [ball((0, -.19, 1.045), (.036, .020, .036), 0x35B7F5, seg=10, rings=6), ring((0, -.188, 1.045), .036, .009, Y, (rad(90), 0, 0), 14, 5)])
    T = Matrix.LocRotScale(Vector((.035, .01, 1.585)), Euler((rad(6), rad(13), 0)), None); cr = [lathe([(.215, 0), (.228, 0), (.232, .035), (.226, .040), (.236, .095), (.212, .095), (.205, .0)], [Y, 0xE09A2B, Y, Y, Y, Y], n=24), lathe([(.200, .04), (.190, .13), (.120, .19), (0, .205)], C, n=16)]
    for i in range(6): a = i * math.pi / 3; d = Vector((math.cos(a), math.sin(a), 0)); cr += [cyl(d * .222 + Vector((0, 0, .075)), d * .252 + Vector((0, 0, .215)), .050, .010, Y, 0, 8), ball(d * .255 + Vector((0, 0, .228)), .027, (R, 0x35B7F5, 0x57E08A)[i % 3], seg=8, rings=6), ball(Vector((math.cos(a + .52), math.sin(a + .52), 0)) * .235 + Vector((0, 0, .055)), (.020, .020, .020), (0x35B7F5, R)[i % 2], seg=8, rings=5)]
    for o in cr: o.matrix_world = T @ o.matrix_world
    bpy.context.view_layer.update(); item("hat", "Head", cr)
    a, b_ = Vector((-.475, .06, .62)), Vector((-.50, -.10, 1.02)); dd = (b_ - a).normalized(); rt = look(dd)
    item("scepter", "HandR", [cyl(a, b_, .014, .016, Y, 0, 8), ball(a, .024, Y, seg=8, rings=6), lathe([(0, -.01), (.034, 0), (.044, .05), (.040, .11), (.022, .16), (0, .172)], [0x3E8E37, 0xF7D838, 0xFFE773, 0xF7D838, 0xF2B92A], b_, rt, 10)] + [plate(leaf(.13, .032), .010, 0x58B947, b_ - dd * .01, rt @ Vector((math.cos(t), math.sin(t), 0)), dd + (rt @ Vector((-math.sin(t), math.cos(t), 0))) * .45, .004) for t in (0, 2.1, 4.2)])
ALL = [regular, customer, local, pigeon, mamalyga, cone, gardener, chef, corn, winter, grandma, martian, influencer, parcel, birthday, saint, cauldron, king]
