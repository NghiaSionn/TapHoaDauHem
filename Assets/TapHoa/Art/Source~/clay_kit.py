"""Clay modelling kit for Blender. Coordinates are Unity's: x right, y up, z forward, metres."""
import bmesh, math, json, os, struct, zlib
from mathutils import Vector, Matrix
import paint, seen

PALETTE = """cream EBDDBE|cream_dark D2BD98|terra C47C5E|moss 6F9A80|moss_dark 557A64|wood 946847|wood_light B3875A|wood_dark 68462F
yellow FFD23F|red E8433A|blue 3D86D9|pink FF8FC8|white FFF6E6|orange F08A3C|orange_dark CF6F2A|ink 2E2A36
skin F4C6A0|skin_dark E3A880|hair 5A3D33|hair_light 7A5547|shirt FBEBCB|pants 5C4A48|shoe F2E6D2|blush F0A08A
carton C79A66|carton_light D9B283|leaf 5F9A48|leaf_dark 447A3E|leaf_light 8CBF5A|pot_clay B9694C|pot_white EDE4D3|soil 5B4033
steel A9ADB3|steel_dark 6E727C|till 6A6775|screen 9FD3E6|plastic E6DCC3|plastic_dark BFB396|plastic_red D9463B|gold F5C542
house_a E8D2A2|house_b E2BE84|house_c B9C7B4|house_d EBC987|roof_a 8FA39A|roof_b C96F4A|window 7FA0AC|window_dark 55707E
road 8E8A88|pave D2C6B2|alley B3AA9C|line C9C2B4|coffee 5B3A29|ice C98F5F|teal 1F8F8A|jar DDEBEA
sack E9DDC2|bike_red C8453A|bike_dark 46424E|tyre 3A3742|helmet F2EBDD|courier 3E6E8E|bike 5F7F8C|cat F2E3CB
white_plain FFFFFF|gold_dark C98A1E|green_shutter 6E9C7C|brick A9604A|paper F6EEDC|lamp FFE7B0|purple 9B8AC4|navy 465069
teal_shirt 37787A|teal_soft 9CC9C4|indigo_shirt 4D4D99|indigo_soft 9C9CD6|leaf_shirt 4F6B38|leaf_soft A9BE86|plum_shirt 6E3A6C|plum_soft C08BBC
straw E3C583|straw_dark B9945A|helmet_blue 3F78B8|visor 34384A|hair_grey BDB7B0|wool A8573F|wool_dark 84422F|cap F0B93A
funny 9B6BD6|funny_dark 7E52B8|hen FFF8EC|hen_shade E9DCC6|bush 5E9A4E|bush_light 7DB562|bush_dark 477B40|lion E5483C
tile_red C99C86|tile_cream D3BFA6|flag_red DA251D|flag_gold FFDD00|flower E0559A|flower_light F58CBF|sign_red C9352B|stencil 7E8A84
cub 4F8F6E|cub_light EFE8D6|rattan C9A163|rattan_dark A57F47|tank C3C8CC|tank_dark 9AA1A8|dragon D9447F|banana F4C93C|sandal E9D27A|bread D9964A
altar B5342A|altar_gold E8B437|candle FF7A3C|plate_blue 2F62A8|shutter_blue 6F93A8|shutter_line 58798C|glass_tea B7803E|chess E8CC95
silk C9281F|silk_light E8432E|tube FFF9EC|road_dark 837E7D|road_light 98948F|bicycle 4E7A6A|canopy D8564A
glass BFE0E6|aqua 5CBCCB|squid DE9A72|squid_dark B9714F|peanut D9A766|tile_rose C98F78|kerb A39C92|tin A9AFAF
tin_rust B07A54|old_brick B4704F|leaf_deep 3E6B3F|flower_deep B83683|glass_pane CFE3DF|cat_dark 6B4A3A|shadow 4A3A34|leather 7A4E36|puddle 9FB4C0|puddle_light C9DCE2|sign_glow FFDD00"""
NAMES = [c.split() for row in PALETTE.split("\n") for c in row.split("|")]
INDEX = {n: i for i, (n, _) in enumerate(NAMES)}
CELL, GRID = 16, 16
ATLAS = 1024  # The picture of the world: the colours are its upper left quarter, small pictures the rest.

# What glows at night, and when: 0 comes on as soon as the evening starts, 0.4 last. From 0.5 on it is a window: that
# starts to count at 0.5, and shines in the colour of the lamp instead of its own. Kept in the alpha of the palette.
PICTURES = {}  # name: (left, top, right, bottom) in pixels of the world's picture, see stickers.py

GLOW = {"lamp": .02, "sign_glow": .02, "candle": 0, "tube": 0, "silk": .1, "silk_light": .1, "window": .55, "window_dark": .85}


def palette(cell=CELL, changed=None):
    """Each colour is a square. Up to three quarters it gets lighter and warmer, for the soft look of clay; the last quarter
    is the light on an edge. `changed` gives some squares another colour. Row 0 is the top."""
    import numpy as np
    size = cell * GRID
    out = np.zeros((size, size, 4))
    t = 1 - (np.arange(cell) + .5) / cell
    ramp = np.where(t < .75, .84 + .22 * t / .75, 1.2)
    cold = np.clip(1 - t / .75, 0, 1)
    for i in range(GRID * GRID):
        name, hexa = NAMES[i] if i < len(NAMES) else ("", "808080")
        hexa = (changed or {}).get(name, hexa)
        rgb = np.array([int(hexa[k:k + 2], 16) / 255 for k in (0, 2, 4)])
        strip = np.minimum(1, rgb * ramp[:, None] * np.stack([1 + 0 * cold, 1 - .012 * cold, 1 - .05 * cold], -1))
        y, x = i // GRID * cell, i % GRID * cell
        out[y:y + cell, x:x + cell, :3] = strip[:, None]
        out[y:y + cell, x:x + cell, 3] = GLOW.get(name, 1)
    return out


def write_palette(path, changed=None):
    """Only the colours, 256 pixels."""
    write_picture(path, palette(CELL, changed))


def write_picture(path, picture):
    data = (picture.clip(0, 1) * 255).round().astype("uint8")
    png(path, len(data), b"".join(b"\0" + row.tobytes() for row in data), alpha=data.shape[2] == 4)


def write_floor(path, size=512):
    """Encaustic cement tiles, the floor of old Vietnamese houses: two by two of them for one metre of floor. The four
    corners of four tiles make a round flower, and each tile has a star. It repeats."""
    import numpy as np
    n = size * 3
    a = (np.arange(n) + .5) / n * 2
    x, y = np.meshgrid(a, a)
    u, v = x % 1 - .5, y % 1 - .5
    cream, red, green, line = (230, 212, 178.), (178, 84, 60.), (88, 128, 130.), (120, 92, 74.)
    base = np.broadcast_to(np.array(cream), (n, n, 3)).copy()
    r = np.hypot(u, v); angle = np.arctan2(v, u)
    cu, cv = .5 - abs(u), .5 - abs(v)
    corner = np.hypot(cu, cv); turn = np.arctan2(cv, cu)
    def lay(mask, colour, k=1.0): base[mask] = base[mask] * (1 - k) + np.array(colour, float) * k
    lay(corner < .36, green)
    lay(corner < .325, cream)
    lay(corner < .1 + .2 * abs(np.cos(2 * turn)) ** .8, red)
    lay(corner < .075, cream)
    lay(corner < .045, green)
    star = np.minimum(np.maximum(abs(u), abs(v)), (abs(u) + abs(v)) / 2 ** .5)
    lay(np.maximum(abs(u), abs(v)) < .125, green)
    lay((abs(u) + abs(v)) / 2 ** .5 < .125, green)
    lay(r < .075, cream)
    lay(r < .042, red)
    # Quieter, so that goods, rings and people stay in front of it.
    base = base * .66 + np.array((216, 184, 146.)) * .34
    lay(np.minimum(cu, cv) < .009, line, .4)
    small = base.reshape(size, 3, size, 3, 3).mean((1, 3)).round().clip(0, 255).astype("uint8")
    png(path, size, b"".join(b"\0" + row.tobytes() for row in small))


def png(path, size, raw, alpha=False):
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6 if alpha else 2, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


class Model:
    """Collects pieces, each in one colour, and writes them as one mesh."""

    def __init__(self, name):
        self.name, self.v, self.n, self.uv, self.t = name, [], [], [], []
        self.q = []  # The number of the piece of each triangle.
        self.p, self.c = [], []  # Where a point lies on the detail picture, and how much of each kind of paint it has.
        self.pieces = 0
        self.near = []  # Names of models that stand next to it and take its light.
        self.ghost, self.ghosts = False, []  # Pieces that throw no shade: their triangles.
        self.ground, self.reach = None, None  # For the shade in corners: does it stand on the floor, how far do we look.

    def add(self, bm, colour, crease=50, shade=None, both=False, axis=None, facing=None, picture=None, edge=None, grain=None):
        """colour: a name, or a function of the face centre that gives a name. shade: (low, high) y for the gradient.
        picture: (name, function of a point that gives its place on the picture, 0 to 1 each way).
        edge: faces that turn away from this many straight sides catch more light. grain: the axis the wood runs along."""
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if axis:  # An open piece around a line: its faces look away from that line.
            for f in bm.faces:
                c = f.calc_center_median()
                if f.normal.x * (c.x - axis[0]) + f.normal.z * (c.z - axis[1]) < 0: f.normal_flip()
        bmesh.ops.triangulate(bm, faces=bm.faces)
        if facing:  # Flat pieces that all look the same way.
            for f in bm.faces:
                if f.normal.dot(Vector(facing)) < 0: f.normal_flip()
        ys = [v.co.y for v in bm.verts]
        low, high = shade or (min(ys), max(ys))
        cos = math.cos(math.radians(crease))
        seen = {}
        self.pieces += 1
        spot = (self.pieces * .618034 % 1, self.pieces * .754878 % 1)
        tone = (spot[0] - .5) * .3  # No two planks or bricks have quite the same colour.
        own = bm.verts.layers.float_vector.get("own")
        size = [max(c) - min(c) for c in zip(*((v[own] if own else v.co) for v in bm.verts))]
        for face in bm.faces:
            if face.calc_area() < 1e-9: continue
            lit = False
            if own:  # The piece as it was before it was turned.
                pts = [vert[own] for vert in face.verts]
                way = (pts[1] - pts[0]).cross(pts[2] - pts[0]).normalized()
                lit = edge and max(abs(c) for c in way) < .98
            else:
                pts, way = [vert.co for vert in face.verts], face.normal
            flat = max(range(3), key=lambda i: abs(way[i]))
            along = grain if grain is not None else max(range(3), key=lambda i: size[i])
            rest = [i for i in range(3) if i != flat]
            if along not in rest: along = max(rest, key=lambda i: size[i])
            across = [i for i in rest if i != along][0]
            name = colour(face.calc_center_median()) if callable(colour) else colour
            cell = INDEX[name]
            kind, much = paint.KINDS.get(name, (0, 0)) if not picture else (0, 0)
            rough = [0, 0, 0, 0]; rough[kind] = much
            scale = paint.SCALE[kind]
            start = (0, 0) if kind == paint.TILES else spot
            corner = []
            for vert, at in zip(face.verts, pts):
                normal = Vector()
                for other in vert.link_faces:
                    if other.normal.dot(face.normal) >= cos: normal += other.normal * other.calc_area()
                normal = (normal if normal.length > 1e-12 else face.normal).normalized()
                t = 0.5 if high - low < 1e-6 else min(1, max(0, (vert.co.y - low) / (high - low)))
                u = (cell % GRID + 0.5) / GRID
                if much and kind in (0, 1): t = min(1, max(0, t + tone))
                w = 1 - (cell // GRID + 1 - (.92 if lit else .06 + .64 * t)) / GRID
                u, w = u / 2, .5 + w / 2
                if picture:
                    x0, y0, x1, y1 = PICTURES[picture[0]]
                    px, py = picture[1](vert.co)
                    u, w = (x0 + (x1 - x0) * px) / ATLAS, 1 - (y1 + (y0 - y1) * py) / ATLAS
                place_on = (round(at[across] * scale[0] + start[0], 3), round(at[along] * scale[1] + start[1], 3))
                key = (vert.index, cell, lit, flat, along, round(u, 4), tuple(round(c, 2) for c in normal))
                if key not in seen:
                    seen[key] = len(self.v) // 3
                    self.v += [round(c, 4) for c in vert.co]
                    self.n += [round(c, 3) for c in normal]
                    self.uv += [round(u, 5), round(w, 5)]
                    self.p += place_on
                    self.c += rough
                corner.append(seen[key])
            if self.ghost: self.ghosts += [len(self.t) // 3 + i for i in range(2 if both else 1)]
            self.t += corner
            if both: self.t += corner[::-1]
            self.q += [self.pieces] * (2 if both else 1)
        bm.free()
        return self

    @property
    def triangles(self): return len(self.t) // 3

    # ---- pieces ----
    def box(self, x, y, z, w, h, d, colour, r=0.03, seg=2, rot=None, cuts=(), **k):
        """A box with round edges. x, y, z is its middle."""
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=(w, h, d), verts=bm.verts)
        r = min(r, 0.49 * min(w, h, d))
        if r > 0.0005:
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=r, segments=seg, profile=0.5, affect="EDGES", clamp_overlap=True)
        for axis, at in cuts:  # A large piece needs more points, so that shade can end somewhere.
            way = Vector([1 if i == axis else 0 for i in range(3)])
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=way * at, plane_no=way)
        remember(bm)
        place(bm, (x, y, z), rot)
        return self.add(bm, colour, edge=True, **k)

    def ball(self, x, y, z, rx, ry, rz, colour, seg=12, rings=8, rot=None, shape=None, **k):
        bm = bmesh.new()
        top, bottom = bm.verts.new((0, 1, 0)), bm.verts.new((0, -1, 0))
        ring = []
        for i in range(1, rings):
            a = math.pi * i / rings
            ring.append([bm.verts.new((math.sin(a) * math.sin(2 * math.pi * j / seg), math.cos(a),
                                       math.sin(a) * math.cos(2 * math.pi * j / seg))) for j in range(seg)])
        for j in range(seg):
            n = (j + 1) % seg
            bm.faces.new((top, ring[0][j], ring[0][n]))
            bm.faces.new((bottom, ring[-1][n], ring[-1][j]))
            for a, b in zip(ring, ring[1:]): bm.faces.new((a[j], b[j], b[n], a[n]))
        if shape:
            for v in bm.verts: v.co = Vector(shape(v.co))
        bmesh.ops.scale(bm, vec=(rx, ry, rz), verts=bm.verts)
        place(bm, (x, y, z), rot)
        return self.add(bm, colour, crease=80, **k)

    def lathe(self, profile, colour, x=0, y=0, z=0, seg=12, sx=1, sz=1, rot=None, arc=None, crease=50, **k):
        """Turns (radius, height) points around y. arc: (from, to) in degrees, 0 is the front (+z)."""
        bm = bmesh.new()
        full = arc is None
        a0, a1 = (0, 360) if full else arc
        count = seg if full else seg + 1
        rings = []
        for r, h in profile:
            if r < 1e-5: rings.append([bm.verts.new((0, h, 0))])
            else:
                rings.append([bm.verts.new((sx * r * math.sin(math.radians(a0 + (a1 - a0) * j / seg)), h,
                                            sz * r * math.cos(math.radians(a0 + (a1 - a0) * j / seg)))) for j in range(count)])
        for a, b in zip(rings, rings[1:]):
            for j in range(seg):
                n = (j + 1) % count
                f = [a[j % len(a)], a[n % len(a)], b[n % len(b)], b[j % len(b)]]
                f = list(dict.fromkeys(f))
                if len(f) > 2: bm.faces.new(f)
        place(bm, (x, y, z), rot)
        if not rot and profile[0][0] > 1e-5 and profile[-1][0] > 1e-5 and arc: k["axis"] = (x, z)
        return self.add(bm, colour, crease=crease, **k)

    def tube(self, points, radius, colour, seg=6, **k):
        """A round bar through points. radius: one number or one for each point."""
        bm = bmesh.new()
        pts = [Vector(p) for p in points]
        radii = radius if isinstance(radius, (list, tuple)) else [radius] * len(pts)
        rings, side = [], None
        for i, p in enumerate(pts):
            way = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            if side is None: side = way.orthogonal().normalized()
            side = (side - way * side.dot(way)).normalized()
            up = way.cross(side)
            rings.append([bm.verts.new(p + (side * math.cos(2 * math.pi * j / seg) + up * math.sin(2 * math.pi * j / seg)) * radii[i])
                          for j in range(seg)])
        for a, b in zip(rings, rings[1:]):
            for j in range(seg): bm.faces.new((a[j], a[(j + 1) % seg], b[(j + 1) % seg], b[j]))
        bm.faces.new(rings[0]); bm.faces.new(rings[-1])
        return self.add(bm, colour, crease=70, **k)

    def limb(self, a, b, ra, rb, colour, seg=8, **k):
        """A bar with round ends, for arms and legs."""
        a, b = Vector(a), Vector(b)
        way = (b - a).normalized()
        return self.tube([a - way * ra * 0.92, a - way * ra * 0.55, a, b, b + way * rb * 0.55, b + way * rb * 0.92],
                         [ra * 0.35, ra * 0.82, ra, rb, rb * 0.82, rb * 0.35], colour, seg, **k)

    def sheet(self, corners, colour, both=False, **k):
        """A flat piece through its corners."""
        bm = bmesh.new()
        bm.faces.new([bm.verts.new(c) for c in corners])
        return self.flat(bm, colour, both, **k)

    def text(self, words, x, y, z, high, colour, rot=None, fine=1):
        """Flat letters of the game's own font. x, y, z is their middle. They look to -z before rot; high is the height
        of a line. Rows are divided by a new line."""
        import bpy, os
        path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Fonts", "Baloo2-ExtraBold.ttf")
        curve = bpy.data.curves.new("words", "FONT")
        curve.font = bpy.data.fonts.load(path, check_existing=True)
        curve.body, curve.size, curve.resolution_u, curve.space_line = words, high, fine, .82
        curve.align_x, curve.align_y = "CENTER", "CENTER"
        o = bpy.data.objects.new("words", curve)
        bpy.context.collection.objects.link(o)
        bpy.context.view_layer.update()
        bm = bmesh.new()
        bm.from_mesh(o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh())
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bmesh.ops.dissolve_limit(bm, angle_limit=.09, verts=bm.verts, edges=bm.edges)
        ys = [v.co.y for v in bm.verts]
        bmesh.ops.translate(bm, vec=(0, -(min(ys) + max(ys)) / 2, 0), verts=bm.verts)
        bpy.data.objects.remove(o)
        place(bm, (0, 0, 0), rot)
        look = bmesh.new()
        point = look.verts.new((0, 0, -1)); place(look, (0, 0, 0), rot); facing = tuple(point.co); look.free()
        bmesh.ops.translate(bm, vec=(x, y, z), verts=bm.verts)
        return self.add(bm, colour, facing=facing)

    def picture(self, name, x, y, z, w, h, rot=None, crop=(0, 0, 1, 1)):
        """A small painted picture, flat, that looks to -z before rot. crop: the part of it, left bottom right top."""
        bm = bmesh.new()
        for px, py in ((-1, -1), (-1, 1), (1, 1), (1, -1)): bm.verts.new((px * w / 2, py * h / 2, 0))
        bm.faces.new(bm.verts[:])
        places = [((v.co.x / w + .5), (v.co.y / h + .5)) for v in bm.verts]
        look = bmesh.new(); point = look.verts.new((0, 0, -1)); place(look, (0, 0, 0), rot); facing = tuple(point.co); look.free()
        place(bm, (x, y, z), rot)
        at = {tuple(round(c, 5) for c in v.co): (crop[0] + (crop[2] - crop[0]) * a, crop[1] + (crop[3] - crop[1]) * b) for v, (a, b) in zip(bm.verts, places)}
        return self.add(bm, "white", facing=facing, picture=(name, lambda c: at[tuple(round(v, 5) for v in c)]))

    def wrap(self, name, x, y, z, r, low, high, arc=(90, 270), seg=6, sx=1, sz=1, crop=(0, 0, 1, 1), top=None):
        """A picture around a round thing. 180 is the front. top: the radius at the upper side."""
        a0, a1 = arc
        def at(c):
            a = math.degrees(math.atan2((c.x - x) / sx, (c.z - z) / sz)) % 360
            if a < a0 - 1: a += 360
            px, py = (a1 - a) / (a1 - a0), (c.y - y - low) / (high - low)
            return crop[0] + (crop[2] - crop[0]) * px, crop[1] + (crop[3] - crop[1]) * py
        return self.lathe([(r, low), (r if top is None else top, high)], "white", x, y, z, seg=seg, sx=sx, sz=sz, arc=arc, crease=80, picture=(name, at))

    def disc(self, name, x, y, z, r, seg=12, crop=(0, 0, 1, 1)):
        """A round picture that looks up; its lower side is at the front."""
        def at(c): return (crop[0] + (crop[2] - crop[0]) * ((c.x - x) / r / 2 + .5), crop[1] + (crop[3] - crop[1]) * ((c.z - z) / r / 2 + .5))
        return self.lathe([(r, 0), (0, 0)], "white", x, y, z, seg=seg, picture=(name, at), facing=(0, 1, 0))

    def flat(self, bm, colour, both, **k):
        return self.add(bm, colour, both=both, **k)

    def wave(self, x, y, z, w, d, colour, waves=10, high=0.035, thick=0.03, rot=None, per=4, down=-1, **k):
        """Corrugated metal: the waves run along x, the grooves along z. x, y, z is its middle.
        down: the way along z that the roof goes down."""
        bm = bmesh.new()
        steps = waves * per
        rows = []
        for i in range(steps + 1):
            px = -w / 2 + w * i / steps
            py = high * math.cos(2 * math.pi * i / per)
            rows.append([bm.verts.new((px, py, -d / 2)), bm.verts.new((px, py, d / 2)),
                         bm.verts.new((px, py - thick, d / 2)), bm.verts.new((px, py - thick, -d / 2))])
        for a, b in zip(rows, rows[1:]):
            for j in (0, 1, 3): bm.faces.new((a[j], a[(j + 1) % 4], b[(j + 1) % 4], b[j]))  # Nobody sees it from below.
        bm.faces.new(rows[0]); bm.faces.new(rows[-1])
        own = bm.verts.layers.float_vector.new("own")  # So that a tile of the paint lies on each wave, and rows go down.
        for v in bm.verts: v[own] = ((v.co.x + w / 2) / w * waves * .3 + .15, v.co.y, v.co.z * -down)
        place(bm, (x, y, z), rot)
        return self.add(bm, colour, crease=60, grain=2, **k)


def remember(bm):
    own = bm.verts.layers.float_vector.new("own")
    for v in bm.verts: v[own] = v.co


def place(bm, at, rot):
    if rot: 
        turn = (Matrix.Rotation(math.radians(rot[1]), 3, "Y") @ Matrix.Rotation(math.radians(rot[0]), 3, "X")
                @ Matrix.Rotation(math.radians(rot[2]), 3, "Z"))
        bmesh.ops.transform(bm, matrix=turn.to_4x4(), verts=bm.verts)
    bmesh.ops.translate(bm, vec=at, verts=bm.verts)


def save(models, path):
    kept = path + ".shade"  # What was worked out before, for models that did not change.
    cache = json.load(open(kept)) if os.path.exists(kept) else {}
    by = {m.name: m for m in models}
    out = []
    for m in models:
        painted = 3 * len(m.p) == 2 * len(m.v)  # Not the light and shadow that lie on the ground, see painted().
        s = paint.shade(m, cache, [by[n] for n in m.near]) if painted else []
        p = [c for i in range(len(s)) for c in (m.p[2 * i], m.p[2 * i + 1], s[i])]
        t, kinds = seen.shown(m), m.c if painted else []
        kept_points = sorted(set(t)) if len(t) < len(m.t) else range(len(m.v) // 3)
        place_of = {k: i for i, k in enumerate(kept_points)}
        def pick(values, size): return [c for k in kept_points for c in values[size * k:size * (k + 1)]]
        out.append(dict(name=m.name, v=pick(m.v, 3), n=pick(m.n, 3), uv=pick(m.uv, 2), p=pick(p, 3), c=pick(kinds, 4), t=[place_of[k] for k in t]))
        if len(t) < len(m.t): print("SEEN", m.name, len(t) // 3, "of", m.triangles)
    with open(path, "w") as f: f.write(json.dumps({"meshes": out}, separators=(",", ":")))
    with open(kept, "w") as f: f.write(json.dumps(cache))
    for m in models: print("MESH", m.name, m.triangles)
