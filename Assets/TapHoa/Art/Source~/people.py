"""The people of the alley: the shopkeeper, ten kinds of customers, four regulars, and whoever rides past. The pictures to
follow are design/art/concept/05-nhan-vat.png and 06-nguoi-trong-hem.png.

Somebody who walks is a body, two arms, one leg that serves both sides, and a head. Each head comes with three faces:
eyes open, a blink, and a glad one. The view swaps the mesh, so a face costs no extra draw. "white_plain" is the cloth of
a customer: each shirt has its own palette with another colour in that square."""
import math

# In the order of the art bible, "Màu áo khách thường".
SHIRTS = ("C9D977", "9FD173", "73CED1", "8D8DEB", "E68AE3")
CLOTH = "white_plain"

HEAD = .215   # The middle of the head over the neck.
HIP = .36     # The origin of a leg, over the floor.
MOODS = (("", "open"), ("_blink", "blink"), ("_happy", "happy"))
SKULL = (.262, .24, .238)


# ---------------------------------------------------------------- head
def on_skull(cy, cz, x, y):
    """How far to the front the skin is, at x and at y over the middle of the head."""
    a, b, c = SKULL
    return cz + c * math.sqrt(max(0, 1 - (x / a) ** 2 - (y / b) ** 2)) * (1 + .05 * max(0, -y / b))


def around(cy, cz, turn, up, k=1.0):
    """A point over the hair. turn: 0 is the front, 90 the side at +x. up: 90 is the top."""
    t, u = math.radians(turn), math.radians(up)
    a, b, c = SKULL
    return (a * k * math.cos(u) * math.sin(t), cy + b * k * math.sin(u), cz + c * k * math.cos(u) * math.cos(t))


def dot(m, x, y, z, rx, ry, colour, turn=0, up=0, seg=8):
    """A round spot that looks to the front, or to `turn` around the body. up: how far it looks up."""
    t = math.radians(turn)
    m.lathe([(rx, 0), (0, .12 * rx)], colour, x, y, z, seg=seg, sz=ry / rx, rot=(90 - up, turn, 0), facing=(math.sin(t), .1, math.cos(t)), crease=80)


def skull(m, cy, cz=0, ears=True, skin="skin"):
    def shape(v):
        full = 1 + .08 * max(0, -v.y) * (1 - abs(v.y)) * 2
        return (v.x * full, v.y, v.z * full)
    m.ball(0, cy, cz, *SKULL, skin, seg=14, rings=8, shape=shape)
    if ears:
        for s in (-1, 1): m.ball(.262 * s, cy - .035, cz - .01, .034, .048, .03, skin, seg=5, rings=3)


def face(m, cy, cz=0, mood="open", brow="hair", old=False, smile="small", glasses=None, moustache=None, lashes=False, brow_up=.0):
    """old: eyes that are always two glad lines. smile: small or wide."""
    y = cy - .03
    m.ghost = True  # It throws no shade on the skin around it.
    glad = mood == "happy" or old
    for s in (-1, 1):
        x = .093 * s
        z = on_skull(cy, cz, x, y - cy)
        turn = (0, 21 * s, 0)
        if mood == "open" and not old:
            m.ball(x, y, z - .002, .037, .05, .016, "ink", seg=8, rings=4, rot=turn)
            dot(m, x, y - .012, z + .014, .025, .032, "coffee", 21 * s)
            dot(m, x - .011, y + .02, z + .018, .0125, .0145, "white_plain", 21 * s, seg=6)
            if lashes: m.tube([(x + .03 * s, y + .035, z - .006), (x + .05 * s, y + .047, z - .02)], [.009, .003], "ink", seg=4)
        else:  # A line: up in the middle when glad, down when the lids are closed.
            k = .02 if glad else -.012
            points = [(x + d, y - .006 + k * (1 - (d / .038) ** 2), on_skull(cy, cz, x + d, y - cy) + .004) for d in (-.038, -.02, 0, .02, .038)]
            m.tube(points, [.005, .0085, .0095, .0085, .005], "ink", seg=3)
        # Brows.
        up = y + .078 + brow_up + (.008 if mood == "happy" else 0)
        points = [(x + d * s, up + h, on_skull(cy, cz, x + d * s, up - cy) + .004) for d, h in ((-.034, -.004), (0, .008), (.036, -.004))]
        m.tube(points, [.007, .0115, .006], brow, seg=3)
        dot(m, .15 * s, y - .062, on_skull(cy, cz, .15 * s, y - .062 - cy) + .008, .038, .025, "blush", 36 * s, -10)
    m.ball(0, y - .035, on_skull(cy, cz, 0, y - .035 - cy) + .004, .022, .017, .018, "skin_dark", seg=6, rings=3)
    if moustache:
        for s in (-1, 1): m.limb((.014 * s, y - .066, on_skull(cy, cz, 0, y - .066 - cy) + .008), (.066 * s, y - .082, on_skull(cy, cz, .066, y - .08 - cy) + .004), .021, .012, moustache, seg=6)
    low = y - .082 - (.018 if moustache else 0)
    if (smile == "wide" and mood != "blink") or mood == "happy":  # An open mouth, with the upper teeth.
        w, h = (.05, .05) if smile == "wide" else (.038, .036)
        def at(px, py, out): return (px, py, on_skull(cy, cz, px, py - cy) + out)
        rim = [at(w * math.cos(a), low + .006 + h * math.sin(a), .004) for a in (math.radians(180 + 30 * i) for i in range(7))]
        middle = at(0, low - .012, .006)
        for a, b in zip(rim, rim[1:]): m.sheet([a, b, middle], "brick", facing=(0, 0, 1))
        m.sheet([rim[-1], rim[0], middle], "brick", facing=(0, 0, 1))
        m.sheet([at(-w * .84, low + .006, .008), at(w * .84, low + .006, .008), at(w * .66, low - .009, .009), at(-w * .66, low - .009, .009)], "white", facing=(0, 0, 1))
    else:
        points = [(d, low + (d / .034) ** 2 * .012 - .006, on_skull(cy, cz, d, low - cy) + .004) for d in (-.034, -.015, .015, .034)]
        m.tube(points, [.004, .007, .007, .004], "brick", seg=3)
    if glasses:
        for s in (-1, 1):
            x, z = .095 * s, on_skull(cy, cz, .095, y - cy) + .02
            ring = [(x + .06 * math.cos(a), y + .055 * math.sin(a), z - .3 * abs(x + .06 * math.cos(a)) + .3 * .095) for a in (math.radians(45 * i) for i in range(9))]
            m.tube(ring, .0085, glasses, seg=3)
            m.tube([(x + .058 * s, y + .006, z - .02), (.262 * s, y + .012, cz)], .008, glasses, seg=3)
        m.tube([(-.036, y + .008, z + .015), (.036, y + .008, z + .015)], .008, glasses, seg=3)
    m.ghost = False


def cap(m, cy, cz=0, front=26, side=-16, back=-52, colour="hair", part=0, k=1.075, seg=16, rings=8):
    """The hair close to the head. front, side, back: how low it comes, as `up` of around(). Points under the edge go in
    under the skin."""
    def shape(v):
        turn = abs(math.degrees(math.atan2(v.x, v.z)))
        up = math.degrees(math.asin(max(-1, min(1, v.y))))
        t = max(0, min(1, (turn - 52) / 22)); u = max(0, min(1, (turn - 100) / 30))
        edge = front + (side - front) * t + (back - side) * u + part * math.sin(math.radians(2 * turn)) * (1 if v.x > 0 else -1)
        q = k if up > edge else .86
        return (v.x * q, v.y * q, v.z * q)
    m.ball(0, cy, cz - .006, *SKULL, colour, seg=seg, rings=rings, shape=shape)


def lock(m, cy, cz, way, r, colour="hair", seg=4, k=1.06):
    """One strand over the head, thick in the middle and pointed at its end. way: (turn, up) of its points."""
    pts = [around(cy, cz, t, u, k) for t, u in way]
    n = len(pts)
    m.tube(pts, [r * (.55 + .45 * math.sin(math.pi * min(1, .25 + .75 * i / (n - 1)))) if i < n - 1 else r * .16 for i in range(n)], colour, seg=seg)


def fringe(m, cy, cz, ways, r=.05, colour="hair"):
    for way in ways: lock(m, cy, cz, way, r, colour)


def hair(m, style, cy=HEAD, cz=0, colour="hair"):
    if style == "under":  # What shows under a cap or a helmet.
        cap(m, cy, cz, front=14, side=-14, back=-40, colour=colour, k=1.03, seg=14, rings=8)
        return
    if style == "bun":  # The shopkeeper: a bun on top, and nobody else has one there.
        cap(m, cy, cz, front=33, side=-18, back=-46, colour=colour)
        fringe(m, cy, cz, [((12, 78), (-14, 56), (-36, 34), (-52, 14)), ((4, 78), (-28, 60), (-56, 32), (-70, 4)),
                           ((20, 78), (28, 56), (42, 34), (54, 14)), ((26, 78), (48, 56), (62, 30), (72, 2))], .052, colour)
        for s in (-1, 1): lock(m, cy, cz, ((74 * s, 14), (78 * s, -14), (74 * s, -38), (66 * s, -52)), .026, colour)
        m.ball(0, cy + .3, cz - .06, .138, .115, .132, colour, seg=10, rings=6)
        for a in (20, 140, 260):  # The bun is wound.
            t = math.radians(a)
            m.tube([(.09 * math.sin(t + d), cy + .3 + h, cz - .06 + .09 * math.cos(t + d)) for d, h in ((0, .085), (.8, .06), (1.6, .01))], [.02, .04, .024], colour, seg=5)
        m.lathe([(.078, 0), (.094, .016), (.078, .032)], "orange", 0, cy + .212, cz - .05, seg=10, rot=(-12, 0, 0))
    elif style in ("short", "boy"):
        cap(m, cy, cz, front=36, side=0, back=-34, colour=colour)
        ways = [((-8, 86), (-10, 64), (-22, 44), (-38, 26)), ((0, 86), (4, 62), (0, 40), (-12, 24)), ((14, 84), (26, 62), (26, 42), (16, 24)), ((30, 82), (48, 58), (50, 38), (42, 20))]
        fringe(m, cy, cz, ways, .055 if style == "short" else .062, colour)
        for t in (70, -70, 118, -118, 180): lock(m, cy, cz, ((t, 74), (t, 46), (t, 12), (t * 1.02, -10 if abs(t) < 100 else -34)), .05, colour)
        m.tube([around(cy, cz, 160, 84, 1.04), around(cy, cz, 150, 86, 1.2), around(cy, cz, 60, 84, 1.26)], [.03, .024, .005], colour, seg=4)
    elif style == "neat":  # Combed to one side.
        cap(m, cy, cz, front=38, side=0, back=-34, colour=colour, k=1.06)
        fringe(m, cy, cz, [((40, 62), (14, 58), (-20, 46), (-56, 28)), ((40, 76), (6, 74), (-36, 60), (-74, 36)), ((44, 52), (52, 40), (62, 24), (70, 8))], .055, colour)
    elif style == "long":
        cap(m, cy, cz, front=34, side=-40, back=-60, colour=colour)
        fringe(m, cy, cz, [((24, 80), (2, 60), (-26, 40), (-54, 14)), ((26, 80), (-10, 68), (-50, 42), (-72, 6)), ((30, 80), (44, 56), (58, 32), (70, 2))], .055, colour)
        def drop(v): return (v.x * (1 + .14 * max(0, -v.y)), v.y, v.z)
        m.ball(0, cy - .1, cz - .12, .27, .25, .16, colour, seg=12, rings=7, shape=drop)
        for s in (-1, 1):
            m.tube([around(cy, cz, 78 * s, 18, 1.04), (.275 * s, cy - .1, cz + .04), (.27 * s, cy - .24, cz + .055), (.215 * s, cy - .32, cz + .07)], [.05, .066, .062, .012], colour, seg=6)
            m.tube([(.24 * s, cy - .1, cz - .1), (.25 * s, cy - .27, cz - .1), (.2 * s, cy - .36, cz - .06)], [.06, .07, .012], colour, seg=6)
        for x in (-.09, .09): m.tube([(x, cy - .1, cz - .235), (x * 1.2, cy - .28, cz - .22), (x * 1.5, cy - .37, cz - .17)], [.06, .07, .012], colour, seg=6)
    elif style == "tail":
        cap(m, cy, cz, front=34, side=-12, back=-42, colour=colour)
        fringe(m, cy, cz, [((0, 80), (-16, 58), (-36, 38), (-58, 12)), ((4, 80), (14, 58), (34, 38), (58, 12)), ((0, 80), (-2, 60), (-8, 42), (-18, 26))], .05, colour)
        m.lathe([(.05, 0), (.06, .014), (.05, .028)], "red", 0, cy + .1, cz - .262, seg=8, rot=(-70, 0, 0))
        m.tube([(0, cy + .1, cz - .25), (0, cy + .1, cz - .33), (0, cy - .02, cz - .39), (0, cy - .18, cz - .37), (.02, cy - .3, cz - .31)], [.045, .07, .082, .062, .01], colour, seg=8)
    elif style == "waist":  # Down the back, half of it tied: the girl in the long dress.
        cap(m, cy, cz, front=34, side=-30, back=-56, colour=colour)
        fringe(m, cy, cz, [((2, 80), (-14, 58), (-38, 38), (-66, 8)), ((2, 80), (16, 58), (40, 38), (66, 8))], .052, colour)
        for s in (-1, 1): m.tube([around(cy, cz, 80 * s, 10, 1.02), (.262 * s, cy - .14, cz + .02), (.2 * s, cy - .3, cz + .05)], [.042, .04, .01], colour, seg=5)
        m.tube([(0, cy + .05, cz - .2), (0, cy - .15, cz - .26), (0, cy - .4, cz - .25), (0, cy - .56, cz - .22)], [.16, .2, .165, .05], colour, seg=10)
        m.box(0, cy + .06, cz - .275, .14, .05, .03, "white", r=.012, seg=1, rot=(12, 0, 0))
    elif style == "pigtails":
        cap(m, cy, cz, front=30, side=-6, back=-46, colour=colour)
        fringe(m, cy, cz, [((-10, 80), (-14, 58), (-20, 36), (-24, 14)), ((0, 80), (2, 58), (2, 36), (0, 12)), ((12, 80), (18, 58), (24, 36), (26, 14)), ((-30, 80), (-38, 56), (-46, 34), (-50, 10)), ((30, 80), (40, 56), (48, 34), (52, 10))], .052, colour)
        for s in (-1, 1):
            m.ball(.262 * s, cy + .115, cz - .03, .036, .036, .036, "red", seg=7, rings=4)
            m.tube([(.27 * s, cy + .118, cz - .03), (.335 * s, cy + .145, cz - .03), (.385 * s, cy + .075, cz - .025), (.39 * s, cy - .03, cz - .01), (.425 * s, cy - .1, cz)], [.03, .062, .076, .05, .008], colour, seg=7)
    elif style == "curlers":
        cap(m, cy, cz, front=30, side=-4, back=-44, colour=colour)
        for up, turns in ((74, (-60, 60, 180)), (42, (-72, -24, 24, 72, 122, 180, -122)), (8, (105, 150, -150, -105))):
            for i, t in enumerate(turns):
                p = around(cy, cz, t, up, 1.13)
                m.lathe([(0, -.066), (.05, -.06), (.05, .06), (0, .066)], ("pink", "teal_soft")[(i + up // 10) % 2], *p, seg=7, rot=(0, t, 90), crease=80)
    elif style == "grey_sides":  # Bald on top.
        for s in (-1, 1):
            m.ball(.225 * s, cy + .02, cz - .06, .07, .1, .12, colour, seg=8, rings=5)
            m.ball(.15 * s, cy - .02, cz - .185, .12, .1, .075, colour, seg=8, rings=5)
            lock(m, cy, cz, ((40 * s, 84), (74 * s, 66), (92 * s, 40), (96 * s, 22)), .02, colour, seg=4)
    elif style == "low_bun":
        cap(m, cy, cz, front=34, side=-10, back=-46, colour=colour)
        fringe(m, cy, cz, [((0, 74), (-24, 56), (-50, 32), (-74, 2)), ((0, 74), (24, 56), (50, 32), (74, 2))], .058, colour)
        m.ball(0, cy - .06, cz - .285, .105, .095, .08, colour, seg=9, rings=6)
        m.lathe([(.05, 0), (.062, .012), (.05, .024)], "wood_dark", 0, cy - .05, cz - .225, seg=8, rot=(-80, 0, 0))


def thief(model):
    """The clumsy thief: a noodle carton over the head, a striped shirt, a sack. design/gdd/thief.md."""
    name = "char_thief"
    for side, s in (("left", -1), ("right", 1)): arm(model("%s_arm_%s" % (name, side)), "ink", s, cloth=.17, cuff="white_plain")
    leg(model(name + "_leg"), "navy", "sandal", end=-.15, wide=.02)
    for end, mood in MOODS:
        m = model(name + "_head" + end)
        # The carton, a little askew, with two holes for the eyes.
        m.box(0, HEAD + .02, 0, .62, .52, .54, "carton", r=.02, seg=1, rot=(0, 0, -4))
        m.box(.0, HEAD + .02, .272, .63, .13, .012, "red", r=0, rot=(0, 0, -4)); m.text("MÌ TÔM", 0, HEAD + .012, .281, .13, "yellow", rot=(0, 180, 4))
        for s in (-1, 1):
            y = HEAD + .165 - .02 * s
            m.ball(.12 * s, y, .268, .083, .072, .016, "ink", seg=10, rings=4)
            if mood == "open": m.ball(.12 * s, y, .28, .056, .056, .012, "white_plain", seg=8, rings=3); m.ball(.12 * s + .016, y - .008, .29, .028, .032, .01, "ink", seg=7, rings=3)
            elif mood == "happy": m.tube([(.12 * s - .045, y - .014, .285), (.12 * s, y + .022, .29), (.12 * s + .045, y - .014, .285)], .011, "white_plain", seg=4)
            else: m.tube([(.12 * s - .045, y, .285), (.12 * s + .045, y, .285)], .01, "white_plain", seg=4)
        # The lid stands open, with tape and one noodle that nobody saw.
        m.box(-.17, HEAD + .33, -.02, .27, .014, .5, "carton_light", r=0, rot=(0, 0, 38)); m.box(.2, HEAD + .29, -.02, .27, .014, .5, "carton_light", r=0, rot=(0, 0, -24))
        m.box(0, HEAD + .02, -.272, .1, .5, .01, "yellow", r=0, rot=(0, 0, -4))
        m.tube([(.24, HEAD + .3, .2), (.33, HEAD + .27, .26), (.29, HEAD + .19, .3), (.35, HEAD + .1, .3)], .013, "yellow", seg=4)
    m = model(name); hips(m, "navy")
    torso(m, lambda c: "ink" if int(c.y * 15) % 2 else "white_plain", [(.215, .37), (.236, .4), (.232, .467), (.226, .533), (.212, .6), (.196, .667), (.178, .733), (.15, .8), (.115, .867), (.08, .91), (0, .925)])
    m = model("prop_loot_sack")  # A rice sack with a patch, tied with string. The origin is its middle.
    def lumpy(v): return (v.x * (1 + .08 * math.sin(11 * v.y + 3)), v.y, v.z * (1 + .09 * math.sin(9 * v.x + 1)))
    m.ball(0, 0, 0, .2, .22, .17, "sack", seg=11, rings=7, shape=lumpy); m.lathe([(.05, .19), (.04, .225), (.085, .29), (.04, .28), (0, .24)], "sack", seg=9, crease=80); m.lathe([(.052, .2), (.058, .212), (.05, .224)], "red", seg=8)
    m.box(-.06, -.03, -.166, .1, .1, .012, "blue", r=.004, seg=1, rot=(4, -14, 8))


def heads(model, name, style, colour="hair", hat=None, moods=MOODS, **looks):
    """One mesh for each mood."""
    for end, mood in moods:
        m = model(name + end)
        skull(m, HEAD)
        face(m, HEAD, mood=mood, brow=looks.get("brow", colour), **{k: v for k, v in looks.items() if k != "brow"})
        if style: hair(m, style, colour=colour)
        if hat: hat(m)


# ---------------------------------------------------------------- hats
def palm_hat(m, y, z, r=.4, seg=18):
    """A conical hat of palm leaves."""
    m.ghost = True  # A face under it stays bright enough to be read.
    m.lathe([(r - .012, -.012), (r + .008, 0), (r * .68, .115), (r * .34, .225), (.03, .315), (0, .322)], "straw", 0, y, z, seg=seg, crease=60)
    m.lathe([(0, .22), (r * .47, .14), (r - .01, -.01)], "straw_dark", 0, y, z, seg=seg, crease=60)
    for a in (.86, .66, .46, .26): m.lathe([(r * a + .01, .325 * (1 - a) - .012), (r * a + .005, .325 * (1 - a) + .01)], "straw_dark", 0, y, z, seg=seg)
    for s in (-1, 1): m.tube([(r * .56 * s, y + .06, z), (.255 * s, y - .19, z + .03), (.12 * s, y - .33, z + .15), (0, y - .36, z + .175)], .009, "plum_soft", seg=3)
    m.ghost = False


def helmet(m, cy, cz, colour, band, visor=False):
    def dome(v):
        k = 1.15 if v.y > (-.02 if v.z > .3 else -.62) else .84
        return (v.x * k, v.y * k, v.z * k)
    m.ball(0, cy + .015, cz - .012, *SKULL, colour, seg=16, rings=9, shape=dome)
    m.tube([around(cy + .015, cz - .012, 0, u, 1.16) for u in (8, 40, 75)] + [around(cy + .015, cz - .012, 180, u, 1.16) for u in (75, 40, 5, -25)], .022, band, seg=4)
    for s in (-1, 1):
        m.tube([(.285 * s, cy - .02, cz), (.26 * s, cy - .13, cz + .03), (.12 * s, cy - .235, cz + .1), (0, cy - .25, cz + .12)], .012, "ink", seg=4)
        m.ball(.3 * s, cy + .03, cz + .02, .02, .035, .035, band, seg=6, rings=3)
    if visor: m.lathe([(.315, .0), (.325, .05), (.3, .1)], "visor", 0, cy + .085, cz - .0, seg=8, arc=(-60, 60), crease=80, both=True)
    else: m.lathe([(.29, 0), (.37, -.02), (.372, -.008), (.29, .022)], "visor", 0, cy + .045, cz - .02, seg=8, arc=(-48, 48), crease=60, both=True)


def peaked_cap(m, cy, cz, colour, peak, back=False):
    """back: the peak is at the back of the head."""
    m.lathe([(.274, .05), (.285, .07), (.276, .15), (.215, .225), (.11, .262), (0, .27)], colour, 0, cy, cz - .012, seg=16, sz=.93, crease=80)
    m.ball(0, cy + .27, cz - .012, .02, .012, .02, peak, seg=6, rings=3)
    s = -1 if back else 1
    m.ball(0, cy + .08, cz + .265 * s, .17, .02, .13, peak, seg=10, rings=4, rot=(-2 * s, 0, 0))


# ---------------------------------------------------------------- body
TORSO = [(.2, .33), (.236, .35), (.24, .43), (.222, .58), (.19, .73), (.135, .85), (.075, .92), (0, .925)]


def torso(m, colour, profile=TORSO, seg=14, sz=.84, **k):
    m.lathe(profile, colour, seg=seg, sz=sz, crease=80, **k)


def hips(m, colour):
    m.lathe([(0, .265), (.13, .275), (.205, .32), (.222, .4)], colour, seg=12, sz=.84)


def collar(m, colour, open_front=True):
    m.lathe([(.108, .865), (.128, .9), (.1, .925)], colour, seg=10, sz=.92, arc=(40, 320) if open_front else None)
    if open_front:
        for s in (-1, 1): m.tube([(.112 * s, .905, .03), (.088 * s, .885, .115), (.03 * s, .805, front(.805, .012))], [.026, .034, .012], colour, seg=5)


def front(y, out=.0, profile=TORSO, sz=.84):
    """How far to the front the belly is at this height."""
    for (r0, y0), (r1, y1) in zip(profile, profile[1:]):
        if y0 <= y <= y1: return sz * (r0 + (r1 - r0) * (y - y0) / max(1e-6, y1 - y0)) + out
    return out


def buttons(m, colour, ys=(.42, .53, .64, .75), x=0):
    for y in ys: dot(m, x, y, front(y, .006), .015, .015, colour, up=12, seg=6)


def flowers(m, petal, heart, k=1.0, rows=((.42, 0), (.55, 30), (.68, 5), (.79, 40)), count=6):
    """Flowers on the cloth."""
    for y, start in rows:
        for i in range(count):
            a = start + 360 / count * i
            t, r = math.radians(a), front(y, 0, sz=1)
            x, z = (r + .008) * math.sin(t), .84 * (r + .008) * math.cos(t)
            dot(m, x, y, z, .034 * k, .034 * k, petal, a, 12, 6)
            dot(m, x * 1.025, y, z * 1.025, .013 * k, .013 * k, heart, a, 12, 5)


def stripes(a, b, count=14):
    """Stripes from top to bottom: a colour for each face around the body."""
    return lambda c: a if int(math.degrees(math.atan2(c.x, c.z)) % 360 // (360 / count)) % 2 else b


def skin_tube(m, a, b, ra, rb, skin="skin"):
    """Both ends are inside something and dark, so the bar needs rings between them to get its own colour back."""
    m.tube([tuple(p + (q - p) * k for p, q in zip(a, b)) for k in (0, .3, .55, .8, 1)], [ra + (rb - ra) * k for k in (0, .3, .55, .8, 1)], skin, seg=7)


def leg(m, cloth, shoe, end=-.29, skin="skin", wide=.0, socks=None):
    """Origin at the hip. It serves both sides, so it has no left or right. end: how low the cloth comes."""
    if end < -.25:
        m.lathe([(.082 + wide, end), (.092 + wide, end + .02), (.095 + wide * .6, -.15), (.108, -.01), (.06, .03)], cloth, seg=8)
    else:
        if cloth: m.lathe([(0, end + .012), (.1 + wide, end), (.106 + wide, end + .015), (.112, -.01), (.06, .03)], cloth, seg=8)
        skin_tube(m, (0, min(end, -.03) + .03, 0), (0, -.3, 0), .068, .052, skin)
        if socks: m.lathe([(.058, -.3), (.062, -.235), (.052, -.225)], socks, seg=8)
    y = -HIP
    if shoe == "sandal":
        m.ball(0, y + .042, .03, .062, .042, .1, skin, seg=7, rings=4)
        m.box(0, y + .012, .03, .145, .024, .225, "wood_dark", r=0)
        for s in (-1, 1): m.tube([(0, y + .062, .105), (.05 * s, y + .06, .03), (.066 * s, y + .025, .0)], .014, "leather", seg=3)
    elif shoe == "slipper":
        m.ball(0, y + .042, .03, .062, .042, .1, skin, seg=7, rings=4)
        m.box(0, y + .012, .03, .145, .024, .225, "sandal", r=0)
        m.lathe([(.068, -.03), (.071, .03)], "sandal", 0, y + .012, .055, seg=6, arc=(-90, 90), rot=(90, 0, 0), both=True)
    elif shoe == "heel":
        m.ball(0, y + .038, .04, .056, .034, .1, "ink", seg=8, rings=4, rot=(10, 0, 0))
        m.lathe([(.016, 0), (.03, .05)], "ink", 0, y, -.045, seg=6)
    else:  # Shoes, with a sole.
        m.ball(0, y + .055, .03, .076, .057, .112, shoe, seg=8, rings=4)
        m.lathe([(.078, 0), (.083, .018), (.074, .032)], "white" if shoe != "ink" else "steel_dark", 0, y, .032, seg=8, sz=1.4)
        if shoe not in ("ink", "coffee"):
            m.box(0, y + .1, .075, .07, .012, .05, "white", r=0, rot=(24, 0, 0))


def arm(m, sleeve, side, cloth=.13, length=.36, top=0.0, out=.03, cuff=None, skin="skin", watch=False):
    """Origin at the shoulder, hangs down. cloth: how far the sleeve goes."""
    s = side
    hand = (out * 1.05 * s, top - length + .012, .014)
    if cloth < length - .12: skin_tube(m, (out * .4 * s, top - .02, 0), (out * s, top - length + .04, .008), .05, .044, skin)
    if sleeve:
        end = min(cloth, length - .09)
        m.lathe([(.05, -end), (.068, -end - .004), (.072, -.05), (.056, .005), (0, .03)], sleeve, out * .35 * s, top, 0, seg=8, rot=(0, 0, 5 * s), crease=80)
        if cuff: m.lathe([(.068, -end - .006), (.079, -end + .004), (.075, -end + .022)], cuff, out * .35 * s, top, 0, seg=8, rot=(0, 0, 5 * s))
    m.ball(*hand, .055, .06, .056, skin, seg=7, rings=4)
    m.ball(hand[0] - .036 * s, hand[1] + .02, hand[2] + .038, .021, .03, .021, skin, seg=4, rings=3)
    if watch: m.lathe([(.049, 0), (.054, .012), (.049, .024)], "ink", out * .95 * s, top - length + .065, .008, seg=7)


def bag_strap(m, colour, side=1, r=.017):
    """Over one shoulder and down to the other hip."""
    s = side
    m.tube([(.2 * s, .4, .12), (.09 * s, .6, .205), (-.06 * s, .76, .165), (-.13 * s, .86, .05), (-.12 * s, .84, -.08), (.02 * s, .66, -.195), (.2 * s, .42, -.13)], r, colour, seg=4)


# ---------------------------------------------------------------- those who walk
def someone(model, name, sleeve, legs, head, **sleeves):
    """Makes the arms, the leg and the heads, and gives back the body to dress."""
    for side, s in (("left", -1), ("right", 1)): arm(model("%s_arm_%s" % (name, side)), sleeve, s, **sleeves)
    leg(model(name + "_leg"), *legs[:2], **(legs[2] if len(legs) > 2 else {}))
    heads(model, name + "_head", **head)
    return model(name)


def shopkeeper(model):
    m = someone(model, "char_shopkeeper", "shirt", ("pants", "sandal"), dict(style="bun", smile="wide", lashes=True), cloth=.17, length=.37, out=.055, cuff="cream_dark")
    hips(m, "pants")
    torso(m, "shirt")
    # The apron goes all the way around, for the camera often sees the back.
    m.lathe([(.262, .25), (.274, .262), (.268, .4), (.242, .55), (.226, .6), (.205, .605)], "orange", seg=16, sz=.88, crease=80)
    m.lathe([(.269, .262), (.281, .268), (.277, .295), (.268, .3)], "orange_dark", seg=16, sz=.88)
    m.lathe([(.243, .56), (.251, .582), (.24, .606)], "orange_dark", seg=16, sz=.88)
    m.lathe([(.228, .59), (.208, .7), (.178, .8), (.15, .803)], "orange", seg=8, sz=.94, arc=(-50, 50), crease=80)
    m.box(0, .435, .238, .2, .11, .022, "orange", r=.012, rot=(-8, 0, 0))
    m.box(0, .488, .234, .2, .02, .028, "orange_dark", r=.008, seg=1, rot=(-8, 0, 0))
    m.tube([(.055, .47, .245), (.058, .55, .24)], .01, "blue", seg=4)  # Her pen.
    for s in (-1, 1):
        m.tube([(.115 * s, .79, .125), (.12 * s, .86, .05), (.1 * s, .86, -.05), (.02 * s, .6, -.2)], .019, "orange_dark", seg=4)
        m.ball(.068 * s, .6, -.23, .064, .042, .026, "orange_dark", seg=7, rings=4, rot=(0, 0, 18 * s))
        m.box(.034 * s, .51, -.243, .036, .15, .016, "orange_dark", r=.006, seg=1, rot=(8, 0, 14 * s))
    m.ball(0, .6, -.238, .026, .026, .024, "orange", seg=6, rings=4)
    # The checked scarf of the south, around the neck and down the front.
    def check(c): return "ink" if (int(math.degrees(math.atan2(c.x, c.z)) // 22.5) + int(c.y * 34)) % 2 else "white_plain"
    m.lathe([(.125, .81), (.192, .822), (.196, .852), (.17, .88), (.12, .895)], check, seg=16, sz=.95, crease=80)
    for s in (-1, 1):
        for i in range(6):
            for j in range(2):
                x, y = (.03 + .036 * j + .006 * i) * s, .83 - .034 * i
                z = .19 + .012 * i
                m.sheet([(x - .018, y, z), (x + .018, y, z), (x + .018 + .006 * s, y - .034, z + .012), (x - .018 + .006 * s, y - .034, z + .012)],
                        "ink" if (i + j) % 2 else "white_plain", facing=(0, .3, 1))


LOOKS = ("uncle", "aunt", "guy", "office", "student", "schoolboy", "grandpa", "girl", "grandma", "worker")


def customers(model):
    """Ten kinds. Nobody has a hat or a bun on top: a hat is for the regulars, the bun for the shopkeeper."""
    def named(name): return "char_look_" + name

    # Uncle: an undershirt, shorts, a towel on his shoulder.
    m = someone(model, named("uncle"), None, ("navy", "slipper", dict(end=-.15, wide=.012)), dict(style="short", smile="small", brow_up=-.004))
    hips(m, "navy")
    belly = [(.2, .33), (.245, .35), (.262, .44), (.248, .56), (.205, .7), (.17, .78)]
    m.lathe(belly, CLOTH, seg=14, sz=.9, crease=80)
    m.lathe([(.165, .74), (.17, .8), (.12, .87), (.07, .925), (0, .93)], "skin", seg=12, sz=.86, crease=80)
    for s in (-1, 1):
        m.tube([(.1 * s, .75, .15), (.11 * s, .84, .085), (.11 * s, .875, 0), (.11 * s, .83, -.09), (.1 * s, .75, -.145)], .03, CLOTH, seg=5)
    m.box(.14, .885, .0, .11, .03, .22, "leaf", r=.013, seg=1, rot=(0, 0, -22))
    m.box(.152, .775, .165, .105, .22, .024, "leaf", r=.01, seg=1, rot=(-16, 12, 0))
    m.box(.152, .79, -.155, .105, .18, .024, "leaf", r=.01, seg=1, rot=(16, -12, 0))
    m.box(.156, .69, .19, .107, .02, .026, "leaf_light", r=0, rot=(-16, 12, 0))

    # Aunt: night clothes for the whole day, and curlers.
    m = someone(model, named("aunt"), CLOTH, (CLOTH, "slipper", dict(wide=.012)), dict(style="curlers", smile="wide", lashes=True), cloth=.17, cuff="white")
    hips(m, CLOTH); torso(m, CLOTH, [(.215, .28), (.258, .29), (.25, .42), (.226, .58), (.192, .73), (.135, .85), (.075, .92), (0, .925)])
    m.lathe([(.252, .282), (.268, .29), (.262, .312)], "white", seg=14, sz=.84)
    collar(m, "white"); flowers(m, "white", "gold", rows=((.4, 14), (.55, 44), (.7, 14)), count=6)

    # Guy: hair up, a T-shirt with a band, jeans, a bag across.
    m = someone(model, named("guy"), CLOTH, ("indigo_shirt", "white", dict(wide=.004)), dict(style="boy", smile="small"), cloth=.16, watch=True)
    hips(m, "indigo_shirt"); torso(m, CLOTH); collar(m, CLOTH, False)
    m.lathe([(.233, .52), (.231, .535), (.222, .6), (.216, .605)], "white", seg=14, sz=.85, crease=80)
    bag_strap(m, "ink"); m.box(-.03, .56, -.225, .27, .15, .08, "ink", r=.035, seg=2, rot=(10, 0, 24))

    # Office woman: glasses, a blouse, a dark skirt, a bag on her shoulder.
    m = someone(model, named("office"), CLOTH, (None, "heel", dict(end=-.02)), dict(style="long", colour="hair_light", glasses="coffee", smile="small", lashes=True), cloth=.24, cuff="white")
    torso(m, CLOTH); collar(m, "white"); buttons(m, "white")
    m.lathe([(0, .2), (.2, .172), (.212, .18), (.232, .3), (.226, .42), (.232, .44), (.226, .47)], "navy", seg=14, sz=.86, crease=70)
    m.lathe([(.228, .44), (.24, .452), (.226, .474)], "ink", seg=14, sz=.86)
    m.tube([(-.14, .5, .1), (-.165, .8, .08), (-.17, .87, 0), (-.165, .8, -.08), (-.14, .5, -.1)], .014, "coffee", seg=4)
    m.box(-.255, .42, .0, .07, .2, .25, "carton_light", r=.028, seg=1)

    # Student: the long dress of a high school, over white trousers.
    m = someone(model, named("student"), CLOTH, ("white", "sandal", dict(wide=.016)), dict(style="waist", smile="small", lashes=True), cloth=.27)
    torso(m, CLOTH, [(.268, .11), (.266, .125), (.244, .34), (.232, .46), (.212, .6), (.185, .73), (.133, .85), (.075, .92), (0, .925)], seg=14)
    m.lathe([(.075, .86), (.092, .9), (.085, .93)], CLOTH, seg=10)
    for s in (-1, 1):  # It is open at the sides.
        m.sheet([(.262 * s, .1, -.022), (.262 * s, .1, .022), (.246 * s, .4, 0)], "white", facing=(s, 0, 0))
    m.tube([(.0, .885, .1), (.09, .82, .13), (.17, .72, .1)], .008, "white", seg=3)
    for x, y, z in ((.05, .86, .125), (.12, .79, .135), (.165, .72, .11)): m.ball(x, y, z, .012, .012, .01, "white", seg=5, rings=3)

    # Schoolboy: a white shirt, the red scarf, a backpack.
    m = someone(model, named("schoolboy"), "white", ("navy", "coffee", dict(end=-.14, wide=.014, socks="white")), dict(style="boy", smile="wide"), cloth=.15)
    hips(m, "navy"); torso(m, "white"); collar(m, "white"); buttons(m, "cream_dark", (.45, .55))
    m.lathe([(.236, .385), (.247, .395), (.247, .43), (.236, .44)], "ink", seg=14, sz=.85); m.box(0, .412, .207, .05, .04, .016, "gold", r=.006, seg=1)
    m.lathe([(.115, .855), (.142, .87), (.118, .905)], "flag_red", seg=10, sz=.92)
    m.ball(0, .835, .148, .028, .026, .022, "flag_red", seg=6, rings=4)
    for s in (-1, 1): m.sheet([(.0, .84, .158), (.028 * s, .83, .162), (.085 * s, .69, .2), (.03 * s, .675, .208)], "flag_red", both=True)
    m.box(0, .62, -.25, .33, .36, .15, CLOTH, r=.055); m.box(0, .54, -.335, .22, .16, .05, CLOTH, r=.022, seg=1)
    m.box(0, .615, -.334, .22, .016, .056, "white", r=0); m.tube([(-.05, .8, -.24), (0, .84, -.24), (.05, .8, -.24)], .013, "ink", seg=4)
    for s in (-1, 1): m.tube([(.13 * s, .5, -.16), (.155 * s, .48, .1), (.13 * s, .68, .175), (.12 * s, .82, .1), (.12 * s, .86, .0), (.12 * s, .78, -.16)], .021, CLOTH, seg=5)

    # Grandfather: striped night clothes, glasses, a moustache.
    m = someone(model, named("grandpa"), CLOTH, (CLOTH, "slipper", dict(wide=.012)), dict(style="grey_sides", colour="hair_grey", old=True, glasses="coffee", moustache="hair_grey", smile="small"), cloth=.27, cuff="white")
    hips(m, CLOTH)
    torso(m, stripes("white", CLOTH, 20), [(.215, .3), (.25, .31), (.246, .42), (.226, .58), (.192, .73), (.135, .85), (.075, .92), (0, .925)], seg=20)
    collar(m, CLOTH); buttons(m, "coffee"); m.box(.1, .66, front(.66, .0, sz=.76), .085, .08, .016, CLOTH, r=.008, seg=1, rot=(-14, 24, 0))

    # Little girl: pigtails and a dress.
    m = someone(model, named("girl"), CLOTH, ("white", "pink", dict(end=-.05, socks="white")), dict(style="pigtails", smile="wide", lashes=True), cloth=.09, cuff="white")
    torso(m, CLOTH)
    m.lathe([(0, .3), (.262, .235), (.3, .235), (.302, .25), (.262, .38), (.224, .52)], CLOTH, seg=16, sz=.94, crease=70)
    m.lathe([(.296, .232), (.312, .24), (.302, .268)], "white", seg=16, sz=.94); m.lathe([(.224, .5), (.238, .52), (.224, .545)], "white", seg=14, sz=.86)
    m.lathe([(.12, .82), (.182, .815), (.186, .83), (.12, .88)], "white", seg=14, sz=.94)
    m.ball(0, .655, front(.655, .004), .05, .045, .013, "gold", seg=6, rings=3, rot=(-14, 0, 0))
    for s in (-1, 1): m.ball(.055 * s, .52, -.215, .05, .036, .022, "white", seg=6, rings=3, rot=(0, 0, 18 * s))

    # Grandmother: a flowered blouse of the south, black trousers.
    m = someone(model, named("grandma"), CLOTH, ("ink", "sandal", dict(wide=.016)), dict(style="low_bun", colour="hair_grey", old=True, smile="small"), cloth=.26)
    hips(m, "ink"); torso(m, CLOTH, [(.215, .27), (.256, .28), (.25, .42), (.228, .58), (.194, .73), (.135, .85), (.075, .92), (0, .925)])
    m.lathe([(.1, .87), (.116, .895), (.09, .915)], "white", seg=10, sz=.9); buttons(m, "white", (.36, .48, .6, .72))
    for s in (-1, 1): m.box(.11 * s, .4, front(.4, -.006, sz=.78), .1, .1, .016, CLOTH, r=.008, seg=1, rot=(0, 28 * s, 0)); m.box(.11 * s, .447, front(.4, -.002, sz=.78), .102, .014, .018, "white", r=0, rot=(0, 28 * s, 0))
    flowers(m, "white", "gold", .8, rows=((.5, 32), (.63, 60), (.77, 30)), count=5)

    # Worker: a pony tail, an apron from the market, boots.
    m = someone(model, named("worker"), CLOTH, ("pants", "teal", dict(wide=.004)), dict(style="tail", colour="hair", smile="wide"), cloth=.22)
    hips(m, "pants"); torso(m, CLOTH); collar(m, CLOTH, False)
    m.lathe([(.262, .24), (.268, .25), (.254, .42), (.236, .56), (.21, .565)], "teal_shirt", seg=10, sz=.9, arc=(-95, 95), crease=80)
    m.lathe([(.236, .535), (.246, .55), (.234, .572)], "teal_soft", seg=14, sz=.88); m.box(0, .41, .235, .2, .1, .018, "teal_soft", r=.01, seg=1, rot=(-8, 0, 0))
    for s in (-1, 1): m.ball(.05 * s, .55, -.215, .045, .03, .02, "teal_soft", seg=6, rings=3, rot=(0, 0, 18 * s))


def regulars(model):
    """Four neighbours with their own clothes and hat: design/gdd/regular-customers.md, core rule 1. In the same places as
    an ordinary customer, in the common palette."""
    def named(name): return "char_regular_" + name

    # Cô Ba: a two-piece suit with flowers, and a palm-leaf hat.
    m = someone(model, named("co_ba"), "teal_shirt", ("teal_shirt", "sandal", dict(wide=.014)), dict(style="low_bun", colour="hair_grey", old=True, smile="wide", hat=lambda h: palm_hat(h, .335, -.01, .43)), cloth=.26, cuff="teal_soft")
    hips(m, "teal_shirt"); torso(m, "teal_shirt", [(.215, .27), (.256, .28), (.25, .42), (.228, .58), (.194, .73), (.135, .85), (.075, .92), (0, .925)])
    m.lathe([(.252, .272), (.266, .28), (.26, .3)], "teal_soft", seg=14, sz=.84)
    m.lathe([(.1, .87), (.118, .895), (.09, .915)], "teal_soft", seg=10, sz=.9); buttons(m, "gold", (.36, .5, .74))
    flowers(m, "flower_light", "gold", 1.0, rows=((.37, 30), (.51, 0), (.64, 32), (.77, 6)), count=6)

    # Chú Tư: a jacket with a zip, and a helmet with a visor.
    m = someone(model, named("chu_tu"), "indigo_shirt", ("pants", "ink"), dict(style="under", smile="wide", hat=lambda h: helmet(h, HEAD, 0, "helmet_blue", "white", True)), cloth=.27, cuff="indigo_soft")
    hips(m, "pants"); torso(m, "indigo_shirt")
    m.lathe([(.24, .33), (.25, .345), (.248, .4), (.236, .41)], "indigo_soft", seg=14, sz=.85)
    m.lathe([(.115, .85), (.142, .885), (.12, .935)], "indigo_soft", seg=10, sz=.92)
    m.tube([(0, .36, front(.36, .006)), (0, .56, front(.56, .004)), (0, .72, front(.72, .004)), (0, .85, .13)], .013, "steel", seg=4)
    m.lathe([(.238, .5), (.236, .53)], "white", seg=14, sz=.85)
    for s in (-1, 1): m.box(.115 * s, .44, front(.44, -.006, sz=.76), .1, .016, .016, "indigo_soft", r=0, rot=(0, 28 * s, 16 * s))

    # Ông Sáu: striped night clothes, a white moustache, and a wool hat with a ball on top.
    def wool(h):
        h.lathe([(.28, .27), (.3, .29), (.3, .345), (.28, .362)], "wool_dark", 0, 0, -.012, seg=16, sz=.93)
        h.lathe([(.284, .35), (.266, .43), (.185, .505), (.07, .54), (0, .545)], stripes("wool", "wool_dark", 16), 0, 0, -.012, seg=16, sz=.93, crease=80)
        h.ball(0, .578, -.012, .078, .073, .078, "white", seg=9, rings=6)
    m = someone(model, named("ong_sau"), "leaf_shirt", ("leaf_shirt", "slipper", dict(wide=.012)), dict(style="grey_sides", colour="hair_grey", old=True, moustache="hair_grey", glasses="coffee", smile="small", hat=wool), cloth=.27, cuff="leaf_soft")
    hips(m, "leaf_shirt")
    torso(m, stripes("leaf_soft", "leaf_shirt", 20), [(.215, .3), (.25, .31), (.246, .42), (.226, .58), (.192, .73), (.135, .85), (.075, .92), (0, .925)], seg=20)
    collar(m, "leaf_shirt"); buttons(m, "white")

    # Bé Tí: a T-shirt with a star, short trousers, a school bag, and a cap with a paper windmill.
    def windmill_cap(h):
        peaked_cap(h, HEAD + .015, 0, "cap", "orange")
        h.tube([(0, .49, -.03), (0, .69, -.03)], .011, "straw_dark", seg=5)
    m = someone(model, named("be_ti"), "plum_shirt", ("navy", "white", dict(end=-.14, wide=.014, socks="white")), dict(style="under", smile="wide", hat=windmill_cap), cloth=.15, cuff="plum_soft")
    hips(m, "navy"); torso(m, "plum_shirt")
    m.lathe([(.1, .87), (.118, .895), (.09, .92)], "plum_soft", seg=10, sz=.9)
    star = [(.075 * (1 if i % 2 == 0 else .45) * math.sin(math.radians(36 * i)), .61 + .075 * (1 if i % 2 == 0 else .45) * math.cos(math.radians(36 * i))) for i in range(10)]
    for (ax, ay), (bx, by) in zip(star, star[1:] + star[:1]): m.sheet([(0, .61, front(.61, .014)), (ax, ay, front(ay, .006)), (bx, by, front(by, .006))], "cap", facing=(0, .2, 1))
    m.box(0, .62, -.25, .31, .34, .15, "cap", r=.055); m.box(0, .54, -.33, .2, .15, .045, "orange", r=.02, seg=1)
    for s in (-1, 1): m.tube([(.13 * s, .5, -.16), (.155 * s, .48, .1), (.13 * s, .68, .175), (.12 * s, .82, .1), (.12 * s, .86, .0), (.12 * s, .78, -.16)], .02, "orange", seg=5)
    m = model("char_regular_be_ti_windmill")  # Turns around z.
    for i, colour in enumerate(("red", "yellow", "pink", "white")):
        a = math.radians(90 * i + 20)
        c, s = math.cos(a), math.sin(a)
        turn = lambda x, y, z: (x * c - y * s, x * s + y * c, z)
        m.sheet([turn(0, 0, .0), turn(.17, .0, .012), turn(.15, .11, .03)], colour, both=True)
        m.sheet([turn(0, 0, .0), turn(.15, .11, .03), turn(.05, .085, .045)], colour, both=True)
    m.ball(0, 0, .04, .022, .022, .018, "orange", seg=6, rings=4)


# ---------------------------------------------------------------- those who help
def signs(model):
    """What the book of the shop shows beside the faces: the loudspeaker of the ward and a door that somebody knocks at."""
    m = model("icon_help_level")
    m.lathe([(.05, -.2), (.09, -.16), (.1, -.02), (.2, .16), (.33, .24), (.345, .235), (.2, .14), (0, .05)], "steel", 0, .3, 0, seg=20, rot=(62, 150, 0), crease=50, both=True)
    m.lathe([(.33, .225), (.36, .245), (.33, .255)], "flag_gold", 0, .3, 0, seg=20, rot=(62, 150, 0)); m.lathe([(0, -.3), (.075, -.29), (.085, -.17), (.05, -.16)], "steel_dark", 0, .3, 0, seg=14, rot=(62, 150, 0))
    m.tube([(.1, .3, .08), (.12, -.08, .1)], .03, "wood_dark", seg=8)
    m = model("icon_help_door")
    m.box(0, .45, .03, .62, .95, .05, "wood_dark", r=.02); m.box(0, .44, 0, .5, .84, .05, "green_shutter", r=.015, seg=1)
    for y in (.24, .62): m.box(0, y, -.03, .36, .26, .02, "moss", r=.012, seg=1)
    m.ball(.2, .43, -.045, .032, .032, .03, "gold", seg=10, rings=6)
    for i in range(5): m.lathe([(0, 0), (.024, 0), (.024, .16 - .05 * (i % 2)), (0, .165 - .05 * (i % 2))], ("red", "yellow")[i % 2], -.22 + .11 * i, .72, -.06, seg=6)
    m = model("icon_help_box")  # Grandma's old box.
    m.box(0, .2, 0, .56, .4, .4, "wood", r=.02); m.box(0, .43, .03, .6, .07, .44, "wood_dark", r=.02, rot=(-8, 0, 0))
    for x in (-.2, .2): m.box(x, .21, 0, .05, .42, .42, "wood_dark", r=.008, seg=1)
    m.box(0, .36, -.21, .1, .12, .03, "gold", r=.012, seg=1); m.ball(0, .35, -.23, .016, .024, .01, "ink", seg=6, rings=4)


HELPERS = ("man", "teo", "nam", "bay", "tam", "hai", "chin")


def helpers(model):
    """The seven who may stand at the counter: design/gdd/helpers.md, "Bảy người". Each comes twice: with loose parts to
    work, and as one still piece on a stool in front of the shop."""
    def body(name, sleeve, legs, head, left=None, right=None, **sleeves):
        name = "char_helper_" + name
        for side, s, prop in (("left", -1, left), ("right", 1, right)):
            a = model("%s_arm_%s" % (name, side)); arm(a, sleeve, s, **sleeves)
            if prop: prop(a)
        looks = dict(head); style, colour, hat = looks.pop("style"), looks.pop("colour", "hair"), looks.pop("hat", None)
        p = model("icon_help_" + name[12:]); skull(p, HEAD); face(p, HEAD, mood="happy", brow=colour, **looks); hair(p, style, colour=colour)
        if hat: hat(p)
        leg(model(name + "_leg"), *legs[:2], **(legs[2] if len(legs) > 2 else {}))
        heads(model, name + "_head", **head)
        return model(name)

    def sit(name, shirt, pants, shoe, style, colour="hair", hat=None, sleeve="short", dress=None, **looks):
        m = model("char_helper_%s_sit" % name)
        rider(m, shirt, pants, .5, 0, (.16, .62, .3), (.12, .05, .3, 0), shoe, sleeve=sleeve)
        rider_head(m, .5 + .47 + HEAD - .02, 0, style, colour, **looks)
        if hat: hat(m, .5 + .47 - .02)
        if dress: dress(m)
        m.box(0, .44, 0, .31, .05, .31, "plastic_red", r=.022, seg=1)
        for x in (-1, 1):
            for z in (-1, 1): m.tube([(.125 * x, .43, .125 * z), (.165 * x, .005, .165 * z)], [.038, .026], "plastic_red", seg=4)

    # Út Mận: a pony tail and a plum apron.
    looks = dict(smile="wide", lashes=True)
    m = body("man", "teal_soft", ("indigo_shirt", "white"), dict(style="tail", **looks), cloth=.15, cuff="white")
    hips(m, "indigo_shirt"); torso(m, "teal_soft"); collar(m, "white")
    m.lathe([(.262, .25), (.274, .262), (.268, .4), (.242, .55), (.226, .6), (.205, .605)], "plum_shirt", seg=16, sz=.88, crease=80)
    m.lathe([(.228, .59), (.208, .7), (.178, .8), (.15, .803)], "plum_shirt", seg=8, sz=.94, arc=(-50, 50), crease=80)
    m.lathe([(.243, .56), (.251, .582), (.24, .606)], "plum_soft", seg=16, sz=.88); m.box(0, .435, .238, .2, .11, .022, "plum_soft", r=.012, rot=(-8, 0, 0))
    m.ball(0, .69, .19, .034, .034, .014, "yellow", seg=7, rings=3)
    for s in (-1, 1): m.ball(.06 * s, .59, -.225, .06, .038, .024, "plum_soft", seg=6, rings=3, rot=(0, 0, 18 * s))
    sit("man", "teal_soft", "indigo_shirt", "white", "tail", dress=lambda m: m.lathe([(.225, .53), (.215, .7), (.176, .85), (.14, .9)], "plum_shirt", seg=8, sz=.9, arc=(-60, 60), crease=80), **looks)

    # Tèo Dép: the cap the wrong way round, sandals that are far too big.
    def big_cap(h, y=0): peaked_cap(h, HEAD + .015 + y, 0, "orange", "blue", back=True)
    m = body("teo", "yellow", ("navy", "sandal", dict(end=-.13, wide=.02)), dict(style="under", smile="wide", hat=big_cap), cloth=.17, watch=True)
    hips(m, "navy"); torso(m, "yellow"); collar(m, "yellow", False)
    m.lathe([(.236, .5), (.236, .515), (.226, .58), (.22, .585)], "blue", seg=14, sz=.85, crease=80); m.box(.1, .7, front(.7, 0, sz=.76), .08, .07, .016, "blue", r=.008, seg=1, rot=(-14, 24, 0))
    sit("teo", "yellow", "navy", "sandal", "under", hat=big_cap, smile="wide")

    # Dì Năm Quạt: the checked scarf and a fan of palm leaf.
    def fan_of(h, x, y, z):
        h.lathe([(0, 0), (.13, .006), (.142, .014), (0, .02)], "straw", x, y, z, seg=12, sz=1.15, rot=(80, 0, 0), crease=80)
        h.tube([(x, y - .13, z), (x, y - .25, z + .01)], .016, "wood", seg=5)
        for d in (-.07, 0, .07): h.tube([(x + d, y - .11 + abs(d) * .4, z + .024), (x + d * 1.3, y + .1 - abs(d) * .5, z + .024)], .005, "straw_dark", seg=3)
    looks = dict(old=True, smile="wide")
    m = body("nam", "plum_soft", ("ink", "sandal", dict(wide=.016)), dict(style="low_bun", colour="hair_grey", **looks), right=lambda a: fan_of(a, .035, -.17, .09), cloth=.26, cuff="white")
    hips(m, "ink"); torso(m, "plum_soft", [(.215, .27), (.262, .28), (.256, .42), (.232, .58), (.196, .73), (.135, .85), (.075, .92), (0, .925)])
    flowers(m, "white", "gold", .9, rows=((.4, 30), (.54, 0), (.67, 30)), count=6); buttons(m, "white", (.36, .48, .6))
    def scarf(h, y):
        def check(c): return "ink" if (int(math.degrees(math.atan2(c.x, c.z)) // 22.5) + int(c.y * 34)) % 2 else "white_plain"
        h.lathe([(.125, y), (.192, y + .012), (.196, y + .042), (.17, y + .07), (.12, y + .085)], check, seg=16, sz=.95, crease=80)
        for i in range(5): h.sheet([(-.115, y + .02 - .036 * i, .16 + .014 * i), (-.03, y + .02 - .036 * i, .19 + .012 * i), (-.03, y - .016 - .036 * i, .2 + .012 * i), (-.115, y - .016 - .036 * i, .172 + .014 * i)], "ink" if i % 2 else "white_plain", facing=(0, .3, 1))
    scarf(m, .81)
    def with_fan(m): scarf(m, .85); fan_of(m, .17, .8, .33)
    sit("nam", "plum_soft", "ink", "sandal", "low_bun", "hair_grey", dress=with_fan, **looks)

    # Anh Bảy Đài: a radio under the arm, a moustache.
    def radio(h, x, y, z, turn=0):
        h.box(x, y, z, .1, .19, .3, "red", r=.02, seg=1, rot=(0, turn, 0)); s = -1 if x < 0 else 1
        h.lathe([(.062, 0), (.062, .012), (0, .016)], "steel", x + .05 * s, y - .02, z + .07, seg=10, rot=(0, 0, -90 * s), crease=80)
        h.box(x + .052 * s, y + .045, z - .05, .012, .05, .13, "cream", r=0); h.tube([(x, y + .09, z - .12), (x, y + .34, z - .2)], .007, "steel", seg=4); h.ball(x, y + .34, z - .2, .014, .014, .014, "steel", seg=5, rings=3)
    m = body("bay", "leaf_soft", ("coffee", "ink"), dict(style="neat", moustache="hair", smile="small"), left=lambda a: radio(a, -.085, -.2, .03), cloth=.19, cuff="leaf_shirt")
    hips(m, "coffee"); torso(m, "leaf_soft"); collar(m, "leaf_shirt"); buttons(m, "white")
    for a in range(0, 360, 60): m.tube([(.2 * math.sin(math.radians(a + d)) * k, y, .2 * .86 * math.cos(math.radians(a + d)) * k) for d, y, k in ((0, .42, 1.24), (22, .52, 1.18), (0, .62, 1.1))], .012, "leaf_shirt", seg=3)
    m.lathe([(.236, .385), (.247, .395), (.247, .43), (.236, .44)], "ink", seg=14, sz=.85)
    sit("bay", "leaf_soft", "coffee", "ink", "neat", moustache="hair", smile="small", dress=lambda m: radio(m, -.33, .11, .05))

    # Bà Tám Kẹo: round glasses and a knitted bag full of sweets.
    def wool_bag(h, x, y, z):
        h.lathe([(0, 0), (.1, .01), (.135, .08), (.12, .17), (.09, .21), (.075, .2)], stripes("pink", "wool", 12), x, y, z, seg=12, sz=.7, crease=80)
        for i, c in enumerate(("yellow", "blue", "white")): h.ball(x + .045 * (i - 1), y + .215, z, .03, .026, .03, c, seg=5, rings=3)
        h.tube([(x - .08, y + .19, z), (x - .05, y + .34, z), (x + .05, y + .34, z), (x + .08, y + .19, z)], .011, "wool", seg=4)
    looks = dict(old=True, smile="small", glasses="gold")
    m = body("tam", "wool", ("pants", "slipper", dict(wide=.016)), dict(style="low_bun", colour="white", **looks), left=lambda a: wool_bag(a, -.04, -.62, .02), cloth=.27, cuff="pink")
    hips(m, "pants"); torso(m, "wool", [(.215, .27), (.262, .28), (.256, .42), (.232, .58), (.196, .73), (.135, .85), (.075, .92), (0, .925)])
    m.lathe([(.256, .272), (.27, .28), (.264, .31)], "pink", seg=14, sz=.84); collar(m, "pink"); buttons(m, "yellow", (.38, .52, .66))
    sit("tam", "wool", "pants", "wood_dark", "low_bun", "white", dress=lambda m: wool_bag(m, .0, .56, .3), **looks)

    # Thầy Hai Ảo Thuật: a cone of paper with stars, a tablecloth for a cape, a wand.
    def cone(h, y=0):
        h.lathe([(.3, .02), (.31, .035), (.27, .06)], "gold", 0, HEAD + .1 + y, -.02, seg=16, sz=.93, crease=80)
        h.lathe([(.265, .05), (.15, .3), (.0, .58)], "purple", 0, HEAD + .1 + y, -.02, seg=14, sz=.93, crease=80)
        for a, u, k in ((-28, .15, 1), (24, .24, .9), (-6, .36, .7), (110, .16, 1), (-120, .2, 1), (180, .28, .9)):
            r = .265 * (1 - (u - .05) / .53) + .012; t = math.radians(a); dot(h, r * math.sin(t), HEAD + .1 + y + u, -.02 + .93 * r * math.cos(t), .034 * k, .034 * k, "yellow", a, 25, seg=5)
        h.ball(0, HEAD + .69 + y, -.02, .035, .035, .035, "yellow", seg=7, rings=4)
    def cape(h, low, y):
        def check(c): return "red" if (int(math.degrees(math.atan2(c.x, c.z)) // 15) + int(c.y * 13)) % 2 else "white_plain"
        h.lathe([(.33, low), (.345, low + .02), (.3, (low + y) / 2), (.22, y - .06), (.14, y + .03), (.12, y + .02)], check, 0, 0, -.02, seg=24, sz=.92, arc=(55, 305), crease=80, both=True)
        h.ball(0, y + .0, .135, .04, .032, .02, "gold", seg=7, rings=4)
    def wand(h, x, y, z): h.tube([(x, y - .04, z), (x, y + .02, z + .24)], .012, "ink", seg=5); h.tube([(x, y + .02, z + .24), (x, y + .03, z + .29)], .014, "white_plain", seg=5)
    looks = dict(moustache="ink", smile="wide", brow_up=.012)
    m = body("hai", "ink", ("ink", "coffee"), dict(style="under", hat=cone, **looks), right=lambda a: wand(a, .034, -.35, .03), cloth=.27, cuff="white")
    hips(m, "ink"); torso(m, "white"); collar(m, "white"); m.lathe([(.243, .36), (.246, .44), (.23, .58), (.2, .73)], "purple", seg=14, sz=.86, arc=(25, 335), crease=80); buttons(m, "ink", (.45, .56, .67))
    for s in (-1, 1): m.ball(.045 * s, .845, .15, .04, .03, .018, "red", seg=6, rings=3, rot=(0, 0, 16 * s))
    cape(m, .2, .84)
    sit("hai", "purple", "ink", "coffee", "under", hat=cone, sleeve="long", dress=lambda m: cape(m, .3, .88), **looks)

    # Cô Chín Cải Lương: a silk dress that glitters, flowers and pins in the hair, a fan of silk.
    def crown(h, y=0):
        for a, u, c in ((-52, 50, "red"), (-20, 62, "gold"), (16, 64, "pink"), (50, 52, "red")):
            p = around(HEAD + y, 0, a, u, 1.2)
            for i in range(5): t = math.radians(72 * i); h.ball(p[0] + .035 * math.cos(t), p[1] + .035 * math.sin(t), p[2], .026, .026, .014, c, seg=5, rings=3)
            h.ball(p[0], p[1], p[2] + .012, .018, .018, .014, "yellow", seg=5, rings=3)
        h.ball(0, HEAD + .3 + y, -.06, .13, .11, .12, "hair", seg=10, rings=6)
        for s in (-1, 1): h.tube([(.04 * s, HEAD + .3 + y, -.05), (.24 * s, HEAD + .37 + y, -.04)], .012, "gold", seg=4); h.ball(.245 * s, HEAD + .37 + y, -.04, .026, .026, .026, "gold", seg=6, rings=4); h.tube([(.245 * s, HEAD + .36 + y, -.04), (.25 * s, HEAD + .25 + y, -.02)], .008, "red", seg=3); h.ball(.27 * s, HEAD - .1 + y, .02, .018, .03, .018, "gold", seg=5, rings=3)
    def glitter(h, rows, k=1.0):
        for i, (y, off) in enumerate(rows):
            for a in range(off, 360 + off, 45): t = math.radians(a); r = .275 - .1 * max(0, y - .35) / .4; h.ball(k * r * math.sin(t), y, .86 * k * r * math.cos(t), .016, .016, .01, "yellow", seg=4, rings=2)
    looks = dict(smile="wide", lashes=True, brow_up=.01)
    def silk_fan(a):
        for i in range(6): t0, t1 = math.radians(-60 + 20 * i), math.radians(-40 + 20 * i); a.sheet([(.035, -.36, .06), (.035 + .2 * math.sin(t0), -.36 + .2 * math.cos(t0), .1), (.035 + .2 * math.sin(t1), -.36 + .2 * math.cos(t1), .1)], "red" if i % 2 else "gold", both=True)
    m = body("chin", "pink", ("white", "heel", dict(wide=.016)), dict(style="long", hat=crown, **looks), right=silk_fan, cloth=.27, cuff="gold")
    torso(m, "pink", [(.285, .1), (.283, .115), (.258, .34), (.236, .46), (.212, .6), (.185, .73), (.133, .85), (.075, .92), (0, .925)])
    m.lathe([(.29, .098), (.298, .11), (.282, .15)], "gold", seg=16, sz=.86); m.lathe([(.23, .5), (.242, .52), (.226, .56)], "red", seg=14, sz=.86); m.lathe([(.12, .82), (.205, .815), (.2, .84), (.11, .9)], "gold", seg=14, sz=.94)
    glitter(m, ((.22, 0), (.36, 22), (.66, 0)))
    sit("chin", "pink", "pink", "red", "long", hat=crown, sleeve="long", dress=lambda m: m.lathe([(.12, .86), (.205, .855), (.2, .88), (.11, .94)], "gold", seg=14, sz=.94), **looks)


# ---------------------------------------------------------------- those who ride
def rider(m, shirt, pants, hip, z, hands, feet, shoe, lean=0, sleeve="long", gloves=None):
    """Somebody who sits and steers. hands: (how far out, y, z). feet: the same and how much higher the left one is."""
    for s in (-1, 1):
        far = 1 if feet[3] == 0 else (1 if s > 0 else -1)
        fy, fz = feet[1] + feet[3] * far, feet[2]
        knee = (.14 * s, (hip + fy) / 2 + .13, max(z + .27, fz + .1))
        m.limb((.09 * s, hip + .03, z), knee, .092, .076, pants, seg=7)
        m.limb(knee, (feet[0] * s, fy + .06, fz - .02), .074, .06, pants, seg=7)
        if shoe == "sandal":
            m.limb((feet[0] * s, fy + .08, fz - .02), (feet[0] * s, fy + .03, fz), .046, .044, "skin", seg=6)
            m.ball(feet[0] * s, fy, fz + .035, .052, .036, .09, "skin", seg=7, rings=4)
            m.box(feet[0] * s, fy - .035, fz + .035, .12, .022, .2, "coffee", r=.01, seg=1)
        else: m.ball(feet[0] * s, fy, fz + .03, .062, .052, .105, shoe, seg=7, rings=4)
        elbow = (.255 * s, hip + .27, z + .13)
        m.limb((.185 * s, hip + .4, z + lean), elbow, .07, .064, shirt, seg=7)
        if sleeve == "long": m.limb(elbow, (hands[0] * s, hands[1], hands[2] - .03), .058, .05, shirt, seg=7)
        else: skin_tube(m, elbow, (hands[0] * s, hands[1], hands[2] - .03), .05, .042)
        m.ball(hands[0] * s, hands[1] + .01, hands[2], .054, .05, .054, gloves or "skin", seg=7, rings=4)
    m.lathe([(0, hip - .03), (.18, hip - .025), (.215, hip + .05), (.205, hip + .2), (.168, hip + .33), (.11, hip + .43), (.06, hip + .47), (0, hip + .47)], shirt, 0, 0, z, seg=12, sz=.88, crease=80)


def rider_head(m, cy, cz, style=None, colour="hair", **looks):
    skull(m, cy, cz)
    face(m, cy, cz, brow=looks.pop("brow", colour), **looks)
    if style: hair(m, style, cy, cz, colour)
