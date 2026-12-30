"""Свои объёмные иконки вместо эмодзи: каждая собрана из простых форм и отрендерена в Blender (Cycles), потом сложена в общий лист.
usage: make_icons.py render <папка кадров> [номер/всего] [имя,имя…]   — Python с bpy 4.2; части можно вести параллельно
       make_icons.py logo <Nunito-Black.ttf: fonttools varLib.instancer Nunito[wght].ttf wght=1000 --remove-overlaps> <папка кадров>, затем packlogo <папка кадров> <logo.bytes>
       make_icons.py magnets <снимки на чёрном> <снимки на белом> <папка кадров>
       make_icons.py pack <папка кадров> <icons.bytes> [лист.png]      — Python с pillow и numpy
Формат icons.bytes: int число, int сторона клетки, int клеток в ряду, затем число × [int код символа, int 1 — цветная / 0 — белая, красится текстом], int длина PNG, PNG."""
import sys, math, pathlib, struct
CELL, COLS = 192, 8
NAMES = dict(home="🏠", shirt="👕", bolt="⚡", gem="💎", cup="🏆", note="🎵", gear="⚙", mama="\ue000", arm="💪", magnet="🧲", spring="🦘", lads="🤝", speaker="🔊", vibro="📳", brain="🧠", lock="🔒", tv="📺", phone="📱", heart="❤", disco="🪩", battery="🔋", boot="👢", hand="👆", palm="✋", parcel="📦", beer="🍺", granny="👵", rod="🎣", bus="🚌", kvass="🥤", bell="🔔", moai="🗿", clown="🤡", pigeon="🐦", down="👇", eye="👁", corn="🌽", alien="👽", gift="🎁", bubbles="🫧", balloon="🎈", crown="👑", fire="🔥", sand="⏳", pray="🙏", spiral="🌀", board="📋", flag="🏁", map="🗺", medal="🏅", fridge="\ue030")
MAGNETS = "bench bin dog playground pigeon booth sunflower well haystack pig izba_log cow parcel_a scooter crate van bus pvz lollipop popcorn_cart balloon teacups jumping_house circus_tent solar_panel moon_dome glow_mushroom ring_planet ufo rocket".split()  # порядок как в Core/Goodies.cs, код — U+E010 + номер
FLAT = dict(left="◀", right="▶", pause="⏸", next="⏩", close="❌")

def render(out, part, only):
    import bpy, bmesh, random
    from mathutils import Vector, Matrix
    R90 = (math.pi / 2, 0, 0); MT = {}
    lin = lambda c: tuple(((c >> s & 255) / 255 / 12.92 if (c >> s & 255) / 255 <= .04045 else (((c >> s & 255) / 255 + .055) / 1.055) ** 2.4) for s in (16, 8, 0))
    def M(c, r=.32, m=0., e=0., a=1., sss=.0, bump=0., bs=14):
        k = (c, r, m, e, a, sss, bump, bs)
        if k in MT: return MT[k]
        t = bpy.data.materials.new("m"); t.use_nodes = True; p = t.node_tree.nodes["Principled BSDF"]; p.inputs["Base Color"].default_value = (*lin(c), 1); p.inputs["Roughness"].default_value = r; p.inputs["Metallic"].default_value = m; p.inputs["Coat Weight"].default_value = .25 if not m else 0; p.inputs["Coat Roughness"].default_value = .15
        if e: p.inputs["Emission Color"].default_value = (*lin(c), 1); p.inputs["Emission Strength"].default_value = e
        if sss: p.inputs["Subsurface Weight"].default_value = sss; p.inputs["Subsurface Radius"].default_value = (.3, .15, .05)
        if a < 1:
            p.inputs["Alpha"].default_value = a; N, L = t.node_tree.nodes, t.node_tree.links; w = N.new("ShaderNodeLayerWeight"); w.inputs[0].default_value = .35; mr = N.new("ShaderNodeMapRange"); mr.inputs[3].default_value = a; mr.inputs[4].default_value = min(1, a + .55); L.new(w.outputs[1], mr.inputs[0]); L.new(mr.outputs[0], p.inputs["Alpha"])
        if bump: N, L = t.node_tree.nodes, t.node_tree.links; n = N.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = bs; n.inputs["Detail"].default_value = 4; b = N.new("ShaderNodeBump"); b.inputs["Strength"].default_value = bump; b.inputs["Distance"].default_value = .05; g = N.new("ShaderNodeNewGeometry"); L.new(g.outputs["Position"], n.inputs["Vector"]); L.new(n.outputs[0], b.inputs["Height"]); L.new(b.outputs[0], p.inputs["Normal"])
        MT[k] = t; return t
    sc = bpy.context.scene; link = lambda o: (sc.collection.objects.link(o), o)[1]
    def mesh(bm, mt, loc=(0, 0, 0), rot=(0, 0, 0), smooth=True, ang=40):
        me = bpy.data.meshes.new("m"); bm.normal_update()
        for f in bm.faces: f.smooth = smooth
        for e in bm.edges: e.smooth = not (len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(ang))
        bm.to_mesh(me); bm.free(); o = link(bpy.data.objects.new("m", me)); o.location = loc; o.rotation_euler = rot; me.materials.append(mt); return o
    def box(loc, size, mt, bev=.06, rot=(0, 0, 0)):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Diagonal((*size, 1)))
        if bev: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bev, min(size) * .49), segments=4, profile=.5, affect="EDGES")
        return mesh(bm, mt, loc, rot)
    def ball(loc, r, mt, rot=(0, 0, 0), seg=48):
        r = (r,) * 3 if isinstance(r, (int, float)) else r; bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=1, matrix=Matrix.Diagonal((*r, 1))); return mesh(bm, mt, loc, rot)
    def lathe(prof, mt, loc=(0, 0, 0), rot=(0, 0, 0), seg=64, smooth=True, a0=0, a1=2 * math.pi, fn=None, ang=35):
        bm = bmesh.new(); full = abs(a1 - a0 - 2 * math.pi) < 1e-6; n = seg if full else seg + 1; ring = [[bm.verts.new(((r * math.cos(t), r * math.sin(t), z) if fn is None else fn(r, t, z))) for r, z in prof] for t in (a0 + (a1 - a0) * i / seg for i in range(n))]
        for i in range(seg):
            for j in range(len(prof) - 1): bm.faces.new((ring[i][j], ring[(i + 1) % n][j], ring[(i + 1) % n][j + 1], ring[i][j + 1]))
        if not full: bm.faces.new(ring[0]); bm.faces.new(ring[-1][::-1])
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return mesh(bm, mt, loc, rot, smooth, ang)
    def cyl(loc, r, h, mt, bev=.05, rot=(0, 0, 0), r2=None):
        r2 = r if r2 is None else r2; b = min(bev, h * .49, r * .9, r2 * .9); q = [(b * (1 - math.sin(a)), b * (1 - math.cos(a))) for a in (math.pi / 2 * i / 5 for i in range(6))]; return lathe([(0, -h / 2)] + [(r - x, -h / 2 + y) for x, y in reversed([(b * (1 - math.cos(math.pi / 2 * i / 5)), b * (1 - math.sin(math.pi / 2 * i / 5))) for i in range(6)])][::-1][::-1] + [(r2 - b * (1 - math.cos(math.pi / 2 * i / 5)), h / 2 - b * (1 - math.sin(math.pi / 2 * i / 5))) for i in range(6)] + [(0, h / 2)], mt, loc, rot)
    def tor(loc, R, r, mt, rot=(0, 0, 0), sx=1): 
        return lathe([(R + r * math.cos(a), r * math.sin(a)) for a in (2 * math.pi * i / 20 for i in range(21))], mt, loc, rot, fn=lambda q, t, z: (q * math.cos(t) * sx, q * math.sin(t), z))
    def rnd(p, r=.1, n=5):
        o = []; k = len(p)
        for i in range(k):
            a, b, c = Vector(p[i - 1]), Vector(p[i]), Vector(p[(i + 1) % k]); u, v = a - b, c - b; q = min(r, u.length * .45, v.length * .45); s, e = b + u.normalized() * q, b + v.normalized() * q
            for j in range(n + 1): t = j / n; o.append(((1 - t) ** 2 * s + 2 * t * (1 - t) * b + t * t * e)[:])
        return o
    def ext(p, d, mt, bev=.06, loc=(0, 0, 0), rot=(0, 0, 0), holes=(), r=.08):
        cu = bpy.data.curves.new("c", "CURVE"); cu.dimensions = "2D"; cu.fill_mode = "BOTH"; cu.extrude = max(.001, d / 2 - bev); cu.bevel_depth = bev; cu.bevel_resolution = 5
        for q in [rnd(p, r) if r else p] + list(holes): s = cu.splines.new("POLY"); s.points.add(len(q) - 1); s.use_cyclic_u = True; [setattr(s.points[i], "co", (x, y, 0, 1)) for i, (x, y) in enumerate(q)]
        cu.materials.append(mt); o = link(bpy.data.objects.new("c", cu)); o.matrix_world = Matrix.Translation(loc) @ Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X") @ Matrix.Rotation(math.pi / 2, 4, "X"); return o
    def tube(p, r, mt, closed=False, caps=True, smooth=True, rad=None):
        cu = bpy.data.curves.new("t", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = r; cu.bevel_resolution = 6; cu.use_fill_caps = True; s = cu.splines.new("NURBS" if smooth else "POLY"); s.points.add(len(p) - 1)
        for i, q in enumerate(p): s.points[i].co = (*q, 1); s.points[i].radius = rad[i] if rad else 1
        s.use_cyclic_u = closed; s.use_endpoint_u = True; s.order_u = 4; s.resolution_u = 10; cu.materials.append(mt); o = link(bpy.data.objects.new("t", cu))
        if caps and not closed: ball(p[0], r * (rad[0] if rad else 1), mt, seg=20); ball(p[-1], r * (rad[-1] if rad else 1), mt, seg=20)
        return o
    def blob(parts, mt, vox=.028, it=10):
        bm = bmesh.new()
        for q in parts:
            if len(q) == 2: a = b = q[0]; ra = rb = q[1]
            else: a, b, ra, rb = q
            n = 1 if a == b else 14
            for i in range(n):
                t = i / max(1, n - 1); c = Vector(a).lerp(Vector(b), t); r = (ra + (rb - ra) * t) if isinstance(ra, (int, float)) else ra; r = (r,) * 3 if isinstance(r, (int, float)) else r; bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1, matrix=Matrix.Translation(c) @ Matrix.Diagonal((*r, 1)))
        o = mesh(bm, mt); m = o.modifiers.new("r", "REMESH"); m.mode = "VOXEL"; m.voxel_size = vox; m.use_smooth_shade = True; s = o.modifiers.new("s", "SMOOTH"); s.factor = .5; s.iterations = it; return o
    def eye(x, y, z, r, look=(0, 0)): ball((x, y, z), (r, r * .7, r * 1.12), M(0xFFFFFF, .15)); ball((x + look[0] * r, y - r * .5, z + look[1] * r), (r * .55, r * .35, r * .62), M(0x14161F, .1)); ball((x + look[0] * r - r * .2, y - r * .83, z + look[1] * r + r * .25), r * .15, M(0xFFFFFF, .2, e=1))
    G, GD, W, INK, ST, RED, BLU, SKY = 0xFFC021, 0xE88A0C, 0xF7F6F1, 0x20263A, 0xC9D3E2, 0xF0443E, 0x2F7DF6, 0x2BA8FF; gold = lambda: M(0xFFC22E, .24, .45, e=.10); pol = lambda: M(0xFFC62E, .5, e=.10, bump=.3, bs=9); star = lambda n, a, b: [((a if i % 2 == 0 else b) * math.sin(math.pi * i / n), (a if i % 2 == 0 else b) * math.cos(math.pi * i / n)) for i in range(2 * n)]; circ = lambda r, n=40, x=0, y=0: [(x + r * math.cos(-2 * math.pi * i / n), y + r * math.sin(-2 * math.pi * i / n)) for i in range(n)]
    arc = lambda x, z, r, a0, a1, y=0, n=14: [(x + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), y, z + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
    def hand(mt, cuff, fingers, flip=False):
        L = [((0, 0, -.12), (.44, .20, .42)), ((-.34, -.05, -.18), (-.62, -.08, .16), .14, .12)]
        for i, (x, up) in enumerate(zip((-.29, -.10, .10, .29), fingers)): L.append(((x, 0, .1), (x * 1.18, 0, .1 + (.86, .98, .92, .72)[i] * .9), .125, .11) if up else ((x, -.10, .12), (x, -.28, .02), .135, .13))
        blob(L, mt); cyl((0, 0, -.62), .36, .26, cuff, .08)
    class I:
        def home(): box((0, 0, -.28), (1.5, 1.15, 1.0), M(0xFFE9C4), .06); ext([(-1.05, .12), (0, 1.0), (1.05, .12), (.86, -.06), (0, .68), (-.86, -.06)], 1.45, M(0xF0503C), .06, r=.05); ext([(-.72, .18), (0, .80), (.72, .18)], 1.1, M(0xFFE9C4), .02, r=.02); ext([(-.24, -.78), (-.24, -.12), (0, .08), (.24, -.12), (.24, -.78)], .1, M(0x8C4A22), .03, (0, -.6, 0), r=.1); ball((.13, -.68, -.42), .05, gold()); [box((x, -.59, -.16), (.30, .08, .32), M(0x58C6FF, .1, e=.35), .04) for x in (-.5, .5)]; box((.55, .1, .78), (.24, .24, .5), M(0xC9573D), .04)
        def shirt(): ext([(-.36, .84), (-1.08, .46), (-.86, -.02), (-.58, .12), (-.60, -.90), (.60, -.90), (.58, .12), (.86, -.02), (1.08, .46), (.36, .84), (.18, .68), (0, .62), (-.18, .68)], .46, M(SKY, .55), .17, r=.07); tube([(-.33, -.20, .82), (-.17, -.26, .62), (0, -.28, .56), (.17, -.26, .62), (.33, -.20, .82)], .055, M(0x1565D8)); ext(circ(.24), .08, pol(), .03, (.0, -.26, .0), r=0); [ext([(-.62, -.80), (.62, -.80), (.62, -.70), (-.62, -.70)], .06, M(W), .02, (0, -.22, 0), r=.02) for _ in (0,)]
        def bolt(): ext([(.28, 1.05), (-.66, -.14), (-.08, -.14), (-.30, -1.05), (.68, .24), (.10, .24)], .42, M(0xFFC51E, .25), .10, r=.09)
        def gem(): lathe([(0, .50), (.52, .50), (.92, .18), (0, -.86)], M(0x35C8FF, .06, .15, e=.16), seg=8, smooth=False, rot=(0, 0, .3), ang=1); [ball((x, -.6, z), .05, M(W, .2, e=2)) for x, z in ((-.35, .36),)]
        def cup(): lathe([(0, -.30), (.16, -.28), (.34, -.12), (.52, .16), (.60, .52), (.62, .80), (.68, .84), (.66, .90), (.56, .88), (.52, .6), (.40, .2), (0, .0)], gold()); [tube([(s * .56, 0, .66), (s * .84, 0, .74), (s * .98, 0, .46), (s * .80, 0, .14), (s * .40, 0, .02)], .075, gold()) for s in (-1, 1)]; cyl((0, 0, -.42), .10, .3, gold(), .03); lathe([(0, -.52), (.30, -.54), (.20, -.42), (0, -.40)], gold()); box((0, 0, -.72), (.92, .74, .34), M(0x3B2A54, .3), .07); box((0, -.38, -.72), (.46, .04, .16), gold(), .02); ext(star(5, .22, .10), .07, M(0xFFF1B0, .3), .025, (0, -.56, .46), (-.12, 0, 0), r=.02)
        def note(): c = M(0x9B5BFF, .25); [ball((x, 0, z), (.33, .22, .25), c, (0, -.35, 0)) for x, z in ((-.58, -.66), (.48, -.44))]; [box((x, 0, z), (.15, .17, 1.35), c, .06) for x, z in ((-.33, .04), (.73, .26))]; ext([(-.40, .56), (.80, .82), (.80, 1.16), (-.40, .90)], .26, M(0xFF5FB0, .25), .06, r=.05)
        def gear():
            n = 8; p = []
            for i in range(n):
                for a, r in ((-.30, .74), (-.19, 1.0), (.19, 1.0), (.30, .74)): t = 2 * math.pi * (i + a * .95) / n; p.append((r * math.sin(t), r * math.cos(t)))
            ext(p, .42, M(0xB9CAE6, .28, .2), .08, holes=[circ(.34)[::-1]], r=.05); tor((0, -.18, 0), .46, .06, M(0x7F98C4, .3, .2), R90)
        def mama():
            for i in range(7): a = math.radians(-58 + i * 45.0 + 45); lathe([(0, -.30), (.80, -.30), (.88, -.20), (.90, .10), (.82, .28), (.70, .34), (0, .38)], pol(), a0=a + .025, a1=a + math.radians(45) - .025, seg=10, ang=50)
            lathe([(0, -.40), (.70, -.42), (1.16, -.30), (1.20, -.26), (1.14, -.25), (.72, -.33), (0, -.32)], M(W, .15))
        def arm(): blob([((.62, 0, -.52), (-.18, 0, -.46), .30, .30), ((.12, 0, -.16), (.40, .30, .30)), ((-.40, 0, -.44), (-.36, 0, .34), .27, .20), ((-.33, .02, .60), (.24, .24, .24))], M(0x25A7FF, .35)); [blob([((-.44, -.12, z), (-.08, -.14, z), .115, .115)], M(0x25A7FF, .35), it=3) for z in (.45, .62, .79)]; blob([((-.16, -.24, .40), (-.30, -.28, .72), .10, .095)], M(0x46B6FF, .35), it=3); cyl((.80, 0, -.52), .36, .34, M(W, .5), .1, (0, math.pi / 2, 0)); lathe([(.215, -.06), (.27, -.05), (.27, .05), (.215, .06)], M(RED, .5), (-.37, 0, .24))
        def magnet(): tube([(-.56, 0, .18), (-.56, 0, -.1), (-.52, 0, -.55), (0, 0, -.86), (.52, 0, -.55), (.56, 0, -.1), (.56, 0, .18)], .27, M(0xF23B43, .22), caps=False); [cyl((s * .56, 0, .40), .275, .46, M(0xE7ECF4, .2, .5), .04) for s in (-1, 1)]; [tube([(s * .56 + a * .24, 0, .84 + abs(a) * -.05), (s * .56 + a * .34, 0, 1.06 - abs(a) * .1)], .045, M(0xFFD23C, .3, e=.5)) for s in (-1, 1) for a in (-1, 0, 1)]
        def spring(): tube([(.42 * math.cos(t), .42 * math.sin(t), -.86 + .066 * t) for t in (i * .35 for i in range(48))], .075, M(0xD5DEEA, .18, .7)); cyl((0, 0, -.92), .62, .16, M(0x37415C, .4), .06); cyl((0, 0, .26), .62, .16, M(0xFF4F6B, .3), .06); ext([(0, 1.18), (-.56, .66), (-.24, .66), (-.24, .38), (.24, .38), (.24, .66), (.56, .66)], .30, M(0x3FD46B, .25), .07, r=.06)
        def lads():
            for x, y, z, c, r in ((-.62, .5, .06, 0xF0503C, .46), (.62, .5, .06, 0xFFA024, .46), (0, -.1, -.02, 0x25A7FF, .60)): ball((x, y, z), (r, r * .92, r), M(c, .35)); [eye(x + s * r * .36, y - r * .80, z + r * .16, r * .23, (0, .05)) for s in (-1, 1)]; tube([(x - r * .3, y - r * .86, z - r * .30), (x, y - r * .90, z - r * .46), (x + r * .3, y - r * .86, z - r * .30)], r * .06, M(INK)); lathe([(0, -r * 1.55), (r * 1.05, -r * 1.55), (r * .98, -r * 1.1), (r * .5, -r * .86), (0, -r * .8)], M({0xF0503C: 0x7E1F2B, 0xFFA024: 0x2E5BB8, 0x25A7FF: W}[c], .6), (x, y + .05, z))
            lathe([(.60, .0), (.60, .12), (.46, .34), (0, .46)], M(0x1B2C63, .55), (0, -.08, .24)); ext([(-.42, 0), (.42, 0), (.36, -.10), (-.36, -.10)], .44, M(0x1B2C63, .55), .04, (0, -.68, .36), r=.05)
        def speaker(): box((-.62, 0, 0), (.44, .44, .62), M(0x4A5B86, .3), .08); lathe([(.24, -.40), (.70, .36), (.76, .42), (.70, .46), (.62, .40), (0, .1)], M(0x2FA8FF, .25), (-.12, 0, 0), (0, math.pi / 2, 0)); ball((.12, 0, 0), .2, M(0xDDE9FF, .3)); [tube(arc(.16, 0, r, -46, 46), .075, M(0xFFC021, .25)) for r in (.62, .92)]
        def vibro(): ext([(-.42, -.82), (.42, -.82), (.42, .82), (-.42, .82)], .24, M(0x252C48, .25), .06, r=.16); ext([(-.33, -.66), (.33, -.66), (.33, .66), (-.33, .66)], .04, M(0x37D0FF, .15, e=.35), .01, (0, -.13, 0), r=.05); [tube(arc(0, 0, r, a - 26, a + 26), .065, M(0xFFC021, .25)) for r in (.92, 1.2) for a in (0, 180)]
        def brain():
            from mathutils import noise
            def half(k):  # борозды — линии уровня шума
                bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=160, v_segments=90, radius=1)
                for v in bm.verts:
                    q = v.co.normalized(); n = noise.noise(q * 1.55 + Vector((k * 7.3, 1.7, 3.1))) * 3.4 + noise.noise(q * 3.1) * .5; f = abs((n % 1) - .5) * 2; v.co = Vector((q.x * .54, q.y * .86, q.z * .68)) * (1 - .17 * math.exp(-((1 - f) / .30) ** 2))
                return mesh(bm, M(0xFF8DB2, .42), (k * .43, 0, .10), ang=180)
            half(-1); half(1); ball((0, .42, -.44), (.46, .34, .26), M(0xE8729A, .5)); tube([(.02, .25, -.4), (.02, .22, -.7), (.10, .16, -.92)], .13, M(0xF7B6C8, .4))
        def lock(): tube([(-.40, 0, .02), (-.40, 0, .5), (-.36, 0, .90), (0, 0, 1.06), (.36, 0, .90), (.40, 0, .5), (.40, 0, .02)], .115, M(0xD5DEEA, .18, .7), caps=False); box((0, 0, -.38), (1.32, .66, 1.02), gold(), .15); cyl((0, -.33, -.30), .15, .08, M(INK), .02, R90); box((0, -.34, -.52), (.12, .07, .34), M(INK), .03)
        def tv(): box((0, 0, -.18), (1.86, .80, 1.24), M(0xFF7A2E, .3), .2); box((-.22, -.38, -.18), (1.22, .1, .94), M(0x1D2338, .2), .16); [box((-.22 - .42 + i * .21, -.44, -.18), (.205, .03, .70), M(c, .3, e=.55), .01) for i, c in enumerate((0xF2F2F2, 0xF6E03C, 0x3CD8F0, 0x45D860, 0xF050D0))]; [cyl((.66, -.42, z), .10, .1, M(0xFFE9C4), .03, R90) for z in (.10, -.18)]; [box((.66, -.41, -.42 - i * .1), (.24, .04, .04), M(0xA8471A), .01) for i in range(3)]; [tube([(0, 0, .4), (s * .46, 0, 1.0)], .04, M(ST, .2, .6)) for s in (-1, 1)]; [ball((s * .46, 0, 1.0), .08, M(RED)) for s in (-1, 1)]; [box((s * .56, 0, -.86), (.2, .4, .16), M(0x6B3417), .04) for s in (-1, 1)]
        def phone(): ext([(-.56, -1.0), (.56, -1.0), (.56, 1.0), (-.56, 1.0)], .24, M(0x20274A, .2), .07, r=.2); ext([(-.47, -.86), (.47, -.86), (.47, .86), (-.47, .86)], .04, M(0x6D4BFF, .15, e=.4), .01, (0, -.13, 0), r=.12); box((0, -.16, .74), (.26, .03, .07), M(0x10142A), .02); ext(circ(.27), .05, M(0xFF5FB0, .2, e=.3), .02, (0, -.16, .18), r=0); ext([(-.08, .13), (.14, 0), (-.08, -.13)], .05, M(W, .3, e=.6), .015, (0, -.21, .18), r=.03); [box((0, -.16, z), (w, .03, .08), M(W, .3, e=.5), .02) for z, w in ((-.32, .62), (-.50, .40))]
        def heart(): blob([((-.36, 0, .30), (.47, .36, .47)), ((.36, 0, .30), (.47, .36, .47)), ((-.34, 0, .16), (0, 0, -.72), .46, .13), ((.34, 0, .16), (0, 0, -.72), .46, .13)], M(0xFF3355, .18), it=8); ball((-.46, -.36, .46), (.13, .05, .09), M(W, .1, e=1), (0, .6, 0))
        def disco():
            random.seed(2); n, v = 22, 14
            for j in range(v):
                for i in range(n):
                    a, b = 2 * math.pi * (i + .5) / n, math.pi * ((j + .5) / v - .5); w = 2 * math.pi / n * math.cos(b) * .80 * .92
                    if math.sin(a) > .5: continue
                    c = random.choice((0xDFE8F7, 0xBFD0EE, 0xFFD6F2, 0xC9F5FF, 0xF3F0FF, 0xA7B8DE)); o = box((0, 0, 0), (.05, max(.03, w), math.pi / v * .80 * .92), M(c, .08, .85, e=.10), .008); o.matrix_world = Matrix.Rotation(a, 4, "Z") @ Matrix.Rotation(-b, 4, "Y") @ Matrix.Translation((.80, 0, 0))
            ball((0, 0, 0), .79, M(0x3A4468, .3, .5)); cyl((0, 0, .88), .12, .18, M(0x8C97B5, .2, .7), .03); tube([(0, 0, .9), (0, 0, 1.25)], .03, M(0x8C97B5, .2, .7)); [ext(star(4, .30, .055), .02, M(W, .3, e=2), .005, (x, -.95, z), r=0) for x, z in ((-.34, .36),)]
        def battery(): cyl((0, 0, -.06), .48, 1.62, M(0x2A3150, .3), .1); cyl((0, 0, -.62), .495, .30, M(0xFF3B45, .25, e=.35), .02); cyl((0, 0, .84), .20, .2, M(ST, .2, .6), .05); tor((0, 0, .72), .42, .05, M(ST, .2, .6)); ext([(.07, .34), (-.2, -.04), (-.03, -.04), (-.08, -.34), (.2, .06), (.03, .06)], .05, M(0xFFC51E, .3), .015, (0, -.49, .16), r=.02)
        def boot(): blob([((-.26, 0, .55), (-.26, 0, -.52), .36, .33), ((-.2, 0, -.56), (.46, 0, -.60), .31, .27)], M(0xFFC021, .15)); tor((-.26, 0, .74), .33, .075, M(0xE89A0C, .2)); cyl((-.26, 0, .76), .27, .04, M(0x7A4A00), .01); ext([(-.66, -.98), (.80, -.98), (.84, -.80), (-.62, -.80)], .72, M(0x8A4B12, .5), .05, r=.05)
        def hand(): hand(M(W, .4), M(BLU, .4), (0, 1, 0, 0)) if False else hand2((1, 0, 0, 0))
        def palm(): hand2((1, 1, 1, 1))
        def down(): hand2((1, 0, 0, 0), True)
        def parcel(): c = M(0xD79A55, .65, bump=.15, bs=5); box((0, 0, -.08), (1.55, 1.25, 1.22), c, .05); box((0, 0, -.08), (.32, 1.275, 1.245), M(0xF3DDA6, .3), .03); box((.42, -.63, -.36), (.50, .03, .36), M(W, .4), .01); [box((.24 + i * .06, -.65, -.36), ((.02, .035, .015, .03)[i % 4], .012, .22), M(INK), 0) for i in range(7)]; [ext([(-.62 + k, -.42), (-.62 + k, -.22), (-.70 + k, -.22), (-.56 + k, -.04), (-.42 + k, -.22), (-.50 + k, -.22), (-.50 + k, -.42)], .02, M(0x7C4A1C), .004, (.0, -.64, -.12), r=.01) for k in (0, .26)]
        def beer(): cyl((-.14, 0, -.16), .56, 1.36, M(0xF79A0A, .12, e=.30), .1); lathe([(.60, -.88), (.64, -.84), (.64, .60), (.60, .64), (.57, .6), (.57, -.8)], M(0xFFFFFF, .05, a=.05), (-.14, 0, 0)); cyl((-.14, 0, -.90), .64, .18, M(0xE9F3FF, .08, a=.6), .06); [box((-.14 + .60 * math.sin(a), -.60 * math.cos(a), -.18), (.09, .06, .95), M(0xFFD980, .1, a=.55), .03, (0, 0, a)) for a in (-.9, -.3, .3, .9)]; tube([(.42, 0, .36), (.86, 0, .42), (1.02, 0, -.1), (.86, 0, -.62), (.42, 0, -.56)], .11, M(0xF2F8FF, .06, a=.6)); blob([((x, y, z), r) for x, y, z, r in ((-.5, -.2, .62, .26), (-.14, -.36, .64, .28), (.24, -.2, .62, .26), (.3, .2, .62, .25), (-.14, .3, .66, .28), (-.5, .22, .62, .26), (-.14, 0, .80, .32), (-.60, -.30, .42, .13))], M(0xFFFBEF, .6), it=6)
        def granny(): ball((0, 0, 0), (.66, .62, .70), M(0xFFC9A0, .5, sss=.15)); ball((0, .26, .06), (.80, .66, .86), M(0xE23A4E, .6)); [ball((x, y, z), .07, M(0xFFE9C4, .5)) for x, y, z in ((-.46, -.18, .60), (.46, -.18, .60), (0, -.24, .78), (-.68, -.12, .15), (.68, -.12, .15), (-.62, -.10, -.22), (.62, -.10, -.22))]; blob([((-.5, -.44, -.42), (0, -.66, -.66), .16, .2), ((.5, -.44, -.42), (0, -.66, -.66), .16, .2)], M(0xC92C40, .6)); blob([((-.40, -.42, .34), (0, -.48, .56), .12, .13), ((.40, -.42, .34), (0, -.48, .56), .12, .13)], M(0xE9ECF2, .7)); [tor((s * .25, -.64, .08), .19, .035, M(0x3A3F55, .2, .5), R90) for s in (-1, 1)]; tube([(-.07, -.66, .1), (0, -.67, .12), (.07, -.66, .1)], .025, M(0x3A3F55, .2, .5)); [ball((s * .25, -.60, .06), (.07, .05, .09), M(INK, .1)) for s in (-1, 1)]; ball((0, -.70, -.08), (.11, .1, .1), M(0xFFB08A, .5)); [ball((s * .40, -.50, -.16), (.13, .08, .1), M(0xFF9A9A, .6)) for s in (-1, 1)]; tube([(-.17, -.61, -.26), (0, -.64, -.35), (.17, -.61, -.26)], .035, M(0xB03A44))
        def rod(): tube([(-.95, 0, -.95), (-.3, 0, .1), (.45, 0, .98)], .06, M(0xB06A2C, .3), rad=(1.5, 1, .5)); cyl((-.62, -.08, -.46), .15, .16, M(ST, .2, .6), .04, R90); tube([(.45, 0, .98), (.52, 0, .5), (.5, 0, .1)], .016, M(0xE8F2FF, .3, e=.4)); o = M(0xFF8A2E, .3); blob([((.48, -.05, -.38), (.24, .15, .40))], o); ext([(0, 0), (-.26, -.3), (0, -.2), (.26, -.3)], .1, o, .03, (.48, -.05, -.72), r=.04); eye(.34, -.2, -.18, .085); ball((.55, -.18, -.40), (.05, .04, .12), M(0xD9601A, .4)); tor((.48, -.05, .06), .05, .018, M(ST, .2, .6), R90)
        def bus(): box((0, 0, .06), (2.05, .92, 1.16), M(0xFFC021, .25), .2); box((0, 0, -.32), (2.08, .95, .12), M(RED, .3), .03); [box((x, -.46, .24), (.38, .06, .42), M(0x7ED4FF, .08, e=.3), .06) for x in (-.72, -.28, .16)]; box((.68, -.46, .02), (.36, .06, .86), M(0x5BB7E8, .08, e=.2), .05); box((1.02, 0, .24), (.06, .74, .48), M(0x7ED4FF, .08, e=.3), .06); [cyl((x, -.40, -.54), .24, .22, M(0x23283A, .5), .06, R90) for x in (-.62, .60)]; [cyl((x, -.52, -.54), .11, .04, M(ST, .2, .4), .02, R90) for x in (-.62, .60)]; box((0, 0, .68), (1.3, .6, .12), M(W, .4), .05); [ball((1.03, y, -.18), .08, M(0xFFF6C8, .1, e=1)) for y in (-.3, .3)]
        def kvass(): lathe([(0, -.92), (.44, -.92), (.50, -.86), (.64, .46), (0, .46)], M(0x7A3A12, .12, e=.08)); lathe([(.46, -1.0), (.52, -.96), (.72, .74), (.69, .78), (.66, .74), (.48, -.9)], M(0xFFFFFF, .05, a=.05)); lathe([(0, .44), (.62, .44), (.66, .56), (.62, .68), (0, .72)], M(0xF6E2B8, .7)); tube([(.12, .1, -.3), (.30, 0, .7), (.48, 0, 1.18)], .07, M(RED, .3), smooth=False); [cyl((.30 + .125 * k, 0, .74 + .3 * k), .075, .1, M(W, .3), .01, (0, .36, 0)) for k in (0, .5, 1)]; [ball((x, -.52, z), .04, M(0xF6E2B8, .2, a=.8)) for x, z in ((-.2, -.3), (.1, .05), (-.05, -.6), (.22, -.42), (-.3, .2))]
        def bell(): lathe([(0, .78), (.22, .74), (.42, .52), (.48, .10), (.58, -.30), (.84, -.56), (.84, -.66), (.70, -.66), (0, -.60)], gold()); ball((0, -.05, -.72), .20, M(GD, .25, .6)); tor((0, 0, .86), .12, .05, gold(), R90); [tube(arc(0, 0, 1.06, a - 18, a + 18), .055, M(0xFFE27A, .3, e=.4)) for a in (20, 160)]
        def moai(): blob([((0, .06, .42), (.44, .36, .40)), ((0, .06, -.10), (.46, .36, .60)), ((0, -.02, -.56), (.44, .36, .24)), ((-.34, -.30, .34), (.34, -.30, .34), .12, .12), ((0, -.36, .28), (0, -.52, -.16), .10, .16), ((-.2, -.40, -.42), (.2, -.40, -.42), .085, .085), ((-.18, -.36, -.56), (.18, -.36, -.56), .08, .08), ((0, 0, -.94), (.62, .46, .22)), ((-.48, .05, .14), (-.48, .05, -.26), .08, .10), ((.48, .05, .14), (.48, .05, -.26), .08, .10)], M(0x8E98A8, .85, bump=.6, bs=6), it=5); [ball((s * .20, -.34, .18), (.12, .05, .06), M(0x3E4656, .8)) for s in (-1, 1)]
        def clown(): ball((0, 0, 0), (.62, .58, .66), M(0xFFF3E6, .4)); [blob([((s * (.62 + a), .1, b), r) for a, b, r in ((0, .1, .27), (.12, .32, .24), (.1, -.12, .24), (-.06, .46, .22))], M(0xFF6A1F, .7), it=4) for s in (-1, 1)]; ball((0, -.66, -.02), .19, M(0xF22C36, .12)); [eye(s * .25, -.50, .20, .13) for s in (-1, 1)]; [ext(circ(.10), .03, M(0x36A2FF, .4), .01, (s * .25, -.52, .44), r=0) for s in (-1, 1)]; tube([(-.34, -.50, -.22), (-.16, -.60, -.36), (.16, -.60, -.36), (.34, -.50, -.22)], .07, M(0xE0202C, .3)); lathe([(0, .62), (.34, 0), (.36, -.04), (0, -.04)], M(0x8A4DFF, .35), (.12, 0, .62), (0, .2, 0)); ball((.25, 0, 1.24), .12, M(0xFFD23C, .4)); [ball((x, -.28, z), .055, M(0xFFE27A, .4)) for x, z in ((.06, .72), (.24, .84))]
        def pigeon(): g = M(0x8D9BB5, .5); blob([((.12, 0, -.32), (.62, .42, .44)), ((-.34, 0, .02), (-.42, 0, .42), .30, .27)], g); blob([((-.36, 0, .02), (.315, .30, .15))], M(0x2FB98A, .25)); ball((-.42, 0, .50), .30, g); ext([(0, .09), (-.34, -.05), (0, -.09)], .14, M(0x3B4256, .4), .04, (-.66, 0, .46), r=.02); ball((-.62, 0, .58), (.09, .1, .06), M(W, .4)); eye(-.50, -.25, .56, .095, (-.1, 0)); ext([(-.42, .16), (.3, .26), (.72, -.02), (.2, -.20), (-.3, -.14)], .14, M(0x6D7A95, .5), .05, (.16, -.40, -.26), r=.1); ext([(0, .12), (.62, .22), (.66, .02), (0, -.12)], .30, M(0x4A546C, .5), .05, (.58, 0, -.26), r=.05); [tube([(x, y, -.68), (x, y, -.98), (x - .16, y, -1.0)], .035, M(0xFF7A3C, .5), smooth=False) for x, y in ((.05, -.14), (.24, .12))]
        def eye(): ball((0, 0, 0), .80, M(W, .08)); ball((0, -.44, 0), (.47, .42, .47), M(0x2E9BFF, .1)); ball((0, -.66, 0), (.25, .24, .25), M(0x0E1120, .05)); ball((-.17, -.90, .20), .09, M(W, .1, e=2)); c = M(0xF2A98A, .5); lathe([(.84 * math.cos(q), .84 * math.sin(q)) for q in (math.pi / 2 * i / 12 for i in range(13))] + [(.88 * math.cos(q), .88 * math.sin(q)) for q in (math.pi / 2 * (12 - i) / 12 for i in range(13))], c, (0, .02, .16), (-.18, 0, 0), ang=80); [tube([(x, -.80 + abs(x) * .5, .42 - abs(x) * .1), (x * 1.25, -1.05 + abs(x) * .5, .66)], .04, M(INK, .4)) for x in (-.6, -.3, 0, .3, .6)]
        def corn():
            for j in range(13):
                z = -.5 + j * .125; r = .40 * math.sqrt(max(.03, 1 - ((z - .05) / 1.08) ** 2)); n = 12
                for i in range(n): a = 2 * math.pi * (i + .5 * (j % 2)) / n; ball((r * math.cos(a), r * math.sin(a), z), (.10, .10, .075), M(0xFFC521 if (i * 7 + j * 3) % 5 else 0xFFE06A, .25), (0, 0, a), 14)
            ball((0, 0, .1), (.37, .37, 1.0), M(0xE79A10, .5)); [ext([(0, -.95), (-.30, -.4), (-.34, .2), (0, .62), (.20, 0), (.18, -.5)], .08, M(c, .5), .035, (s * .32, y, -.12), (0, s * .30, s * .9), r=.12) for s, y, c in ((-1, -.18, 0x5CB83C), (1, -.18, 0x74CC4A), (.3, .3, 0x4BA332))]
        def alien(): blob([((0, 0, .22), (.66, .56, .58)), ((0, -.04, -.30), (.36, .34, .42))], M(0x7BE04A, .3, sss=.1)); [ball((s * .27, -.44, .06), (.20, .12, .28), M(0x0E1120, .05), (0, s * -.4, 0)) for s in (-1, 1)]; [ball((s * .27 - .06, -.55, .18), .05, M(W, .1, e=2)) for s in (-1, 1)]; tube([(-.1, -.37, -.44), (0, -.39, -.48), (.1, -.37, -.44)], .025, M(0x2E6A1C)); [tube([(s * .24, 0, .7), (s * .36, 0, 1.05)], .035, M(0x5CB83C, .4)) for s in (-1, 1)]; [ball((s * .36, 0, 1.08), .10, M(0xFFD23C, .3, e=.4)) for s in (-1, 1)]
        def gift(): box((0, 0, -.32), (1.35, 1.2, .98), M(0x8A4DFF, .35), .06); box((0, 0, .22), (1.52, 1.36, .28), M(0x9D68FF, .35), .06); box((0, 0, -.10), (.28, 1.38, 1.0), M(0xFFC021, .3), .04); [tor((s * .30, -.05, .56), .22, .085, M(0xFFC021, .3), (math.pi / 2, s * .5, 0), 1.25) for s in (-1, 1)]; ball((0, -.05, .46), .14, M(0xE89A0C, .3))
        def bubbles(): [(ball(p, r, M(0x9FE4FF, .03, a=.22, e=.12)), ball((p[0] - r * .38, p[1] - r * .75, p[2] + r * .42), r * .15, M(W, .1, e=3)), ball((p[0] + r * .4, p[1] - r * .75, p[2] - r * .42), r * .08, M(0xFFC6F4, .1, e=2))) for p, r in (((-.30, 0, .12), .66), ((.62, -.1, .50), .30), ((.50, -.2, -.44), .42), ((-.55, -.2, -.74), .20))]
        def balloon(): blob([((0, 0, .32), (.62, .62, .66)), ((0, 0, -.12), (.40, .40, .44))], M(0xFF3B4C, .12, sss=.1), it=14); lathe([(0, 0), (.13, -.14), (0, -.12)], M(0xD82438, .3), (0, 0, -.50)); tube([(0, 0, -.6), (.10, 0, -.8), (-.08, 0, -.98), (.04, 0, -1.2)], .022, M(W, .4)); ball((-.26, -.52, .56), (.08, .05, .16), M(W, .1, e=1.5), (0, .5, 0))
        def board(): box((0, .05, -.04), (1.36, .16, 1.76), M(0xB9793F, .5), .09); box((0, -.06, -.10), (1.12, .06, 1.44), M(W, .5), .02); box((0, -.10, .80), (.62, .18, .20), M(ST, .2, .8), .05); tor((0, -.08, .92), .12, .045, M(ST, .2, .8), rot=R90); [(tube([(-.42, -.12, z + .02), (-.34, -.12, z - .08), (-.18, -.12, z + .13)], .045, M(0x23B85F, .3), smooth=False), box((.18, -.10, z + .02), (.52, .03, .09), M(0xA9B4C8, .5), .01)) for z in (.38, -.06, -.50)]
        def flag():
            cyl((-.74, 0, 0), .06, 2.0, M(ST, .25, .7), .03); ball((-.74, 0, 1.03), .10, gold()); n, m = 5, 4
            for i in range(n):
                for j in range(m):
                    bm = bmesh.new(); f = lambda u, v: (-.68 + 1.5 * u, .16 * math.sin(u * 6.2) * (.3 + u), .92 - 1.08 * v - .06 * math.sin(u * 6.2)); g = [[bm.verts.new((*f((i + a / 4) / n, (j + b / 2) / m),)) for b in range(3)] for a in range(5)]
                    for a in range(4):
                        for b in range(2): bm.faces.new((g[a][b], g[a][b + 1], g[a + 1][b + 1], g[a + 1][b]))
                    r = bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.05); mesh(bm, M(0x20263A, .5) if (i + j) % 2 else M(W, .5))
        def map():
            for k in range(3):
                x0, x1, y0, y1 = -.99 + .66 * k, -.33 + .66 * k, .12 * (-1) ** k, -.12 * (-1) ** k; bm = bmesh.new(); vs = [bm.verts.new(q) for q in ((x0, y0, -.74), (x1, y1, -.74), (x1, y1, .74), (x0, y0, .74))]; bm.faces.new(vs); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.05); mesh(bm, M((0xBFE58A, 0xF6E3B0, 0xA8DDF2)[k], .6))
            tube([(-.80, -.12, -.46), (-.40, -.16, -.10), (-.05, -.16, -.34), (.24, -.16, .02)], .045, M(RED, .4)); lathe([(0, -.42), (.07, -.30), (.27, .10), (.27, .22), (.18, .36), (0, .42)], M(RED, .2), (.40, -.24, .42), seg=32); ball((.40, -.44, .60), .11, M(W, .3))
        def medal(): [ext([(s * .10, .98), (s * .66, .98), (s * .30, .0), (s * -.12, .0)], .08, M(c, .5), .02, (0, .06 + .05 * (s > 0), 0)) for s, c in ((-1, BLU), (1, RED))]; lathe([(0, -.10), (.60, -.10), (.68, -.04), (.68, .04), (.60, .10), (.54, .06), (0, .06)], gold(), (0, 0, -.38), R90); ext([((.34 if i % 2 == 0 else .15) * math.sin(math.pi * i / 5) * 1.0, (.34 if i % 2 == 0 else .15) * math.cos(math.pi * i / 5)) for i in range(10)], .08, M(0xFFF0B8, .25), .02, (0, -.12, -.38), r=.02)
        def fridge(): box((0, 0, -.02), (1.16, .92, 1.96), M(0xEAF2F8, .22), .14); box((0, -.40, .56), (1.10, .20, .74), M(0xF6FBFF, .2), .09); box((0, -.40, -.42), (1.10, .20, 1.14), M(0xF6FBFF, .2), .09); [cyl((-.40, -.55, z), .045, h, M(ST, .2, .8), .03) for z, h in ((.56, .40), (-.18, .56))]; ball((.18, -.52, -.12), (.17, .06, .17), M(0xFFC021, .3)); box((.22, -.52, -.62), (.26, .06, .26), M(RED, .3), .05, (0, .2, 0)); lathe([(0, -.03), (.13, -.03), (.13, .03), (0, .03)], M(0x23B85F, .3), (-.08, -.52, .56), R90)
        def crown():
            n = 5; o = lathe([(.74, -.50), (.80, -.5), (.84, .1), (.78, .1)], gold(), seg=60, fn=lambda r, t, z: (r * math.cos(t) * (1 + .06 * (z > 0)), r * math.sin(t) * (1 + .06 * (z > 0)), z if z < 0 else z + .52 * abs(((t * n / (2 * math.pi) * 2 + .5) % 2) - 1) ** 1.2)); tor((0, 0, -.50), .78, .085, gold())
            for i in range(n): a = 2 * math.pi * (i + .25 + .5 * 0) / n; q = 2 * math.pi * ((i * 2 + 1.5 + .0) / (2 * n)); [ball((.88 * math.cos(b), .88 * math.sin(b), .66), .10, M(0xFFE7A0, .15, .4)) for b in (2 * math.pi * (i - .25) / n,)]; [ball((.82 * math.cos(b), .82 * math.sin(b), -.22), (.12, .12, .14), M((RED, 0x35C8FF, 0x3FD46B)[i % 3], .06, e=.15)) for b in (2 * math.pi * (i + .25) / n,)]
            cyl((0, 0, -.42), .74, .1, M(0xB01F38, .7), .02)
        def fire(): ext([(0, 1.12), (-.22, .62), (-.52, .36), (-.56, .62), (-.82, .10), (-.80, -.46), (-.46, -.92), (0, -1.02), (.46, -.92), (.80, -.46), (.78, .08), (.50, .50), (.36, .22), (.20, .66)], .46, M(0xFF5A1C, .3, e=.35), .16, r=.14); ext([(.02, .36), (-.22, .04), (-.42, -.24), (-.40, -.62), (0, -.86), (.40, -.62), (.40, -.22), (.18, -.02)], .2, M(0xFFD23C, .3, e=.7), .08, (0, -.26, 0), r=.12)
        def sand(): [cyl((0, 0, z), .62, .18, M(0xB06A2C, .35), .06) for z in (-.90, .90)]; [tube([(.50 * math.cos(a), .50 * math.sin(a), -.85), (.50 * math.cos(a), .50 * math.sin(a), .85)], .05, M(0xD08A3C, .35)) for a in (.5, 2.6, 4.7 - .9, 4.7 + 1.0)]; lathe([(.44, -.80), (.42, -.4), (.07, 0), (.42, .4), (.44, .80)], M(0xDDF2FF, .04, a=.2)); lathe([(0, .06), (.06, .06), (.34, .40), (.36, .52), (0, .48)], M(0xFFC93C, .7)); lathe([(0, -.80), (.40, -.80), (.38, -.58), (0, -.30)], M(0xFFC93C, .7)); tube([(0, 0, .06), (0, 0, -.4)], .025, M(0xFFC93C, .7))
        def pray():
            for s in (-1, 1): blob([((s * .13, 0, -.18), (.16, .32, .42)), ((s * .13, -.20, .1), (s * .05, -.18, .82), .10, .085), ((s * .13, -.02, .1), (s * .05, 0, .92), .11, .085), ((s * .13, .16, .1), (s * .05, .16, .78), .10, .08), ((s * .16, -.28, -.2), (s * .12, -.42, .28), .10, .08), ((s * .18, 0, -.4), (s * .36, 0, -.78), .24, .26)], M(0xFFCB8E, .45, sss=.1), it=5); cyl((s * .42, 0, -.92), .33, .34, M(BLU, .5), .08, (0, -s * .42, 0))
            [ext(star(4, .24, .05), .03, M(0xFFE27A, .3, e=1.2), .01, (x, -.1, z), r=0) for x, z in ((-.72, .62), (.74, .34))]
        def spiral(): tube([((.10 + .062 * t) * math.cos(t), 0, (.10 + .062 * t) * math.sin(t)) for t in (i * .3 for i in range(48))], .115, M(0x3FA9FF, .2), rad=[.35 + .75 * i / 47 for i in range(48)])
    def hand2(f, flip=False):
        c = M(0xFDFBF6, .45); L = [((.02, 0, -.14), (.42, .20, .40))]
        for i, x in enumerate((-.27, -.08, .11, .29)): L.append(((x, 0, .1), (x * 1.25, 0, (.98, 1.06, .98, .80)[i] if sum(f) > 1 else 1.05), .125, .115) if f[i] else ((x, -.02, .16), (x, -.24, .04), .135, .135))
        L.append(((-.34, -.02, -.26), (-.72, -.04, .16), .135, .12) if sum(f) > 1 else ((-.36, -.06, -.22), (-.06, -.32, -.08), .13, .12)); blob(L, c, .025, 6); cyl((.02, 0, -.70), .37, .34, M(BLU, .45), .1); tor((.02, 0, -.53), .36, .05, M(0x6FA8FF, .45))
        if flip:
            bpy.context.view_layer.update()
            for o in [o for o in sc.objects if o.type in ("MESH", "CURVE")]: o.matrix_world = Matrix.Rotation(math.pi, 4, "Y") @ o.matrix_world
    VIEW = dict(board=(-18, 8), flag=(-10, 6), map=(-16, 22), medal=(-14, 6), fridge=(-30, 12), gem=(-14, 16), disco=(0, 8), mama=(-8, 38), spiral=(-16, 6), eye=(-18, 6), crown=(-10, 14), hand=(-14, 6), palm=(-14, 6), down=(-14, 6), pigeon=(14, 10), rod=(-10, 8), parcel=(-32, 26), gift=(-32, 24), home=(-28, 16), bus=(28, 16), magnet=(-20, 10), bubbles=(0, 0), brain=(-24, 18), phone=(-20, 8), lads=(-6, 6), pray=(-26, 8), clown=(-14, 6), granny=(-14, 6), moai=(-28, 8), alien=(-14, 6))
    names = [n for n in NAMES if not only or n in only][part[0] - 1::part[1]]
    for n in names:
        bpy.ops.wm.read_factory_settings(use_empty=True); MT.clear(); sc = bpy.context.scene; sc.view_settings.view_transform = "Standard"; sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 20; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.cycles.transparent_max_bounces = 12; sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = CELL * 2; sc.render.threads_mode = "FIXED"; sc.render.threads = max(1, 4 // part[1]); w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.80, .87, 1, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .62
        getattr(I, n)(); yaw, el = map(math.radians, VIEW.get(n, (-22, 12))); d = Vector((math.sin(yaw) * math.cos(el), -math.cos(yaw) * math.cos(el), math.sin(el))); q = (-d).to_track_quat("-Z", "Y"); X, Y = q @ Vector((1, 0, 0)), q @ Vector((0, 1, 0)); dg = bpy.context.evaluated_depsgraph_get(); P = []
        for o in sc.objects:
            if o.type in ("MESH", "CURVE"): e = o.evaluated_get(dg); m = e.to_mesh(); P += [((v := e.matrix_world @ x.co).dot(X), v.dot(Y)) for x in m.vertices]; e.to_mesh_clear()
        x0, x1, y0, y1 = min(p[0] for p in P), max(p[0] for p in P), min(p[1] for p in P), max(p[1] for p in P); cam = link(bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))); cam.data.type = "ORTHO"; cam.data.ortho_scale = max(x1 - x0, y1 - y0) * 1.07; cam.location = X * (x0 + x1) / 2 + Y * (y0 + y1) / 2 + d * 10; cam.rotation_mode = "QUATERNION"; cam.rotation_quaternion = q; sc.camera = cam
        for loc, e, s, c in (((-3, -4, 5), 330, 2.2, (1, .97, .92)), ((4, -3, 1), 70, 3, (.75, .85, 1)), ((2.5, 4, 3), 260, 2, (1, .92, .8))): l = bpy.data.lights.new("a", "AREA"); l.energy = e; l.size = s; l.color = c; o = link(bpy.data.objects.new("a", l)); o.location = q @ Vector((loc[0], loc[2], -loc[1])); o.rotation_euler = (-o.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"; sc.render.filepath = str(out / f"{n}.png"); bpy.ops.render.render(write_still=True)
    print("иконок:", len(names))

def logo(font, out, words):
    """название из мамалыги: каждая буква — свой кусок, сзади тёмная подложка"""
    import bpy, random
    from mathutils import Vector
    st = pathlib.Path(font)
    for k, word in enumerate(words):
        bpy.ops.wm.read_factory_settings(use_empty=True); random.seed(5 + k); sc = bpy.context.scene; sc.view_settings.view_transform = "Standard"; F = bpy.data.fonts.load(str(st)); link = lambda o: (sc.collection.objects.link(o), o)[1]
        def mat(c, c2=None, r=.4, bump=0.):
            lin = lambda c: tuple((((c >> s & 255) / 255 + .055) / 1.055) ** 2.4 for s in (16, 8, 0)); t = bpy.data.materials.new("m"); t.use_nodes = True; N, L = t.node_tree.nodes, t.node_tree.links; p = N["Principled BSDF"]; p.inputs["Base Color"].default_value = (*lin(c), 1); p.inputs["Roughness"].default_value = r; p.inputs["Coat Weight"].default_value = .35; p.inputs["Coat Roughness"].default_value = .2
            g = N.new("ShaderNodeNewGeometry")
            if c2: s = N.new("ShaderNodeSeparateXYZ"); R = N.new("ShaderNodeMapRange"); R.inputs[1].default_value, R.inputs[2].default_value = -.05, .75; X = N.new("ShaderNodeMix"); X.data_type = "RGBA"; X.inputs[6].default_value = (*lin(c2), 1); X.inputs[7].default_value = (*lin(c), 1); L.new(g.outputs["Position"], s.inputs[0]); L.new(s.outputs[2], R.inputs[0]); L.new(R.outputs[0], X.inputs[0]); L.new(X.outputs[2], p.inputs["Base Color"]); L.new(X.outputs[2], p.inputs["Emission Color"]); p.inputs["Emission Strength"].default_value = .16
            if bump: n = N.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = 11; n.inputs["Detail"].default_value = 6; n.inputs["Roughness"].default_value = .7; b = N.new("ShaderNodeBump"); b.inputs["Strength"].default_value = bump; b.inputs["Distance"].default_value = .03; L.new(g.outputs["Position"], n.inputs["Vector"]); L.new(n.outputs[0], b.inputs["Height"]); L.new(b.outputs[0], p.inputs["Normal"])
            return t
        top = mat(0xFFD84A, 0xF79A12, .42, .55); x = 0; L_ = []
        def width(t): c = bpy.data.curves.new("w", "FONT"); c.body = t; c.font = F; c.size = 1; o = link(bpy.data.objects.new("w", c)); bpy.context.view_layer.update(); v = o.dimensions.x; bpy.data.objects.remove(o); return v
        for ch in word: adv = width("I" + ch + "I") - width("II"); L_.append((ch, x, adv)); x += adv + .03
        for i, (ch, x0, adv) in enumerate(L_):
            u = (x0 + adv / 2) / x * 2 - 1; ang = -u * .10 + random.uniform(-.045, .045); z = .11 * (1 - u * u) + random.uniform(-.018, .018); big = 1 + .10 * abs(u) ** 1.5
            cu = bpy.data.curves.new("t", "FONT"); cu.body = ch; cu.font = F; cu.size = 1; cu.align_x = "CENTER"; cu.extrude = .13; cu.resolution_u = 8; o = link(bpy.data.objects.new("t", cu)); bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); me.materials.clear(); me.materials.append(top); o = link(bpy.data.objects.new("t", me)); r = o.modifiers.new("r", "REMESH"); r.mode = "VOXEL"; r.voxel_size = .011; r.use_smooth_shade = True; k_ = o.modifiers.new("s", "SMOOTH"); k_.factor = .5; k_.iterations = 34; o.location = (x0 + adv / 2 - x / 2, 0, z); o.rotation_euler = (math.pi / 2, -ang, 0); o.scale = (big,) * 3  # воксели и сглаживание вместо фаски: фаска ломается в острых углах
        d = Vector((0, -math.cos(.10), math.sin(.10))).normalized(); d = Vector((0, -math.cos(-.14), math.sin(-.14))); q = (-d).to_track_quat("-Z", "Y"); cam = link(bpy.data.objects.new("c", bpy.data.cameras.new("c"))); cam.data.lens = 90; cam.location = Vector((0, 0, .42)) + d * (x * 2.95); cam.rotation_mode = "QUATERNION"; cam.rotation_quaternion = q; sc.camera = cam; w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.85, .9, 1, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .55
        for loc, e, s, c in (((-3, -5, 5), 560, 2.5, (1, .96, .9)), ((4, -4, 1), 130, 3, (1, .85, .7)), ((0, 3, 5), 300, 3, (1, .95, .85))): l = bpy.data.lights.new("a", "AREA"); l.energy = e; l.size = s; l.color = c; o = link(bpy.data.objects.new("a", l)); o.location = loc; o.rotation_euler = (-o.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 28; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.render.film_transparent = True; sc.render.resolution_x, sc.render.resolution_y = 1240, 420; sc.render.image_settings.color_mode = "RGBA"; sc.render.filepath = str(out / f"logo_{k}.png"); bpy.ops.render.render(write_still=True)
def pack_logo(src, dst):
    """logo.bytes: int ширина, int высота листа, 2 × [int верх, int высота], int длина PNG, PNG"""
    import io; from PIL import Image
    import numpy as np
    from scipy.ndimage import distance_transform_edt as edt
    def sticker(i):
        a = np.asarray(i).astype(float); m = np.pad(a, ((40, 60), (40, 40), (0, 0))); al = m[..., 3] / 255; d = edt(al < .5); f = np.clip(17.5 - d, 0, 1); lo = np.zeros_like(f)
        for k in range(0, 17): lo = np.maximum(lo, np.roll(f, k, 0))  # подложка толщиной вниз
        base = np.array([92, 42, 12.]) * f[..., None] + np.array([52, 20, 8.]) * (1 - f[..., None]); rgb = m[..., :3] * al[..., None] + base * (1 - al[..., None]); return Image.fromarray(np.dstack([rgb, np.maximum(al, lo) * 255]).astype(np.uint8), "RGBA")
    im = [sticker(Image.open(src / f"logo_{k}.png").convert("RGBA")) for k in (0, 1)]; im = [i.crop(i.getchannel("A").point(lambda v: 255 * (v > 8)).getbbox()) for i in im]; W = 1024; im = [bleed(i.resize((W - 16, round(i.height * (W - 16) / i.width)), Image.LANCZOS)) for i in im]; H = (sum(i.height for i in im) + 24 + 3) // 4 * 4; A = Image.new("RGBA", (W, H), (92, 42, 12, 0)); y = 8; b = struct.pack("<2i", W, H)
    for i in im: A.paste(i, (8, y)); b += struct.pack("<2i", y, i.height); y += i.height + 8
    f = io.BytesIO(); A.save(f, "PNG", optimize=True); dst.write_bytes(b + struct.pack("<i", len(f.getvalue())) + f.getvalue()); print("логотип", A.size, dst.stat().st_size)

def flat(n):
    """белые значки управления: рисуются крупно и уменьшаются"""
    from PIL import Image, ImageDraw
    S = CELL * 4; im = Image.new("L", (S, S), 0); d = ImageDraw.Draw(im); u = S / 100
    import numpy as np
    from scipy.ndimage import distance_transform_edt as edt
    def fat(p, r): t = Image.new("L", (S, S), 0); q = ImageDraw.Draw(t); q.polygon([(x * u, y * u) for x, y in p], fill=255); q.line([(x * u, y * u) for x, y in p] + [(p[0][0] * u, p[0][1] * u)], fill=255, width=3); m = edt(np.asarray(t) < 128) <= r * u; im.paste(255, (0, 0), Image.fromarray((m * 255).astype("uint8")))
    if n in ("left", "right"): fat([(x if n == "right" else 100 - x, y) for x, y in ((35, 27), (72, 50), (35, 73))], 9)
    if n == "pause": [fat([(x, 27), (x + 6, 27), (x + 6, 73), (x, 73)], 8) for x in (29, 65)]
    if n == "next": [fat([(x, 30), (x + 24, 50), (x, 70)], 7.5) for x in (22, 54)]
    if n == "close": [fat([(27, a), (28, a), (74, 100 - a), (73, 100 - a)], 8) for a in (27, 73)]
    a = im.resize((CELL, CELL), Image.LANCZOS); o = Image.new("RGBA", (CELL, CELL), (255, 255, 255, 0)); o.putalpha(a); return o

def pack(src, dst, sheet):
    import io, numpy as np
    from PIL import Image
    al = [(n, c, 1) for n, c in NAMES.items()] + [("mag_" + n, chr(0xE010 + i), 1) for i, n in enumerate(MAGNETS)] + [(n, c, 0) for n, c in FLAT.items()]; rows = math.ceil(len(al) / COLS); A = Image.new("RGBA", (COLS * CELL, rows * CELL), (0, 0, 0, 0)); head = struct.pack("<3i", len(al), CELL, COLS)
    for i, (n, c, col) in enumerate(al):
        im = Image.open(src / f"{n}.png").convert("RGBA") if col else flat(n)
        if col: a = np.asarray(im).astype(float); p = a[..., :3] * a[..., 3:] / 255; q = np.dstack([p, a[..., 3]]).reshape(CELL, 2, CELL, 2, 4).mean((1, 3)); al_ = np.maximum(q[..., 3:], 1e-3); rgb = np.where(q[..., 3:] > .5, q[..., :3] * 255 / al_, 0); im = Image.fromarray(np.clip(np.dstack([rgb, q[..., 3]]), 0, 255).astype(np.uint8), "RGBA"); im = bleed(im)
        A.paste(im, (i % COLS * CELL, i // COLS * CELL)); head += struct.pack("<2i", ord(c), col)
    b = io.BytesIO(); A.save(b, "PNG", optimize=True); dst.write_bytes(head + struct.pack("<i", len(b.getvalue())) + b.getvalue()); print("иконок", len(al), "лист", A.size, "байт", dst.stat().st_size)
    if sheet: bg = Image.new("RGBA", A.size, (22, 30, 50, 255)); bg.alpha_composite(A); bg.convert("RGB").save(sheet)
CROP = dict(sunflower=.55, lollipop=.6)  # высокие и тонкие: на магните только верх, иначе не разглядеть
def magnets(black, white, dst):
    """магниты: каждая модель снята предпросмотром на чёрном и на белом (Preview -models … -bg 000000 / FFFFFF), отсюда честная прозрачность; вокруг — белая кромка наклейки и тень"""
    import numpy as np
    from PIL import Image, ImageFilter
    from scipy.ndimage import distance_transform_edt as edt
    for n in MAGNETS:
        k, w = (np.asarray(Image.open(d / f"m_{n}.png").convert("RGB")).astype(float) for d in (black, white)); a = np.clip(1 - (w - k).mean(2) / 255, 0, 1); rgb = np.clip(k / np.maximum(a, .02)[..., None], 0, 255); a[a < .03] = 0; ys, xs = np.where(a > .3); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1; im = Image.fromarray(np.dstack([rgb, a * 255]).astype(np.uint8), "RGBA").crop((x0, y0, x1, y0 + round((y1 - y0) * CROP.get(n, 1)))); S = CELL * 2; q = (S - 44) / max(im.size); im = im.resize((max(1, round(im.width * q)), max(1, round(im.height * q))), Image.LANCZOS); C = Image.new("RGBA", (S, S), (0, 0, 0, 0)); C.paste(im, ((S - im.width) // 2, (S - im.height) // 2)); c = np.asarray(C).astype(float); al = c[..., 3] / 255; d = edt(al < .5); rim = np.clip(11.5 - d, 0, 1); rgb = c[..., :3] * al[..., None] + 255 * (1 - al[..., None]); Image.fromarray(np.dstack([np.clip(rgb * 1.04, 0, 255), np.maximum(al, rim) * 255]).astype(np.uint8), "RGBA").save(dst / f"mag_{n}.png")
def bleed(im):
    """цвет под прозрачным краем — соседний, иначе вокруг иконки тёмная кайма"""
    import numpy as np
    from PIL import Image
    from scipy.ndimage import distance_transform_edt as edt
    a = np.asarray(im).copy(); m = a[..., 3] < 24; i = edt(m, return_distances=False, return_indices=True); a[..., :3][m] = a[..., :3][i[0], i[1]][m]; return Image.fromarray(a, "RGBA")

if sys.argv[1] == "render": out = pathlib.Path(sys.argv[2]); out.mkdir(parents=True, exist_ok=True); render(out, tuple(map(int, (sys.argv[3] if len(sys.argv) > 3 else "1/1").split("/"))), sys.argv[4].split(",") if len(sys.argv) > 4 else None)
elif sys.argv[1] == "logo": logo(sys.argv[2], pathlib.Path(sys.argv[3]), ["МАМАЛЫГА", "MAMALYGA"][int(sys.argv[4]):int(sys.argv[4]) + 1] if len(sys.argv) > 4 else ["МАМАЛЫГА", "MAMALYGA"])
elif sys.argv[1] == "packlogo": pack_logo(pathlib.Path(sys.argv[2]), pathlib.Path(sys.argv[3]))
elif sys.argv[1] == "magnets": magnets(*map(pathlib.Path, sys.argv[2:5]))
else: pack(pathlib.Path(sys.argv[2]), pathlib.Path(sys.argv[3]), sys.argv[4] if len(sys.argv) > 4 else None)
