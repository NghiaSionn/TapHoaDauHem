"""The 24 goods, after design/art/concept/01-hang-hoa.png. The same function makes the small models that stand on the shelves
(at most 160 triangles each) and, with fine=True, the ones that are only used for the icons. Fronts look to -z.
A good is at most .18 wide and .29 high, so that six stand on a board."""
import bmesh, math
from parts import ring


def pillow(m, name, w, h, d, low, nx, ny, x=0, z=0, back=True, crop=(0, 0, 1, 1), seal=.07, colour=None):
    """A bag with air in it and a flat seal at the top and the bottom, with a painted front and back."""
    def swell(u, v):
        v = min(1, max(0, (v - seal) / (1 - 2 * seal)))
        return d / 2 * (math.sin(math.pi * u) * math.sin(math.pi * v)) ** .55 if 0 < u < 1 and 0 < v < 1 else 0
    rows = [0, seal, *[seal + (1 - 2 * seal) * j / ny for j in range(1, ny)], 1 - seal, 1]
    for side in (-1, 1) if back else (-1,):
        bm = bmesh.new()
        grid = [[bm.verts.new((x + w * (i / nx - .5) * (1 - .05 * math.sin(math.pi * v)), low + h * v, z + side * (.003 + swell(i / nx, v)))) for i in range(nx + 1)] for v in rows]
        for a, b in zip(grid, grid[1:]):
            for i in range(nx): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
        def at(c):
            u = (c.x - x) / w + .5
            if side > 0: u = 1 - u
            return crop[0] + (crop[2] - crop[0]) * min(1, max(0, u)), crop[1] + (crop[3] - crop[1]) * (c.y - low) / h
        flat = dict(colour="white", picture=(name, at)) if not colour else dict(colour=colour)
        m.add(bm, crease=70, facing=(0, 0, side), **flat)


def slab(m, points, z, deep, colour, turn=0, at=(0, 0), step=0):
    """A flat thing cut along its outline, that stands up. step: how much smaller its front is, for a round edge."""
    a = math.radians(turn)
    bm = bmesh.new()
    def row(zz, k): return [bm.verts.new((at[0] + (x * k) * math.cos(a) - (y * k) * math.sin(a), at[1] + (x * k) * math.sin(a) + (y * k) * math.cos(a), zz)) for x, y in points]
    rows = [row(z + deep / 2, 1), row(z - deep / 2 + (step and deep * .3), 1)] + ([row(z - deep / 2, 1 - step)] if step else [])
    for p, q in zip(rows, rows[1:]):
        for i in range(len(points)): bm.faces.new((p[i], p[(i + 1) % len(points)], q[(i + 1) % len(points)], q[i]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1])
    m.add(bm, colour, crease=40)


def goods(model, fine=False):
    new = (lambda name: model("icon_" + name)) if fine else model
    s = (lambda few, many: many) if fine else (lambda few, many: few)
    soft = dict(r=.01, seg=s(1, 3))
    bag = s((3, 3), (14, 16))

    pillow(new("good_noodle"), "noodle", .178, .235, .095, .004, *bag)
    pillow(new("good_snack"), "snack", .178, .262, .105, .004, *bag)

    m = new("good_soda")
    n = s(9, 32)
    m.lathe([(0, .002), (.054, 0), (.07, .022)], "steel", seg=n)
    m.wrap("soda", 0, 0, 0, .07, .022, .222, arc=(90, 270), seg=s(5, 18)); m.wrap("soda", 0, 0, 0, .07, .022, .222, arc=(270, 450), seg=s(4, 18))
    m.lathe([(.07, .222), (.057, .25), (.056, .256), (.049, .248), (0, .248)], "steel", seg=n)
    if fine: m.ball(0, .252, -.014, .016, .004, .024, "steel_dark", seg=14, rings=5); m.ball(0, .2525, .022, .02, .002, .014, "tin", seg=14, rings=4)
    else: m.box(0, .251, -.012, .022, .006, .04, "steel_dark", r=0)

    m = new("good_candy")
    n = s(8, 32)
    m.lathe([(0, 0), (.066, 0), (.076, .014), (.076, .13)], "pink", seg=n) if not fine else m.lathe([(0, 0), (.06, 0), (.069, .014), (.069, .135)], "flower", seg=n)
    m.lathe([(.077, .13), (.077, .14), (.056, .172)], "jar", seg=n, crease=80)
    m.lathe([(.062, .168), (.066, .174), (.066, .206), (.056, .215), (0, .215)], "red", seg=n)
    for i in range(s(7, 60)):
        a, y = i * (2.4 if not fine else .5236) + (.26 * (i // 12) if fine else 0), (.045 + .055 * (i % 2)) if not fine else .02 + .024 * (i // 12) + .004 * (i % 2)
        if fine: m.box(.068 * math.sin(a), y, .068 * math.cos(a), .034, .021, .022, ("pink", "blush", "flower_light")[(i + i // 12) % 3], r=.008, seg=3, rot=(0, math.degrees(a), 18 * (i % 5) - 36))
        else: m.sheet([(.079 * math.sin(a + p), y + q, .079 * math.cos(a + p)) for p, q in ((-.2, -.009), (.1, -.015), (.2, .008), (-.1, .014))], ("white", "flower_light", "blush")[i % 3], axis=(0, 0))

    m = new("good_coffee")
    n = s(8, 32)  # The lid is wider than the cup.
    m.lathe([(0, 0), (.045, 0), (.059, .125)], "coffee", seg=n)
    m.lathe([(.059, .125), (.064, .165), (.074, .167), (.074, .178), (.062, .18), (.06, .165), (0, .162)], lambda c: "ice" if c.y < .164 and math.hypot(c.x, c.z) < .05 else "jar", seg=n)
    m.lathe([(.056, .075), (.0615, .125)], "wood", seg=n, axis=(0, 0)) if fine else None
    for x, z, a in ((.024, -.022, 20), (-.026, -.006, 50), (.004, .028, 10))[:s(2, 3)]: m.box(x, .17, z, .036, .034, .036, "white", r=s(0, .008), seg=3, rot=(18, a, 12))
    m.tube([(.0, .16, .012), (.018, .262, .012), (.052, .285, .008)], .0075, "banana", seg=s(4, 12))
    if fine:
        for i in range(3): m.tube([(.0135 + .0015 * i, .238 + .009 * i, .012), (.0142 + .0015 * i, .242 + .009 * i, .012)], .0092, "gold", seg=12)

    m = new("good_fish_sauce")
    n = s(10, 30)
    m.lathe([(0, 0), (.052, 0), (.057, .012), (.057, .15), (.045, .185), (.024, .212), (.022, .246)], lambda c: "jar" if c.y > .213 else "brick", seg=n, crease=70)
    m.lathe([(.028, .238), (.028, .284), (0, .287)], "red", seg=s(7, 26))
    m.wrap("fish_sauce", 0, 0, 0, .0592, .03, .143, arc=(108, 252), seg=s(4, 12)); m.wrap("fish_sauce", 0, 0, 0, .0592, .03, .143, arc=(288, 432), seg=s(4, 12))

    m = new("good_melon_seed")  # The round tin of the new year.
    n = s(10, 40)
    m.lathe([(.082, .008), (.082, .012)], "gold", seg=n, axis=(0, 0))
    m.wrap("flowers", 0, 0, 0, .082, .01, .105, arc=(90, 270), seg=n // 2); m.wrap("flowers", 0, 0, 0, .082, .01, .105, arc=(270, 450), seg=n // 2)
    m.lathe([(.088, .1), (.09, .104), (.09, .128), (.084, .135), (.07, .135)], "gold", seg=n)
    m.disc("flowers", 0, .1355, 0, .072, seg=n, crop=(.1, .1, .9, .9))
    m.lathe([(0, 0), (.086, 0), (.086, .012), (.08, .014)], "gold_dark", seg=n) if fine else None

    m = new("good_bread")
    for x, z, a in ((-.04, .02, 5), (.04, -.004, -4)):
        t = math.radians(a)
        m.lathe([(0, -.135), (.026, -.127), (.041, -.08), (.042, .07), (.028, .124), (0, .135)] if not fine else [(.042 * max(0, 1 - abs(i / 12) ** 3.2) ** .5, .138 * i / 12) for i in range(-12, 13)], "bread", x, .15, z, seg=s(6, 22), rot=(0, 0, a), crease=80)
        for y in s((.12, .19), (.07, .115, .16, .205, .245)):
            t = math.radians(a); wide = .034 * math.sqrt(max(.1, 1 - ((y - .15) / .138) ** 2))
            cx, deep = x - (y - .15) * math.sin(t), .04 * math.sqrt(max(.1, 1 - ((y - .15) / .138) ** 2))
            if fine: m.ball(cx, y, z - deep * .9, wide * .95, .009, .01, "carton_light", seg=14, rings=6, rot=(0, 0, a + 28))
            else: m.sheet([(cx - wide * .8, y - .016, z - deep - .004), (cx + wide * .7, y + .02, z - deep - .004), (cx + wide * .7, y + .006, z - deep - .004), (cx - wide * .8, y - .028, z - deep - .004)], "carton_light", facing=(0, 0, -1))

    m = new("good_egg")  # A tray of eggs, leaned to the front so that it can be seen.
    lean = 38
    c0, s0 = math.cos(math.radians(lean)), math.sin(math.radians(lean))
    def lay(u, v, w): return u, .012 + (v + .068) * s0 + w * c0, (v + .068) * c0 * .95 - .055 - w * s0
    m.box(*lay(0, 0, .008), .18, .03, .15, "carton", r=s(0, .008), seg=2, rot=(-lean, 0, 0))
    for i in range(3):
        for j in range(3 if not fine else 3):
            m.ball(*lay(-.055 + .055 * i, -.046 + .046 * j, .036), .025, .031, .024, ("skin", "blush", "skin_dark")[(i + 2 * j) % 3] if fine else ("skin", "skin_dark")[(i + j) % 2], seg=s(4, 18), rings=s(3, 12), rot=(-lean, 0, 0))
    if fine:
        for i in range(4):
            for j in range(4): m.ball(*lay(-.082 + .0547 * i, -.067 + .0445 * j, .022), .009, .017, .009, "carton_light", seg=10, rings=6, rot=(-lean, 0, 0))

    m = new("good_notebook")
    for x, z, a, k in ((.01, .022, -6, 0), (-.006, -.014, 4, 1)):
        m.box(x, .124, z, .16, .22, .016, "paper", r=0, rot=(0, 0, a))
        for side in (-1, 1): m.box(x, .125, z + .011 * side, .168, .232, .006, "teal_soft" if k else "wool", r=s(0, .003), seg=2, rot=(0, 0, a))
        m.box(x - .083 * math.cos(math.radians(a)), .125 - .083 * math.sin(math.radians(a)), z, .009, .232, .028, "teal" if k else "wool_dark", r=s(0, .004), seg=2, rot=(0, 0, a))
    m.picture("notebook", -.006, .125, -.0315, .162, .226, rot=(0, 0, 4))
    m.picture("notebook", .01, .125, .0365, .162, .226, rot=(0, 180, 6))

    m = new("good_ice_cream")
    n = s(3, 10)
    for x, z, top, low, a in ((-.043, .014, "pink", "white", 5), (.043, -.006, "leaf_light", "banana", -4)):
        arch = [(-.04, -.005)] + [(-.04 * math.cos(math.pi * i / n), .075 + .04 * math.sin(math.pi * i / n)) for i in range(n + 1)] + [(.04, -.005)]
        slab(m, arch, z, .04, top, a, (x, .16), step=.12)
        slab(m, [(-.04, -.07), (-.04, .0), (.04, .0), (.04, -.07)], z, .038, low, a, (x, .16), step=.1)
        slab(m, [(-.011, -.15), (-.011, -.06), (.011, -.06), (.011, -.15)], z, .012, "wood_light", a, (x, .16))
        t = math.radians(a)
        for off in (-.017, .017): m.box(x + off - .06 * math.sin(t), .16 + .05, z - .021, .011, .07, .004, "blush" if top == "pink" else "leaf", r=s(0, .0018), seg=2, rot=(0, 0, a)) if fine else m.sheet([(x + off - .0055, .175, z - .0212), (x + off - .0055, .245, z - .0212), (x + off + .0055, .245, z - .0212), (x + off + .0055, .175, z - .0212)], "blush" if top == "pink" else "leaf", facing=(0, 0, -1))
        if fine:
            for i in range(5): m.ball(x - .032 + .016 * i, .155 - .007 * (i % 2), z - .003, .0105, .014, .02, top, seg=12, rings=8)

    m = new("good_detergent")
    m.box(0, .13, 0, .165, .26, .08, "blue", **soft)
    m.picture("detergent", 0, .13, -.0415, .15, .245); m.picture("detergent", 0, .13, .0415, .15, .245, rot=(0, 180, 0))
    m.box(0, .261, 0, .15, .006, .066, "plate_blue", r=0)
    for d, c in ((0, "white"), (.02, "yellow"), (-.02, "red")): m.ball(d * 1.6 - .01, .195 - abs(d) * .5, -.043, .034 if not d else .02, .016, .005, c, seg=s(6, 20), rings=s(2, 6), rot=(0, 0, 14)) if fine or not d else None

    m = new("good_tea")
    m.box(0, .09, 0, .17, .18, .1, "leaf", **soft)
    m.picture("tea", 0, .09, -.0515, .158, .168); m.picture("tea", 0, .09, .0515, .158, .168, rot=(0, 180, 0))
    m.box(0, .1, -.053, .066, .05, .004, "cream", r=s(0, .0018), seg=1)
    for x, a in ((-.012, 32), (.012, -32), (0, 0)): m.ball(x, .1 + .005 * (a == 0), -.056, .008, .018, .003, "leaf_dark", seg=s(4, 12), rings=s(2, 6), rot=(0, 0, a))
    m.box(0, .182, 0, .172, .006, .04, "gold", r=0)

    m = new("good_rice")  # An open sack with its edge rolled down.
    n = s(7, 28)
    m.lathe([(0, 0), (.078, 0), (.088, .05), (.084, .13), (.066, .175)], "sack", seg=n, sz=.82, crease=80)
    m.lathe([(.066, .17), (.084, .182), (.074, .21), (.06, .195)] if not fine else [(.066, .17), (.082, .176), (.086, .19), (.082, .204), (.07, .21), (.06, .195)], "carton_light", seg=n, sz=.82, crease=80)
    m.ball(0, .19, 0, .064, .038, .052, "white", seg=n, rings=s(3, 10))
    for s0_ in (-1, 1) if fine else (): m.ball(.074 * s0_, .014, -.03, .018, .016, .018, "sack", seg=s(4, 12), rings=s(3, 8))
    m.ball(0, .09, -.0685, .04, .036, .007, "leaf", seg=s(8, 24), rings=s(2, 6))
    for k in (-1, 0, 1): m.ball(.011 * k, .09 - .004 * abs(k), -.077, .005, .024, .003, "banana", seg=s(3, 10), rings=s(2, 6), rot=(0, 0, -24 * k))
    if fine:
        for i in range(40):
            a, r = i * 2.4, .0085 * math.sqrt(i)
            m.ball(r * math.sin(a), .19 + .038 * math.sqrt(max(0, 1 - (r / .064) ** 2)), .8 * r * math.cos(a), .0055, .003, .003, "paper", seg=7, rings=4, rot=(0, i * 53, 10))
        m.tube([(.05, .178, -.05), (.056, .16, -.062), (.05, .125, -.07)], .004, "rattan_dark", seg=8)

    m = new("good_mooncake")  # One lies on a box, one leans on it and shows its flower.
    n = s(9, 36)
    wavy = (lambda r: r)
    def cake(x, y, z, r, h, rot=None):
        m.lathe([(0, 0), (r * .93, 0), (r, h * .16), (r, h * .8), (r * .94, h)], "orange_dark", x, y, z, seg=n, rot=rot, crease=70)
    m.box(0, .03, .025, .178, .06, .1, "silk", **soft)
    m.box(0, .061, .025, .12, .004, .06, "gold", r=0)
    if fine:
        cake(0, .062, .03, .062, .05); m.disc("mooncake", 0, .1125, .03, .058, seg=n, crop=(.03, .03, .97, .97))
    cake(0, .08, -.022, .08, .034, rot=(-78, 0, 0))
    m.lathe([(.078, 0), (0, 0)], "white", 0, .0875, -.057, seg=n, rot=(-78, 0, 0), facing=(0, .2, -1),
            picture=("mooncake", lambda c: (.5 + .47 * c.x / .078, .5 + .47 * (c.y - .0875) / .0763)))
    if fine:
        for i, a, b in ring(18): m.ball(.079 * a, .0835 + .077 * b, -.041 - .016 * b * .2, .013, .013, .016, "orange_dark", seg=10, rings=6)

    m = new("good_dried_squid")
    pillow(m, "squid", .176, .262, .05, .004, *s((3, 3), (12, 14)), crop=(.05, .02, .95, 1), seal=.05)
    m.box(0, .262, 0, .15, .02, .012, "red", r=s(0, .004), seg=2)

    m = new("good_peanut")
    pillow(m, "peanut", .17, .225, .1, .004, *bag, seal=.1)
    for y, hh in ((.017, .026), (.216, .026)): m.box(0, y, 0, .172, hh, .012, "jar", r=0)
    m.ball(0, .122, -.05, .045, .034, .008, "red", seg=s(8, 26), rings=s(2, 6))
    m.ball(0, .122, -.058, .024, .013, .003, "banana", seg=s(6, 18), rings=s(2, 6))

    m = new("good_sandal")
    for x, z, a in ((.046, .02, -5), (-.044, -.012, 5)):
        t = math.radians(a)
        side = -1 if x > 0 else 1
        out = [(-.022, 0), (-.034, .02), (-.034, .09), (-.044, .17), (-.038, .232), (-.008, .262), (.024, .25), (.04, .205), (.038, .15), (.031, .09), (.034, .02), (.022, 0)]
        if fine: out = [((1 - k) * p[0] + k * q[0], (1 - k) * p[1] + k * q[1]) for p, q in zip(out, out[1:] + out[:1]) for k in (.25, .75)]
        slab(m, [(side * px, py - .13) for px, py in out][::side], z, .026, "banana", a, (x, .134), step=.06)
        n = s(3, 12)
        band = [[(x + .046 * math.cos(math.pi * i / n) * k - (yy - .13) * math.sin(t), yy, z - .01 - .05 * math.sin(math.pi * i / n) ** .8 * k) for i in range(n + 1)] for yy, k in ((.145, 1), (.225, .94))]
        for i in range(n): m.sheet([band[0][i], band[0][i + 1], band[1][i + 1], band[1][i]], "yellow", both=True)
        for i, j in ((0, 0), (1, 0), (-1, 0), (.5, 1), (-.5, 1)): m.lathe([(.0055, 0), (0, 0)], "gold_dark", x + .017 * i - .055 * math.sin(t), .172 + .024 * j, z - .0605, seg=s(4, 12), rot=(-90, 0, 0), facing=(0, 0, -1)) if fine else None
        if fine:
            for y in (.04, .06, .08): m.box(x - (y - .13) * math.sin(t), y, z - .0165, .04, .007, .005, "gold", r=.002, seg=1, rot=(0, 0, a))

    m = new("good_scarf")  # Folded, with the squares of the scarf from the south.
    for i, (y, w, d) in enumerate(((.036, .178, .15), (.105, .172, .144))):
        m.box(0, y, 0, w, .066, d, "paper", r=s(.012, .03), seg=s(1, 5))
        m.picture("check", 0, y, -d / 2 - .001, w * (.9 if not fine else .8), .052 if not fine else .036, crop=(0, 0, .5, .16 if not fine else .11))
        m.picture("check", 0, y, d / 2 + .001, w * .9, .05, rot=(0, 180, 0), crop=(.5, .3, 1, .46)) if not fine else None
    m.picture("check", 0, .1392, 0, .15, .122, rot=(90, 0, 0), crop=(0, .1, .5, .55))
    if fine:
        for y, w, d in ((.036, .178, .15), (.105, .172, .144)):
            m.lathe([(.0335, -w * .4), (.0335, w * .4)], "white", 0, y, -d / 2 + .031, seg=10, rot=(0, 0, 90), arc=(100, 260), picture=("check", lambda c, y=y, w=w: (.25 + .5 * c.x / w, .3 + 1.2 * (c.y - y))))

    m = new("good_top")
    n = s(9, 32)
    m.lathe([(0, 0), (.011, .034), (.064, .1), (.08, .14), (.068, .178), (.018, .196), (.022, .246), (0, .25)] if not fine else
            [(0, 0), (.007, .004), (.011, .034), (.03, .05), (.074, .118), (.08, .15), (.07, .178), (.03, .194), (.018, .2), (.018, .226), (.024, .232), (.022, .246), (0, .25)],
            lambda c: "steel" if c.y < .032 else ("wood" if c.y < .09 or .12 < c.y < .17 or (not fine and c.y < .195) else ("red" if fine and c.y < .125 else "wood_light")), seg=n, crease=60)
    m.tube([(.03, .008, -.075), (.07, .008, -.05), (.088, .008, -.075), (.05, .008, -.1), (-.02, .008, -.09), (-.075, .008, -.06)][:s(5, 6)], .007, "rattan", seg=s(3, 8))
    if fine:
        for y, r in ((.1, .0635), (.106, .0675), (.112, .071)): m.lathe([(r, y - .001), (r + .0022, y + .001), (r + .001, y + .003)], "wood_dark", seg=32, axis=(0, 0))

    m = new("good_mango")  # Three mangoes in a basket.
    n = s(7, 30)
    m.lathe([(0, 0), (.058, 0), (.084, .062), (.088, .066), (.078, .07), (.05, .05)] if fine else [(.056, 0), (.084, .066), (.05, .05)], "rattan", seg=n, crease=70)
    if fine:
        for i, a, b in ring(15): m.tube([(.059 * a, .004, .059 * b), (.086 * a, .064, .086 * b)], .0035, "rattan_dark", seg=6)
        m.lathe([(.0735, .034), (.077, .036), (.076, .042)], "rattan_dark", seg=30, axis=(0, 0))
    for x, y, z, a, c in ((-.036, .082, -.024, 24, "yellow"), (.04, .084, -.014, -20, "orange"), (0, .112, .022, 8, "yellow")):
        m.ball(x, y, z, .037, .05, .036, c, seg=s(5, 24), rings=s(4, 16), rot=(-18, 0, a))
    for a in s((30,), (-50, 30)):
        t = math.radians(a); tip = (.004 + .07 * math.sin(t), .165 + .035 * math.cos(t), -.004)
        m.sheet([(.004, .155, .02), (tip[0] * .5 - .016 * math.cos(t), (.155 + tip[1]) / 2 + .016 * math.sin(t), .0), tip, (tip[0] * .5 + .016 * math.cos(t), (.155 + tip[1]) / 2 - .016 * math.sin(t), .0)], "leaf", both=True)

    m = new("good_greens")  # A bundle of water spinach, tied with a strip of bamboo.
    n = s(6, 9)
    if fine:
        for i in range(26): a, r = i * 2.4, .0092 * math.sqrt(i); m.tube([(1.1 * r * math.sin(a), .002, r * math.cos(a)), (.75 * r * math.sin(a), .07, .75 * r * math.cos(a)), (1.7 * r * math.sin(a), .16, 1.4 * r * math.cos(a))], .0062, ("leaf_light", "leaf_soft")[i % 2], seg=8)
    else: m.lathe([(0, 0), (.05, .002), (.036, .07), (.062, .15)], "leaf_light", seg=n, crease=60)
    m.lathe([(.04, .062), (.043, .07), (.04, .08)], "straw", seg=s(6, 26), axis=(0, 0))
    m.ball(0, .165, 0, .036, .05, .03, "leaf_dark", seg=s(5, 16), rings=s(3, 9))
    for i in range(s(15, 46)):
        a, up = i * 2.4 + .3, (i % 5) / 4
        r = .02 + .05 * (1 - up) ** .7; long, wide = .085, s(.021, .0165)
        x, y, z = r * math.sin(a), .125 + .055 * up, .8 * r * math.cos(a)
        lean = .75 * (1 - up) + .12; dx, dy, dz = math.sin(a) * math.sin(lean), math.cos(lean), .8 * math.cos(a) * math.sin(lean)
        sx, sz = math.cos(a) * wide, -math.sin(a) * wide
        m.sheet([(x, y, z), (x + dx * long * .35 + sx, y + dy * long * .35, z + dz * long * .35 + sz), (x + dx * long, y + dy * long, z + dz * long), (x + dx * long * .35 - sx, y + dy * long * .35, z + dz * long * .35 - sz)],
                ("leaf", "leaf_dark", "leaf", "leaf_light")[i % 4], both=True)

    m = new("good_canned_fish")  # Two tins, one on the other, with a fish on each.
    n = s(9, 36)
    for y, x, turn in ((0, 0, -8), (.088, .006, -3)):
        m.lathe([(.074, y), (.078, y + .006), (.078, y + .014)], "steel", x, 0, 0, seg=n, axis=(0, 0)) if fine else None
        m.lathe([(.077, y + s(0, .012)), (.077, y + .074)], "red", x, 0, 0, seg=n, axis=(0, 0))
        m.lathe([(.078, y + .072), (.079, y + .084), (.07, y + .086), (0, y + .08)], "steel", x, 0, 0, seg=n)
        t = math.radians(turn); cx, cz = x + .078 * math.sin(t), -.078 * math.cos(t)
        m.ball(cx - .004, y + .042, cz, .034, .017, .008, "white", seg=s(6, 26), rings=s(2, 10), rot=(0, -turn, 0))
        m.sheet([(cx + .022, y + .042, cz - .006), (cx + .046, y + .062, cz + .004), (cx + .04, y + .042, cz + .002), (cx + .046, y + .022, cz + .004)], "white", facing=(0, 0, -1))
        if fine:
            m.ball(cx - .024, y + .046, cz - .006, .0035, .0035, .003, "ink", seg=10, rings=6)
            m.lathe([(.0776, y + .018), (.0776, y + .024)], "gold", x, 0, 0, seg=n, axis=(0, 0)); m.lathe([(.0776, y + .062), (.0776, y + .068)], "gold", x, 0, 0, seg=n, axis=(0, 0))

    m = new("good_phone_card")  # A card with a chip, on a piece of board with a hole to hang it.
    for x, z, a in s(((0, 0, 0),), ((.02, .02, -9), (-.012, -.008, 5))):
        t = math.radians(a); at = lambda u, v: (x + u * math.cos(t) - v * math.sin(t), .125 + u * math.sin(t) + v * math.cos(t))
        def part(u, v, w, h, zz, deep, c, r=0): m.box(*at(u, v), z + zz, w, h, deep, c, r=r, seg=s(1, 3), rot=(0, 0, a))
        part(0, 0, .165, .24, 0, .014, "blue", s(0, .006)); part(0, .098, .05, .014, -.0085, .004, "white", 0)
        part(0, -.028, .14, .15, -.009, .008, "white", s(0, .004)); part(0, .005, .124, .07, -.0145, .004, "yellow", s(0, .002))
        part(-.03, .005, .04, .036, -.018, .004, "gold_dark", s(0, .004)); part(.03, .015, .034, .008, -.0175, .003, "red"); part(.03, -.002, .034, .008, -.0175, .003, "red")
        part(0, -.055, .11, .016, -.0145, .003, "steel"); part(0, -.082, .08, .01, -.0145, .003, "steel_dark")
        if fine:
            for u in (-.042, -.03, -.018): part(u, .005, .002, .036, -.0205, .001, "gold")
            for v in (-.004, .012): part(-.03, v, .04, .002, -.0205, .001, "gold")


def old_goods(model, fine=False):
    """Six goods in what they came in long ago: design/gdd/shop-level.md, "Thùng cũ của ngoại". They stand where the new
    ones stand, so they are no wider and no higher."""
    new = (lambda name: model("icon_" + name)) if fine else model
    s = (lambda few, many: many) if fine else (lambda few, many: few)

    m = new("good_noodle_old")  # Brown paper and a red string.
    m.box(0, .1, 0, .165, .2, .085, "carton_light", r=.008, seg=s(1, 3))
    for side in (-1, 1): m.box(0, .1, .0435 * side, .12, .085, .003, "red", r=0); m.box(0, .1, .0455 * side, .1, .06, .002, "gold", r=0)
    m.box(0, .1, 0, .012, .206, .094, "red", r=0); m.box(0, .165, 0, .172, .01, .094, "red", r=0)
    for d in (-1, 1): m.ball(.022 * d, .212, 0, .024, .013, .01, "red", seg=s(5, 14), rings=s(3, 8), rot=(0, 0, 24 * d))

    m = new("good_soda_old")  # A glass bottle with a crown cap.
    n = s(8, 28)
    m.lathe([(0, 0), (.05, 0), (.055, .014), (.055, .135), (.042, .178), (.021, .215), (.02, .258)], "brick", seg=n, crease=70)
    m.lathe([(.0565, .045), (.0565, .115)], "cream", seg=n, axis=(0, 0)); m.lathe([(.0575, .065), (.0575, .095)], "green_shutter", seg=n, axis=(0, 0))
    m.lathe([(.028, .25), (.025, .272), (0, .275)], "gold", seg=n)

    m = new("good_snack_old")  # A cone of newspaper full of puffs.
    m.lathe([(.012, 0), (.075, .19), (.08, .205)], stripes_of("paper", "cream_dark"), seg=s(8, 24), crease=80)
    m.lathe([(0, 0), (.012, 0)], "paper", seg=s(8, 24)); m.lathe([(.075, .19), (0, .196)], "banana", seg=s(8, 24))
    for i in range(s(7, 16)): a = i * 2.4; r = .05 * min(1, i / 5) ** .5; m.ball(r * math.sin(a), .212 + .022 * (1 - r / .05), r * math.cos(a), .027, .02, .024, ("banana", "orange", "yellow")[i % 3], seg=s(4, 12), rings=s(3, 7), rot=(0, 40 * i, 20))

    m = new("good_candy_old")  # The square glass jar of every old shop.
    m.box(0, .078, 0, .145, .155, .145, "jar", r=s(0, .012), seg=3)
    for i in range(s(8, 28)):
        side, k = i % 4, i // 4; a = math.radians(90 * side); u = (-.036, .036, 0, -.05, .05, -.02, .03)[k % 7]; y = .03 + s(.055, .018) * k
        m.box(.0735 * math.sin(a) + u * math.cos(a), y, .0735 * math.cos(a) - u * math.sin(a), .042, .02, .006, ("red", "yellow", "leaf", "pink", "blue")[(i + k) % 5], r=0, rot=(0, 90 * side, 24 * (1 if k % 2 else -1)))
    m.box(0, .167, 0, .155, .026, .155, "red", r=s(0, .006), seg=1); m.ball(0, .19, 0, .026, .02, .026, "yellow", seg=s(6, 14), rings=s(3, 8))

    m = new("good_coffee_old")  # A drip filter of tin on a glass with milk at the bottom.
    n = s(8, 30)
    m.lathe([(0, 0), (.05, 0), (.055, .034)], "cream", seg=n); m.lathe([(.055, .034), (.062, .11)], "coffee", seg=n); m.lathe([(.062, .11), (.064, .132)], "jar", seg=n)
    m.lathe([(.05, .132), (.078, .134), (.078, .143), (.05, .145), (.05, .21), (.054, .214), (.0, .222)], "steel", seg=n, crease=40)
    m.ball(0, .228, 0, .012, .012, .012, "steel_dark", seg=s(5, 12), rings=s(3, 6))

    m = new("good_fish_sauce_old")  # The clay jar that came by boat.
    n = s(8, 30)
    m.lathe([(0, 0), (.05, 0), (.076, .045), (.082, .1), (.066, .155), (.036, .18)], "pot_clay", seg=n, crease=80)
    m.lathe([(.05, .172), (.052, .186), (.036, .205), (0, .208)], "paper", seg=n, crease=60); m.lathe([(.048, .176), (.053, .182), (.048, .188)], "red", seg=n) if fine else None
    for side in (-1, 1)[:s(1, 2)]: m.box(0, .096, .081 * side, .058, .058, .006, "red", r=0, rot=(0, 0, 45)); m.box(0, .096, .085 * side, .036, .036, .003, "gold", r=0, rot=(0, 0, 45))


def stripes_of(a, b, count=8):
    return lambda c: a if int(math.degrees(math.atan2(c.x, c.z)) // (360 / count)) % 2 else b
