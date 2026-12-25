"""Pieces that many models share: leaves, pots, jars, labels, broken plaster, shutters. They follow the concept pictures in
design/art/concept. Fronts look to -z."""
import bmesh, math, random
from mathutils import Vector


def ring(count, start=0):
    for i in range(count):
        a = math.radians(start + 360 * i / count)
        yield i, math.sin(a), math.cos(a)


def blade(m, at, angle, lean, length, width, colour, droop=30, steps=3, fold=.3):
    """One leaf from `at`, folded along its middle. lean: how steep it starts, in degrees. droop: how much it bends down."""
    a = math.radians(angle)
    out, side = Vector((math.sin(a), 0, math.cos(a))), Vector((math.cos(a), 0, -math.sin(a)))
    steps = max(2, steps)
    p, tilt, rows = Vector(at), lean, []
    for i in range(steps + 1):
        t = i / steps
        w = width * math.sin(math.pi * min(1, .12 + .88 * t) ** .8) if i < steps else 0
        up = Vector((0, 1, 0))
        if w < 1e-4 or i == 0: rows.append([p.copy()])
        else: rows.append([p - side * w + up * w * fold, p.copy(), p + side * w + up * w * fold])
        if i < steps:
            e = math.radians(tilt)
            p = p + (out * math.cos(e) + up * math.sin(e)) * (length / steps)
            tilt -= droop
    bm = bmesh.new()
    made = [[bm.verts.new(q) for q in row] for row in rows]
    for r, s in zip(made, made[1:]):
        if len(r) == 1 and len(s) == 3:
            bm.faces.new((r[0], s[0], s[1])); bm.faces.new((r[0], s[1], s[2]))
        elif len(r) == 3 and len(s) == 1:
            bm.faces.new((r[0], s[0], r[1])); bm.faces.new((r[1], s[0], r[2]))
        else:
            bm.faces.new((r[0], s[0], s[1], r[1])); bm.faces.new((r[1], s[1], s[2], r[2]))
    m.add(bm, colour, both=True, crease=20, facing=(0, 1, 0))


LEAVES = ("leaf", "leaf_light", "leaf_dark", "leaf_deep")


def pot(m, x, y, z, k, colour="pot_clay", seg=12):
    """A clay pot with a thick rim, filled with soil. k = 1 is .3 high."""
    m.lathe([(0, 0), (.125 * k, 0), (.17 * k, .22 * k), (.2 * k, .225 * k), (.205 * k, .29 * k), (.165 * k, .295 * k), (.155 * k, .25 * k), (0, .255 * k)],
            lambda c: "soil" if math.hypot(c.x - x, c.z - z) < .13 * k and c.y > y + .2 * k else colour, x, y, z, seg=seg)


def plant(m, x, y, z, k, colour="pot_clay", count=11, turn=0, steps=3, seg=10):
    pot(m, x, y, z, k, colour, seg)
    for i in range(count):
        low = i < count * .55
        blade(m, (x, y + .25 * k, z), turn + i * 137.5, (48 if low else 74) + 6 * (i % 3), (.44 if low else .56) * k * (1 - .06 * (i % 3)), .085 * k,
              LEAVES[(i * 2 + low) % 4 if low else i % 2], droop=34 if low else 24, steps=steps)


def flowers(m, points, k=.1, seed=5):
    """Clumps of bougainvillea: rough balls in three pinks, with leaves that stick out."""
    rng = random.Random(seed)
    for i, p in enumerate(points):
        r = k * rng.uniform(.75, 1.25)
        rough = [rng.uniform(.72, 1.25) for _ in range(40)]
        count = [0]
        def shape(v):
            count[0] += 1
            return v * rough[count[0] % 40]
        m.ball(*p, r, r * .85, r, ("flower", "flower_deep", "flower", "flower_light")[i % 4], seg=6, rings=4, shape=shape, rot=(rng.uniform(0, 90), rng.uniform(0, 360), 0))
        if i % 2 == 0:
            for j in range(2): blade(m, p, rng.uniform(0, 360), rng.uniform(-20, 50), r * 2.1, r * .5, LEAVES[(i + j) % 3], steps=2, droop=25)


def jar(m, x, y, z, r, h, inside, lid, seg=10):
    m.lathe([(0, 0), (r * .85, 0), (r, r * .2), (r, h * .72)], inside, x, y, z, seg=seg)
    m.lathe([(r * 1.01, h * .72), (r * .96, h * .82), (r * .72, h * .88)], "jar", x, y, z, seg=seg)
    m.lathe([(r * .84, h * .87), (r * .84, h * .99), (r * .7, h), (0, h)], lid, x, y, z, seg=seg)


def chip(m, x, y, z, w, h, wall="cream", axis="z", side=-1, seed=1, bricks=True):
    """Plaster that came off, with old bricks behind. It lies on a wall that looks along `axis` to `side`."""
    rng = random.Random(seed)
    def spread(k, off, colour):
        pts = []
        for i in range(11):
            a = 2 * math.pi * i / 11
            r = k * rough[i]
            u, v = math.cos(a) * w / 2 * r, math.sin(a) * h / 2 * r
            pts.append((x + u, y + v, z + side * off) if axis == "z" else (x + side * off, y + v, z + u))
        m.sheet(pts, colour, facing=(0, 0, side) if axis == "z" else (side, 0, 0))
    rough = [rng.uniform(.72, 1.18) for _ in range(11)]
    spread(1.12, .004, wall + "_dark" if wall in ("cream", "moss") else "cream_dark")
    spread(1, .007, "brick")
    if not bricks: return
    step = .085
    for j in range(int(h * .62 / step)):
        for i in range(int(w * .6 / .19) + 1):
            u = -w * .3 + .19 * i + .095 * (j % 2) - .04; v = -h * .3 + step * j + .02
            if (u / (w * .42)) ** 2 + (v / (h * .42)) ** 2 > 1: continue
            a, b = .08, .032
            q = [(u - a, v - b), (u + a, v - b), (u + a, v + b), (u - a, v + b)]
            m.sheet([(x + s, y + t, z + side * .011) if axis == "z" else (x + side * .011, y + t, z + s) for s, t in q], ("old_brick", "terra", "brick")[(i + j) % 3],
                    facing=(0, 0, side) if axis == "z" else (side, 0, 0))


def shutter(m, x, y, z, w, h, colour="green_shutter", dark="moss_dark", turn=0, axis="z", side=-1, slats=6):
    """One leaf of a shutter with its slats. axis and side: which way it looks."""
    rot = (0, turn, 0) if axis == "z" else (0, 90 + turn, 0)
    m.box(x, y, z, w, h, .04, colour, r=.012, seg=1, rot=rot)
    t = math.radians(rot[1])
    for f in (side,):
        way = (math.sin(t) * f * (1 if axis == "z" else 1), math.cos(t) * f)
        if axis == "x": way = (side, 0) if turn == 0 else way
        for i in range(slats):
            v = y - h * .39 + h * .78 * (i + .5) / slats
            a = Vector((math.cos(t), 0, -math.sin(t))) * w * .36
            for lo, hi, off, c in ((-.42, .0, .021, dark), (.0, .36, .026, colour)):
                b = h * .78 / slats
                c0 = Vector((x + way[0] * off, 0, z + way[1] * off))
                m.sheet([tuple(c0 - a + Vector((0, v + lo * b, 0))), tuple(c0 + a + Vector((0, v + lo * b, 0))),
                         tuple(c0 + a + Vector((0, v + hi * b, 0))), tuple(c0 - a + Vector((0, v + hi * b, 0)))], c, facing=(way[0], 0, way[1]))
