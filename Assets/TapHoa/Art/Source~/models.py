"""Every clay model of the shop. Run: blender -b --factory-startup -P models.py -- OUT_FOLDER"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
import bmesh
from mathutils import Vector
import more_items
from clay_kit import Model, save, write_floor, write_palette

ALL = []


def model(name):
    m = Model(name)
    ALL.append(m)
    return m


# ---------------------------------------------------------------- goods, origin at the bottom
def goods():
    m = model("good_noodle")
    m.box(0, .125, 0, .175, .21, .085, "yellow", r=.026, seg=1)
    m.box(0, .245, 0, .165, .025, .02, "gold", r=0)
    m.box(0, .012, 0, .165, .024, .02, "gold", r=0)
    m.box(0, .15, .041, .105, .085, .012, "red", r=0)
    m.lathe([(.036, 0), (.036, .008), (0, .008)], "white", 0, .15, .044, seg=6, rot=(90, 0, 0))
    m.box(0, .15, -.041, .105, .085, .012, "red", r=0)
    m.lathe([(.036, 0), (.036, .008), (0, .008)], "white", 0, .15, -.044, seg=6, rot=(-90, 0, 0))

    m = model("good_soda")
    m.lathe([(0, 0), (.055, 0), (.072, .02), (.072, .1), (.072, .17), (.072, .235), (.056, .262), (0, .262)],
            lambda c: "steel" if c.y < .014 or c.y > .237 else ("white" if .1 < c.y < .17 else "red"), seg=10, crease=40)

    m = model("good_snack")
    m.ball(0, .15, 0, .088, .135, .055, "blue", seg=8, rings=5)
    m.box(0, .275, 0, .15, .03, .018, "blue", r=0)
    m.box(0, .02, 0, .15, .034, .018, "blue", r=0)
    for s in (1, -1):
        m.ball(-.02, .165, .05 * s, .032, .026, .012, "yellow", seg=5, rings=2)
        m.ball(.024, .135, .05 * s, .03, .024, .012, "yellow", seg=5, rings=2)

    m = model("good_candy")
    m.lathe([(0, 0), (.055, 0), (.068, .02), (.068, .13), (.05, .16)],
            lambda c: "jar" if c.y > .13 else "pink", seg=8)
    m.lathe([(.058, .158), (.058, .2), (0, .21)], "red", seg=8)
    for i in range(6):
        a = i * 60
        m.ball(.062 * math.sin(math.radians(a)), .05 + .045 * (i % 2), .062 * math.cos(math.radians(a)), .018, .018, .018,
               "white" if i % 2 else "red", seg=4, rings=2)

    m = model("good_coffee")
    m.lathe([(0, 0), (.045, 0), (.052, .06), (.062, .149), (.066, .165)],
            lambda c: "coffee" if c.y < .06 else ("ice" if c.y < .149 else "jar"), seg=10)
    m.lathe([(.05, .15), (0, .152)], "coffee", seg=8)
    m.box(.018, .16, .012, .035, .035, .035, "jar", r=0, rot=(20, 30, 10))
    m.box(-.02, .158, -.01, .032, .032, .032, "jar", r=0, rot=(10, 60, 20))
    m.tube([(.02, .1, -.02), (.045, .27, -.035), (.075, .285, -.04)], .008, "coffee", seg=4)

    m = model("good_fish_sauce")
    m.lathe([(0, 0), (.052, 0), (.058, .015), (.058, .16), (.024, .205), (.022, .25)], "brick", seg=10)
    m.lathe([(.028, .245), (.028, .285), (0, .288)], "red", seg=8)
    m.lathe([(.0605, .045), (.0605, .13)], "cream", seg=10)
    m.box(0, .088, -.061, .05, .035, .006, "teal", r=0)

    m = model("good_melon_seed")
    m.lathe([(0, 0), (.084, .0), (.086, .08), (.086, .1), (0, .1)],
            lambda c: "red" if c.y < .08 else "gold", seg=10)
    m.ball(0, .1, 0, .072, .04, .072, "ink", seg=7, rings=3)
    for i in range(4):
        m.ball(.035 * math.cos(i * 1.7), .13, .035 * math.sin(i * 1.7), .018, .009, .01, "white", seg=4, rings=2)
    m.box(0, .05, -.085, .06, .045, .01, "gold", r=0)


# ---------------------------------------------------------------- people
def body_of(m, shirt, pants, shoe, apron=None, bottom=.36, skirt=False):
    """Legs, shoes and torso. Origin on the floor, looks along +z."""
    for s in (-1, 1):
        m.ball(.105 * s, .06, .035, .082, .062, .115, shoe, seg=8, rings=4)
        m.lathe([(.075, .07), (.085, .2), (.11, .36)], pants, .098 * s, 0, 0, seg=8)
    m.lathe([(0, .27), (.14, .285), (.205, .34), (.215, .42)], pants, seg=12, sz=.82)
    if shirt: torso(m, shirt)


def torso(m, colour, low=.36):
    m.lathe([(.2, low), (.232, low + .015), (.236, .45), (.215, .6), (.178, .76), (.12, .86), (.07, .92), (0, .92)],
            colour, seg=12, sz=.84, crease=80)


def face(m, y, z=.226, dx=.085, blush=True, big=1.0):
    for s in (-1, 1):
        m.ball(dx * s, y, z, .022 * big, .031 * big, .012, "ink", seg=7, rings=4)
        m.ball(dx * s + .006, y + .011, z + .011, .007, .008, .004, "white_plain", seg=4, rings=2)
        m.tube([(dx * s - .022, y + .058, z + .002), (dx * s, y + .066, z + .005), (dx * s + .022, y + .058, z + .002)], .006, "hair", seg=3)
        if blush: m.ball((dx + .05) * s, y - .05, z - .026, .03, .019, .01, "blush", seg=6, rings=3, rot=(0, 26 * s, 0))
    m.tube([(-.026, y - .062, z + .002), (-.013, y - .072, z + .006), (.013, y - .072, z + .006), (.026, y - .062, z + .002)],
           .0055, "brick", seg=3)
    m.ball(0, y - .025, z + .012, .015, .012, .012, "skin_dark", seg=5, rings=3)


def skull(m, y):
    """The head, with ears. A little flat on top and full in the cheeks."""
    def shape(v):
        full = 1 + .07 * max(0, -v.y) * (1 - abs(v.y))
        return (v.x * full, v.y, v.z * full)
    m.ball(0, y, 0, .255, .236, .232, "skin", seg=14, rings=9, shape=shape)
    for s in (-1, 1): m.ball(.253 * s, y - .03, -.01, .03, .042, .028, "skin", seg=5, rings=4)


def hair(m, y, line=.35, part=.35, long=False, colour="hair", seg=18, rings=12, side=-.35):
    """A cap of hair. Vertices over the face go in under the skin, so the edge is smooth. part: where the fringe opens."""
    def shape(v):
        angle = math.degrees(math.atan2(v.x, v.z))
        edge = line + .22 * math.exp(-((angle - 60 * part) / 22) ** 2)
        width = 62
        if abs(angle) > width: edge = side if not long else -.85
        if abs(angle) > 105: edge = -.55 if not long else -1.2
        lock = .018 * math.cos(math.radians(angle * 9)) if v.y < .85 else 0
        k = 1 + lock * (1 - abs(v.y))
        if v.y < edge: k = .86
        out = [v.x * k, v.y * k, v.z * k]
        if long and v.y < 0 and k > .9: out = [v.x * 1.04 + .25 * v.x * -v.y, v.y * 1.12, v.z * 1.0]
        return out
    m.ball(0, y + .02, -.014, .279, .258, .256, colour, seg=seg, rings=rings, shape=shape)


def arm(m, sleeve, top=0.0, length=.33, out=.03, sleeve_colour=None):
    """Origin at the shoulder, hangs down. out: how far the hand is from the body."""
    s = 1 if out > 0 else -1
    if sleeve_colour: m.limb((0, top - .005, 0), (out * .45, top - .13, 0), .058, .072, sleeve_colour, seg=7)
    m.limb((out * .4, top - .12, 0), (out, top - length + .05, .01), .043, .044, "skin", seg=6)
    m.ball(out * 1.05, top - length + .01, .014, .052, .058, .055, "skin", seg=7, rings=5)
    m.ball(out * 1.05 - .035 * s, top - length + .03, .05, .02, .028, .02, "skin", seg=5, rings=3)


def regulars():
    """Four neighbours with their own clothes and hat: design/gdd/regular-customers.md, core rule 1. Each is a body, two
    arms and a head, in the same places as an ordinary customer. Everything is in the common palette."""
    def person(name, shirt, arm_length=.36):
        body = model("char_regular_%s" % name)
        for side, s in (("left", -1), ("right", 1)):
            m = model("char_regular_%s_arm_%s" % (name, side))
            arm(m, None, length=arm_length, out=.03 * s)
            m.limb((0, -.005, 0), (.02 * s, -.13 if name == "be_ti" else -.2, 0), .062, .076, shirt, seg=7)
        head = model("char_regular_%s_head" % name)
        skull(head, .215)
        face(head, .185)
        return body, head

    # Cô Ba: a two-piece suit with flowers, and a palm-leaf hat.
    body, head = person("co_ba", "teal_shirt")
    body_of(body, "teal_shirt", "teal_shirt", "straw_dark")
    body.lathe([(.1, .87), (.115, .895), (.09, .91)], "teal_soft", seg=10, sz=.9)
    for angle, y, r in ((-50, .5, .226), (20, .44, .234), (65, .62, .206), (-15, .68, .194), (125, .5, .226), (180, .62, .206), (230, .46, .232), (290, .7, .19)):
        a = math.radians(angle)
        body.ball(r * math.sin(a), y, .84 * r * math.cos(a), .036, .036, .014, "teal_soft", seg=5, rings=3, rot=(0, angle, 0))
    hair(head, .215, line=.3, part=0, colour="hair_grey", seg=14, rings=9)
    head.ball(0, .15, -.25, .1, .09, .075, "hair_grey", seg=8, rings=5)
    head.lathe([(.43, .325), (.436, .338), (.3, .43), (.16, .535), (.03, .615), (0, .62)], "straw", seg=18, crease=60)
    head.lathe([(0, .53), (.2, .46), (.425, .325)], "straw_dark", seg=18, crease=60)
    for r, y in ((.345, .4), (.225, .487), (.11, .567)): head.lathe([(r + .008, y - .008), (r + .004, y + .012)], "straw_dark", seg=18)

    # Chú Tư: a jacket with a zip, and a helmet with a visor.
    body, head = person("chu_tu", "indigo_shirt")
    body_of(body, "indigo_shirt", "pants", "shoe")
    body.lathe([(.243, .37), (.245, .43)], "indigo_soft", seg=12, sz=.84)
    body.lathe([(.12, .85), (.135, .9), (.1, .925)], "indigo_soft", seg=10, sz=.9)
    body.box(0, .62, .172, .022, .46, .02, "indigo_soft", r=0, rot=(-14, 0, 0))
    def dome(v):
        k = 1.0 if v.y > (-.1 if v.z > .35 else -.55) else .78
        return (v.x * k, v.y * k, v.z * k)
    head.ball(0, .245, -.02, .3, .27, .29, "helmet_blue", seg=16, rings=10, shape=dome)
    head.lathe([(.302, 0), (.313, .016), (.302, .034)], "white", 0, .27, -.02, seg=16, sz=.97)
    head.lathe([(.302, .3), (.31, .375), (.285, .43)], "visor", 0, 0, -.012, seg=10, arc=(-62, 62), crease=80, both=True)

    # Ông Sáu: striped night clothes, a white moustache, and a wool hat with a ball on top.
    body, head = person("ong_sau", "leaf_shirt")
    body_of(body, "leaf_shirt", "leaf_shirt", "straw_dark")
    for y, r in ((.44, .239), (.56, .223), (.68, .2)): body.lathe([(r, y), (r - .003, y + .035)], "leaf_soft", seg=12, sz=.84)
    body.lathe([(.1, .87), (.118, .895), (.09, .92)], "leaf_soft", seg=10, sz=.9)
    hair(head, .215, line=.6, part=0, colour="hair_grey", seg=14, rings=9)
    for s in (-1, 1): head.limb((.012 * s, .148, .242), (.062 * s, .134, .226), .019, .012, "hair_grey", seg=5)
    head.lathe([(.283, .285), (.296, .3), (.296, .355), (.283, .37)], "wool_dark", 0, 0, -.014, seg=16, sz=.93)
    head.lathe([(.283, .36), (.262, .43), (.18, .5), (.07, .535), (0, .54)], "wool", 0, 0, -.014, seg=16, sz=.93, crease=80)
    head.ball(0, .57, -.014, .075, .07, .075, "white", seg=9, rings=6)

    # Bé Tí: a T-shirt with a star, short trousers, a school bag, and a cap with a paper windmill.
    body, head = person("be_ti", "plum_shirt")
    body_of(body, "plum_shirt", "navy", "shoe")
    for s in (-1, 1): body.lathe([(.079, .1), (.088, .2)], "skin", .098 * s, 0, 0, seg=8)
    body.lathe([(.1, .87), (.118, .895), (.09, .92)], "plum_soft", seg=10, sz=.9)
    body.ball(0, .6, .186, .055, .055, .016, "cap", seg=5, rings=3, rot=(-16, 0, 0))
    body.box(0, .62, -.235, .27, .3, .13, "cap", r=.045)
    body.box(0, .55, -.305, .17, .12, .035, "orange", r=.014, seg=1)
    for s in (-1, 1): body.tube([(.12 * s, .77, .115), (.125 * s, .85, .02), (.115 * s, .8, -.17)], .018, "orange", seg=4)
    hair(head, .215, line=.24, part=.1, colour="hair", seg=16, rings=10)
    head.lathe([(.29, .3), (.292, .33), (.268, .42), (.18, .485), (.06, .51), (0, .512)], "cap", 0, 0, -.014, seg=16, sz=.94, crease=80)
    head.box(0, .312, .3, .33, .024, .2, "orange", r=.011, rot=(10, 0, 0))
    head.tube([(.0, .49, -.03), (.0, .69, -.03)], .011, "straw_dark", seg=5)
    m = model("char_regular_be_ti_windmill")  # Turns around z.
    for i, colour in enumerate(("red", "yellow", "pink", "white")):
        a = math.radians(90 * i + 20)
        c, s = math.cos(a), math.sin(a)
        turn = lambda x, y, z: (x * c - y * s, x * s + y * c, z)
        m.sheet([turn(0, 0, .0), turn(.17, .0, .012), turn(.15, .11, .03)], colour, both=True)
        m.sheet([turn(0, 0, .0), turn(.15, .11, .03), turn(.05, .085, .045)], colour, both=True)
    m.ball(0, 0, .04, .022, .022, .018, "orange", seg=6, rings=4)


def funny():
    """The big things of the eight funny guests: design/gdd/funny-customers.md. Each has one purple detail and at most 600
    triangles. The guest is an ordinary customer. The origin is where the thing turns, see FunnyLook.Place."""
    # A hen that sits on the head. Its origin is under it.
    m = model("prop_fun_chicken")
    def plump(v): return (v.x, v.y * (1 if v.y > 0 else .8), v.z * (1.0 + .12 * v.y))
    m.ball(0, .2, -.02, .25, .23, .3, "hen", seg=11, rings=6, shape=plump)
    m.ball(0, .46, .17, .135, .15, .135, "hen", seg=9, rings=5)
    for s in (-1, 1):
        m.ball(.235 * s, .21, -.05, .055, .12, .17, "hen_shade", seg=7, rings=4, rot=(-14, 0, 0))
        m.ball(.066 * s, .49, .285, .021, .027, .012, "ink", seg=5, rings=3)
        m.ball(.085 * s, .315, .275, .085, .055, .035, "funny", seg=6, rings=4, rot=(0, 0, 20 * s))
    m.ball(0, .315, .3, .032, .032, .028, "funny_dark", seg=5, rings=3)
    for i, a in enumerate((-20, 0, 20)):
        m.ball(.09 * (i - 1), .36, -.29, .045, .15, .06, "hen_shade" if i != 1 else "hen", seg=6, rings=3, rot=(-32, 0, -a))
    for z, y, r in ((.235, .605, .04), (.17, .635, .05), (.105, .605, .042)): m.ball(0, y, z, .022, r, r, "red", seg=5, rings=3)
    m.lathe([(.045, 0), (.03, .05), (0, .095)], "orange", 0, .455, .285, seg=5, rot=(94, 0, 0))
    m.ball(0, .395, .315, .02, .038, .016, "red", seg=5, rings=3)

    # Stilts. The origin is between the feet, 0.65 metres over the floor.
    m = model("prop_fun_stilts")
    for s in (-1, 1):
        m.tube([(.2 * s, .36, .0), (.16 * s, -.61, .02)], [.034, .042], "funny", seg=7)
        m.lathe([(0, 0), (.062, .004), (.058, .05), (.042, .075)], "ink", .16 * s, -.65, .02, seg=8)
        m.box(.125 * s, -.028, .04, .19, .05, .26, "wood", r=.018, seg=1)
        for y in (.13, .27): m.lathe([(.112, 0), (.118, .02), (.112, .04)], "straw", .115 * s, y, 0, seg=8)
        for y in (-.2, -.4): m.lathe([(.043, 0), (.046, .02), (.043, .04)], "funny_dark", (.17 if y > -.3 else .165) * s, y, .012, seg=8)

    # Five balloons, tied to the back.
    m = model("prop_fun_balloons")
    def drop(v): return (v.x * (1 + .1 * v.y), v.y, v.z * (1 + .1 * v.y))
    for x, y, z, r, colour, seg in ((0, 1.42, -.02, .31, "funny", 10), (-.4, 1.2, .06, .23, "red", 9), (.4, 1.24, .05, .24, "yellow", 9),
                                    (-.3, 1.68, -.06, .22, "blue", 9), (.31, 1.72, -.05, .21, "pink", 9)):
        m.ball(x, y, z, r, r * 1.14, r, colour, seg=seg, rings=5, shape=drop)
        m.ball(x - .4 * r, y + .5 * r, z + .72 * r, r * .13, r * .19, r * .08, "white_plain", seg=4, rings=2, rot=(0, -25, 25))
        m.tube([(0, -.02, 0), (x * .35, (y - r) * .55, z * .5), (x, y - r * 1.12, z)], .008, "paper", seg=3)
    m.box(0, -.02, -.005, .16, .07, .05, "straw_dark", r=.015, seg=1)

    # A long pillow across the back, so both ends are seen from the front.
    m = model("prop_fun_pillow")
    tilt = (0, 0, -38)
    m.lathe([(0, -.82), (.09, -.81), (.15, -.74), (.17, -.6)], "white", seg=12, crease=80, rot=tilt)
    m.lathe([(.175, -.62), (.19, -.58), (.185, -.2), (.192, 0), (.185, .2), (.19, .58), (.175, .62)], "funny", seg=12, crease=80, rot=tilt)
    m.lathe([(.17, .6), (.15, .74), (.09, .81), (0, .82)], "white", seg=12, crease=80, rot=tilt)
    for y in (-.6, .6): m.lathe([(.19, y - .025), (.202, y), (.19, y + .025)], "funny_dark", seg=12, rot=tilt)
    for s in (-1, 1): m.tube([(.12 * s, .16, .16), (.15 * s, .1, .3), (.14 * s, -.2, .35), (.12 * s, -.36, .17)], .016, "straw", seg=4)

    # A wardrobe on the back, with its doors to the front.
    m = model("prop_fun_wardrobe")
    m.box(0, .98, 0, .98, 1.42, .4, "wood_light", r=.03, seg=1)
    m.box(0, 1.71, .0, 1.08, .085, .47, "wood", r=.025, seg=1)
    m.box(0, .27, .0, 1.04, .075, .44, "wood", r=.02, seg=1)
    for s in (-1, 1):
        m.box(.235 * s, .99, .205, .445, 1.28, .04, "funny", r=.014, seg=1)
        for y in (.72, 1.33): m.box(.235 * s, y, .228, .33, .48, .012, "funny_dark", r=0)
        m.ball(.05 * s, 1.02, .24, .024, .024, .02, "gold", seg=6, rings=4)
        for z in (-.13, .13): m.lathe([(.03, 0), (.042, .12)], "wood_dark", .41 * s, .13, z, seg=6)
        m.tube([(.14 * s, .82, .24), (.15 * s, .87, .36), (.15 * s, .7, .5), (.14 * s, .5, .26)], .02, "straw", seg=4)
    m.ball(0, 1.785, .06, .14, .05, .05, "gold", seg=8, rings=4)

    # An umbrella for three. The pole is the origin, so it closes around it.
    m = model("prop_fun_umbrella")
    rim = [(.98, 1.56), (.86, 1.69), (.6, 1.84), (.3, 1.93), (0, 1.96)]
    m.lathe(rim, "funny", seg=12, crease=30)
    m.lathe([(r * .985, y - .02) for r, y in rim][::-1], "funny_dark", seg=12, crease=30)
    for i in range(12):
        a = math.radians(30 * i)
        m.ball(.985 * math.sin(a), 1.555, .985 * math.cos(a), .022, .022, .022, "yellow", seg=4, rings=2)
    m.tube([(0, .42, 0), (0, 1.95, 0)], .02, "wood_dark", seg=6)
    m.tube([(0, .44, 0), (0, .36, .01), (0, .33, .05), (0, .36, .1)], .026, "yellow", seg=5)
    m.lathe([(.03, 1.95), (.022, 2.0), (0, 2.04)], "yellow", seg=6)

    # A bush with legs. The front of the belly stays free, for the goods are there.
    m = model("prop_fun_bush")
    def leafy(k):
        def shape(v):
            bump = 1 + .075 * math.sin(7.3 * v.x + k) * math.sin(6.1 * v.y + 2 * k) * math.sin(6.7 * v.z + 1.3 * k) * 2
            return (v.x * bump, v.y * bump, v.z * bump)
        return shape
    m.ball(0, .2, -.02, .44, .4, .37, "bush", seg=12, rings=7, shape=leafy(1))
    for s in (-1, 1):
        m.ball(.33 * s, -.06, -.1, .26, .28, .26, "bush_dark", seg=8, rings=5, shape=leafy(2 + s))
        m.ball(.09 * s, .2, .345, .058, .066, .03, "white_plain", seg=7, rings=3)
        m.ball(.09 * s, .195, .372, .028, .036, .016, "ink", seg=6, rings=3)
    m.ball(.14, .5, -.03, .2, .15, .19, "bush_light", seg=7, rings=4, shape=leafy(4))
    m.tube([(-.1, .5, .02), (-.12, .72, .03)], .014, "leaf_dark", seg=4)
    for i in range(5):
        a = math.radians(72 * i)
        m.ball(-.12 + .075 * math.sin(a), .73 + .075 * math.cos(a), .05, .052, .052, .024, "funny", seg=4, rings=2)
    m.ball(-.12, .73, .068, .04, .04, .026, "yellow", seg=6, rings=3)

    # The head of a lion for the lunar new year, over the real one.
    m = model("prop_fun_lion")
    m.box(0, .33, -.02, .74, .52, .6, "lion", r=.15, seg=2, crease=60)
    m.box(0, .08, .1, .56, .07, .46, "lion", r=0, rot=(10, 0, 0))
    m.box(0, .165, .275, .5, .1, .06, "ink", r=0)
    m.box(0, .215, .3, .46, .035, .05, "white_plain", r=0)
    m.ball(0, .3, .33, .085, .06, .05, "yellow", seg=6, rings=3)
    for s in (-1, 1):
        m.ball(.185 * s, .42, .285, .115, .12, .06, "white_plain", seg=8, rings=4)
        m.ball(.175 * s, .41, .34, .052, .06, .022, "ink", seg=6, rings=3)
        m.box(.19 * s, .57, .29, .24, .05, .07, "yellow", r=0, rot=(0, 0, 14 * s))
        m.ball(.4 * s, .52, -.04, .05, .11, .09, "yellow", seg=5, rings=3, rot=(0, 0, -28 * s))
    for i in range(9):
        a = math.radians(-128 + 32 * i)
        m.ball(.41 * math.sin(a), .33 + .32 * math.cos(a), .1, .105, .105, .06, "funny", seg=5, rings=3)
    m.lathe([(.06, 0), (.035, .08), (0, .15)], "gold", 0, .58, .1, seg=6)
    m.ball(0, .61, .27, .05, .05, .045, "gold", seg=5, rings=3)


# In the order of the art bible, "Màu áo khách thường".
SHIRTS = ("C9D977", "9FD173", "73CED1", "8D8DEB", "E68AE3")


def people():
    m = model("char_shopkeeper")
    body_of(m, "shirt", "pants", "shoe")
    # The apron goes all the way around, for the camera often sees the back.
    m.lathe([(.262, .285), (.27, .3), (.262, .42), (.236, .56), (.222, .6), (.205, .605)], "orange", seg=14, sz=.88, crease=80)
    m.lathe([(.243, .565), (.243, .605), (.222, .612)], "orange_dark", seg=14, sz=.88)
    m.lathe([(.222, .59), (.202, .7), (.172, .8), (.15, .803)], "orange", seg=6, sz=.92, arc=(-48, 48), crease=80)
    m.box(0, .44, .222, .19, .085, .02, "orange_dark", r=.012, rot=(-9, 0, 0))
    for s in (-1, 1):
        m.tube([(.115 * s, .79, .115), (.12 * s, .85, .05), (.1 * s, .85, -.04), (.02 * s, .6, -.19)], .017, "orange_dark", seg=4)
        m.ball(.062 * s, .6, -.222, .058, .038, .024, "orange_dark", seg=6, rings=4, rot=(0, 0, 18 * s))
        m.box(.03 * s, .52, -.232, .032, .13, .016, "orange_dark", r=.006, rot=(8, 0, 14 * s))
    m.ball(0, .6, -.23, .024, .024, .022, "orange", seg=6, rings=4)
    # The checked scarf of the south, around the neck and down the front.
    def check(c): return "ink" if (int(math.degrees(math.atan2(c.x, c.z)) // 22.5) + int(c.y * 34)) % 2 else "white_plain"
    m.lathe([(.125, .8), (.185, .815), (.178, .845), (.13, .875)], check, seg=16, sz=.95, crease=80)
    for s in (-1, 1):
        for i in range(6):
            for j in range(2):
                x, y = (.03 + .036 * j + .006 * i) * s, .82 - .034 * i
                z = .185 + .012 * i
                m.sheet([(x - .018, y, z), (x + .018, y, z), (x + .018 + .006 * s, y - .034, z + .012), (x - .018 + .006 * s, y - .034, z + .012)],
                        "ink" if (i + j) % 2 else "white_plain", facing=(0, .3, 1))
    skull(m, 1.13)
    face(m, 1.1)
    hair(m, 1.13, line=.34, part=.35)
    m.ball(0, 1.43, -.085, .135, .115, .13, "hair", seg=12, rings=8)
    m.lathe([(.07, 0), (.082, .014), (.07, .028)], "orange", 0, 1.352, -.07, seg=10, rot=(-14, 0, 0))
    for name, s in (("left", -1), ("right", 1)):
        # Its middle is the origin: the view turns it there.
        arm(model("char_shopkeeper_arm_" + name), None, top=.19, length=.37, out=.055 * s, sleeve_colour="shirt")

    m = model("char_customer")
    body_of(m, None, "pants", "shoe")
    # Each customer is four meshes and no more: every mesh is one draw. The shirt is "white_plain", and each shirt has its
    # own palette with another colour in that square.
    torso(m, "white_plain")
    m.lathe([(.1, .87), (.118, .895), (.09, .92)], "white_plain", seg=10, sz=.9)
    for name, s in (("left", -1), ("right", 1)):
        m = model("char_customer_arm_" + name)
        arm(m, None, length=.36, out=.03 * s)
        m.limb((0, -.005, 0), (.014 * s, -.13, 0), .06, .074, "white_plain", seg=7)
    for i, colour in enumerate(("hair", "hair_light", "ink")):
        m = model("char_customer_head_%d" % i)
        skull(m, .215)
        face(m, .185)
        if i == 0: hair(m, .215, line=.36, part=-.4, colour="hair")
        if i == 1: hair(m, .215, line=.2, part=.1, long=True, colour="hair_light")
        if i == 2:
            hair(m, .215, line=.44, part=.5, colour="hair")
            m.ball(.03, .465, .03, .11, .045, .1, "hair", seg=9, rings=5)

    regulars()
    funny()

    m = model("prop_paper_bag")
    m.box(0, -.165, 0, .24, .33, .17, "carton_light", r=.012, seg=1)
    m.box(0, -.0, 0, .2, .012, .13, "wood_dark", r=0)
    for z in (-.05, .05): m.tube([(-.05, -.01, z), (-.045, .06, z), (.045, .06, z), (.05, -.01, z)], .008, "carton", seg=4)

    m = model("char_courier")
    # The motorbike.
    for z in (.54, -.5):
        m.lathe([(.12, -.045), (.2, -.05), (.225, -.025), (.225, .025), (.2, .05), (.12, .045)], "tyre", 0, .225, z, seg=14, rot=(0, 0, 90))
        m.lathe([(.0, -.04), (.13, -.035), (.13, .035), (0, .04)], "steel", 0, .225, z, seg=10, rot=(0, 0, 90))
    m.box(0, .33, -.02, .2, .13, .62, "bike", r=.05)
    m.box(0, .47, -.32, .23, .17, .5, "bike", r=.07)
    m.box(0, .6, -.2, .22, .08, .56, "bike_dark", r=.035)
    m.box(0, .53, .36, .3, .42, .09, "bike", r=.04, rot=(-14, 0, 0))
    m.ball(0, .8, .36, .1, .1, .09, "bike", seg=10, rings=6)
    m.ball(0, .8, .435, .055, .055, .03, "lamp", seg=8, rings=5)
    m.ball(0, .42, .55, .075, .06, .19, "bike", seg=8, rings=5)
    m.tube([(0, .3, .5), (0, .8, .36)], .03, "steel_dark", seg=6)
    m.tube([(-.28, .87, .28), (-.12, .86, .35), (.12, .86, .35), (.28, .87, .28)], .02, "bike_dark", seg=6)
    m.box(0, .64, -.6, .44, .035, .44, "steel_dark", r=.012, seg=1)
    m.tube([(.14, .26, -.1), (.15, .24, -.65)], [.03, .042], "steel", seg=7)
    # The driver.
    for s in (-1, 1):
        m.limb((.1 * s, .68, -.12), (.15 * s, .6, .16), .085, .075, "pants", seg=8)
        m.limb((.15 * s, .58, .16), (.13 * s, .4, .12), .07, .055, "pants", seg=8)
        m.ball(.13 * s, .36, .16, .06, .05, .1, "shoe", seg=8, rings=5)
        m.limb((.2 * s, 1.0, -.08), (.25 * s, .88, .08), .062, .055, "courier", seg=8)
        m.limb((.25 * s, .88, .08), (.25 * s, .89, .24), .045, .042, "skin", seg=7)
        m.ball(.25 * s, .895, .27, .05, .045, .05, "skin", seg=7, rings=5)
    m.lathe([(0, .64), (.17, .645), (.2, .7), (.19, .86), (.15, 1.0), (.08, 1.1), (0, 1.1)], "courier", 0, 0, -.1, seg=12, sz=.86, crease=80)
    m.lathe([(.203, .8), (.196, .85)], "helmet", 0, 0, -.1, seg=12, sz=.88)
    m.ball(0, 1.28, -.08, .215, .2, .2, "skin", seg=14, rings=8)
    for s in (-1, 1): m.ball(.078 * s, 1.265, .115, .019, .027, .012, "ink", seg=7, rings=4)
    m.tube([(-.022, 1.2, .112), (0, 1.192, .116), (.022, 1.2, .112)], .0055, "brick", seg=4)
    def dome(v):
        k = 1.0 if v.y > (-.05 if v.z > .35 else -.45) else .8
        return (v.x * k, v.y * k, v.z * k)
    m.ball(0, 1.325, -.095, .255, .225, .25, "helmet", seg=16, rings=10, shape=dome)
    m.lathe([(.258, 0), (.27, .012), (.258, .03)], "courier", 0, 1.33, -.095, seg=16, sz=.98)
    m.box(0, 1.355, .16, .24, .02, .1, "helmet", r=.009, rot=(12, 0, 0))


# ---------------------------------------------------------------- the shop
def furniture():
    for name, w, d, bw in (("prop_shelf_wide", 1.30, .75, 1.20), ("prop_shelf_small", .97, .68, .88)):
        m = model(name)
        side = w / 2 - .025
        for s in (-1, 1): m.box(side * s, .625, 0, .06, 1.25, d, "wood", r=.022)
        m.box(0, .64, d / 2 - .03, w - .06, 1.2, .05, "wood_dark", r=.01, seg=1)
        for x in (-.25, .25): m.box(x * w, .64, d / 2 - .058, .012, 1.16, .01, "wood", r=0)
        for y in (.18, .65): m.box(0, y, 0, w - .08, .06, d - .04, "wood_light", r=.016)
        for y in (.18, .65): m.box(0, y + .038, -d / 2 + .03, w - .1, .03, .022, "wood", r=.008, seg=1)
        m.box(0, .075, -.01, w - .1, .15, d - .1, "wood_dark", r=.01, seg=1)
        m.box(0, 1.262, .01, w + .05, .05, d + .03, "wood", r=.02)
    # One metre high, because the view stretches it to how full the box is. The round edges are made at a usual height.
    m = model("prop_carton")
    usual = .24
    m.box(0, usual / 2, 0, .42, usual, .42, "carton", r=.016)
    m.v = [v / usual if i % 3 == 1 else v for i, v in enumerate(m.v)]
    for i in range(0, len(m.n), 3):
        x, y, z = m.n[i], m.n[i + 1] * usual, m.n[i + 2]
        size = math.sqrt(x * x + y * y + z * z) or 1
        m.n[i:i + 3] = [x / size, y / size, z / size]
    m = model("prop_carton_lid")
    m.box(0, 0, 0, .435, .016, .435, "carton_light", r=.007)
    m = model("prop_carton_flap")  # Hangs on its edge at z = 0.
    m.box(0, 0, -.11, .415, .014, .22, "carton_light", r=.006, seg=1)
    m = model("prop_carton_inside")
    m.box(0, 0, 0, .39, .004, .39, "wood_dark", r=0)

    m = model("prop_sign")  # One metre each way: the scene scales it.
    m.box(0, 0, 0, 1, 1, 1, "white_plain", r=0)

    m = model("prop_counter")  # Origin of the counter group; its middle is (.2, .97).
    m.box(.2, .43, .98, 2.86, .8, .6, "wood", r=.03)
    m.box(.2, .05, .98, 2.78, .1, .54, "wood_dark", r=.01, seg=1)
    m.box(.93, .5, .54, 1.12, .6, .02, "paper", r=.008, seg=1, rot=(26, 0, 0))
    m.text("MAI\nBÁN CHỊU", .93, .508, .522, .31, "sign_red", rot=(26, 0, 0))
    for z, f in ((.675, -1), (1.285, 1)):
        for i in range(4): m.box(-.87 + .713 * i, .46, z, .6, .52, .02, "wood_light", r=.009, seg=1)
    m.box(.2, .87, .97, 3.0, .07, .76, "wood_light", r=.03)
    m.box(.2, .9, .97, 2.9, .02, .66, "carton_light", r=.008, seg=1)
    # Jars of sweets and a small calendar stand on the free end.
    for x, z, c, h in ((1.18, 1.1, "pink", .24), (1.42, 1.12, "yellow", .28), (1.4, .86, "red", .2)):
        m.lathe([(0, 0), (.08, 0), (.095, .02), (.095, h * .7)], c, x, .91, z, seg=12)
        m.lathe([(.096, h * .7), (.09, h * .88), (.065, h)], "jar", x, .91, z, seg=12)
        m.lathe([(.075, h), (.075, h + .035), (.02, h + .05), (0, h + .05)], "wood_dark" if c != "red" else "gold", x, .91, z, seg=12)
    m = model("prop_register")  # Origin on the counter top, in the middle of the drawer.
    m.box(0, .14, .01, .46, .16, .36, "steel_dark", r=.03)
    m.box(0, .25, -.06, .4, .14, .16, "till", r=.03, rot=(28, 0, 0))
    m.box(0, .285, -.09, .26, .012, .09, "screen", r=.004, seg=1, rot=(28, 0, 0))
    for i in range(12):
        m.box(-.11 + .073 * (i % 4), .232 - .017 * (i // 3 % 3), .075 + .04 * (i // 4), .05, .02, .028,
              ("plastic", "plastic", "orange", "plastic")[i % 4], r=0)
    m.box(-.15, .3, .1, .1, .09, .012, "white", r=.004, seg=1, rot=(-12, 0, 0))
    m = model("prop_till_drawer")
    m.box(0, 0, 0, .42, .085, .35, "till", r=.018)
    m.box(0, 0, -.177, .1, .022, .02, "steel", r=.006, seg=1)
    m.box(0, 0, .177, .1, .022, .02, "steel", r=.006, seg=1)
    m = model("prop_scanner")
    m.box(0, 0, 0, .3, .045, .26, "till", r=.018)
    m.box(0, .024, 0, .22, .01, .17, "screen", r=.004, seg=1)

    m = model("prop_computer")  # Origin of the computer group. The screen looks along +x.
    x, z = -1.1, .1
    m.box(x, .68, z, .6, .06, .96, "wood_light", r=.024)
    for s in (-1, 1): m.box(x, .33, z + .43 * s, .5, .66, .055, "wood", r=.02)
    m.box(x - .2, .45, z, .04, .4, .84, "wood_dark", r=.01, seg=1)
    m.box(x + .02, .56, z + .24, .46, .16, .34, "wood", r=.02)
    m.ball(x + .26, .56, z + .24, .018, .018, .018, "gold", seg=6, rings=4)
    m.box(-1.16, .735, z, .26, .05, .3, "plastic_dark", r=.02)
    m.box(-1.2, .98, z, .26, .42, .5, "plastic", r=.05)
    m.box(-1.33, .97, z, .16, .32, .36, "plastic_dark", r=.05)
    m.box(-1.068, .995, z, .03, .31, .4, "ink", r=.012, seg=1)
    m.box(-1.055, .995, z, .02, .27, .36, "screen", r=.01, seg=1)
    for i, (h, c) in enumerate(((.05, "orange"), (.02, "white_plain"), (-.02, "white_plain"), (-.06, "white_plain"))):
        m.box(-1.043, .995 + h + .03, z - .05 + (.05 if i == 0 else 0), .006, .022, .2 if i == 0 else .14, c, r=0)
    m.box(-1.06, .81, z + .17, .012, .02, .03, "leaf", r=0)
    m.box(-.94, .725, z - .02, .15, .03, .42, "plastic", r=.012)
    for i in range(3): m.box(-.98 + .042 * i, .744, z - .02, .028, .012, .37, "white", r=.004, seg=1)
    m.ball(-.94, .73, z + .3, .045, .025, .03, "plastic", seg=8, rings=5)
    potted(m, -1.12, .71, z - .39, .5)


def potted(m, x, y, z, k, colour="pot_clay", kind=0):
    """A plant in a pot, about k metres high for k = 1."""
    m.lathe([(0, 0), (.13 * k, 0), (.18 * k, .24 * k), (.2 * k, .245 * k), (.2 * k, .29 * k), (.165 * k, .29 * k), (.16 * k, .25 * k), (0, .25 * k)],
            lambda c: "soil" if math.hypot(c.x - x, c.z - z) < .12 * k and c.y > y + .2 * k else colour, x, y, z, seg=10)
    count = 9
    for i in range(count):
        a = i * 137.5
        reach, high = (.17 + .1 * (i % 3) / 2) * k, (.62 - .035 * i + .08 * (i % 2)) * k
        leaf(m, x, y + .26 * k, z, a, reach, high, k, ("leaf", "leaf_light", "leaf_dark")[i % 3])


def leaf(m, x, y, z, angle, reach, high, k, colour):
    a = math.radians(angle)
    way = (math.sin(a), math.cos(a))
    m.tube([(x, y, z), (x + way[0] * reach * .5, y + high * .6, z + way[1] * reach * .5)], .009 * k, "leaf_dark", seg=3)
    m.ball(x + way[0] * reach, y + high * .72, z + way[1] * reach, .075 * k, .022 * k, .15 * k, colour, seg=5, rings=4,
           rot=(-38 + 60 * (reach / k - .17), angle, 0))


def room(big=False):
    m = model("env_room_2" if big else "env_room")
    # Back wall with a painted lower part, as old shops have it.
    m.box(.5, 1.3, 3.32, 9.1, 2.6, .14, "cream", r=.03, shade=(-1.0, 2.6))
    m.box(.5, .48, 3.245, 8.96, .96, .03, "moss", r=.008, seg=1)
    m.box(.5, .98, 3.235, 8.96, .05, .05, "moss_dark", r=.015, seg=1)
    m.box(.5, 2.6, 3.31, 9.16, .1, .24, "cream_dark", r=.035)
    m.box(.5, .05, 3.22, 8.96, .1, .05, "terra", r=.012, seg=1)
    # The low part of the walls, the only one with a shadow. house_of_the_shop puts the rest on top.
    for x, a, b in ((-8.55 if big else -4.05, -3.64, 3.3), (5.05, -3.64, -.58), (5.05, .33, 3.3)):
        z, d, f = (a + b) / 2, b - a, 1 if x < 0 else -1
        m.box(x, .45, z, .15, .92, d, "cream", r=0, shade=(-1.0, 2.6))
        m.box(x + .078 * f, .46, z, .03, .92, d - .04, "moss", r=0)
        m.box(x + .092 * f, .05, z, .03, .1, d - .04, "terra", r=.008, seg=1)
    for a, b in ((-8.55 if big else -4.05, .4), (2.9, 5.05)):
        x, w = (a + b) / 2, b - a
        m.box(x, .18, -3.57, w, .36, .15, "cream", r=.03, shade=(-.3, .5))
        m.box(x, .37, -3.57, w + .04, .06, .22, "cream_dark", r=.025)
        m.box(x, .09, -3.655, w - .06, .18, .03, "moss", r=.008, seg=1)
        m.box(x, .05, -3.485, w - .1, .1, .03, "terra", r=.008, seg=1)
    front_door(m)
    house_of_the_shop(big)
    m.box(.5, .015, -3.46, 9.1, .07, .2, "steel", r=.025)
    if big: wing(m)
    # The small door to the alley.
    m.box(5.05, .012, -.125, .24, .05, .72, "steel", r=.012, seg=1)
    # On the back wall: calendar, strips of small bags, a clock, a shrine shelf for the god of the soil.
    m.box(-3.42, 1.74, 3.225, .52, .72, .025, "paper", r=.008, seg=1)
    m.box(-3.42, 1.92, 3.208, .46, .3, .012, "screen", r=0)
    m.box(-3.42, 1.83, 3.202, .46, .1, .012, "leaf", r=0)
    m.box(-3.36, 1.9, 3.196, .16, .1, .012, "red", r=0)
    m.box(-3.42, 2.1, 3.21, .54, .045, .03, "red", r=.01, seg=1)
    for i in range(12): m.box(-3.6 + .12 * (i % 4), 1.68 - .09 * (i // 4), 3.208, .07, .045, .008, "red" if i % 4 == 3 else "cream_dark", r=0)
    # Two neon tubes, as in every shop.
    for x, half in ((-.65, .6), (2.75, .42)):
        m.box(x, 2.44, 3.215, 2 * half + .1, .07, .04, "white", r=.01, seg=1)
        m.lathe([(0, -half), (.024, -half), (.024, half), (0, half)], "tube", x, 2.42, 3.175, seg=8, rot=(0, 0, 90))
    # The name of the shop, on a tin sign that leans over the shelves.
    m.box(-.65, 2.03, 2.98, 4.7, .66, .05, "altar_gold", r=.02, seg=1, rot=(32, 0, 0))
    m.box(-.65, 2.03 + .012, 2.98 - .02, 4.58, .55, .045, "sign_red", r=.012, seg=1, rot=(32, 0, 0))
    m.text("TẠP HÓA ĐẦU HẺM", -.65, 2.03 + .027, 2.98 - .043, .56, "flag_gold", rot=(32, 0, 0), fine=2)
    for k, x in enumerate((3.72, 3.92, 4.12, 4.32)):
        m.box(x, 2.28, 3.21, .025, .05, .05, "steel", r=0)
        for i in range(5):
            m.box(x, 2.12 - .2 * i, 3.2, .15, .165, .045, ("yellow", "blue", "red", "pink")[(k + i // 2) % 4], r=.02, seg=1, rot=(0, 0, 4 * (-1) ** (i + k)))
    m.lathe([(0, .02), (.17, .02), (.2, .035), (.2, 0)], "red", 2.75, 2.0, 3.25, seg=16, rot=(-90, 0, 0))
    m.lathe([(0, .03), (.165, .03), (.165, .02)], "white", 2.75, 2.0, 3.25, seg=16, rot=(-90, 0, 0))
    m.box(2.75, 2.045, 3.205, .016, .09, .01, "ink", r=0)
    m.box(2.785, 2.0, 3.205, .07, .014, .01, "ink", r=0)

    if big: return

    m = model("prop_corner")  # Boards, crates and sacks. Same places as before.
    m.box(1.86, .55, 2.88, .07, 1.1, .7, "wood_light", r=.02, rot=(0, 0, 3))
    m.box(1.95, .5, 2.86, .07, 1.0, .66, "carton", r=.02, rot=(0, 0, 2))
    for i, c in enumerate(("brick", "gold_dark")):
        y = .16 + .31 * i
        m.box(2.2, y, 2.62, .4, .28, .4, c, r=.03, rot=(0, (-3, 2)[i], 0))
    altar(m, 2.19, 2.06)
    def sack(v): return (v.x * (1.12 - .12 * abs(v.y)), v.y, v.z * (1.12 - .12 * abs(v.y)))
    m.ball(-3.7, .26, -3.23, .23, .3, .24, "sack", seg=12, rings=8, shape=sack)
    m.lathe([(.09, .5), (.05, .55), (.1, .62), (0, .6)], "sack", -3.7, 0, -3.23, seg=9)
    m.lathe([(.058, .54), (.064, .555), (.058, .57)], "red", -3.7, 0, -3.23, seg=8)
    m.ball(-3.7, .27, -3.01, .1, .1, .02, "leaf", seg=9, rings=5)


def front_door(m):
    """The way in from the street: two posts, a folding iron gate pushed open to both sides, its rail in the ground, a slope for
    motorbikes and a mat."""
    for x, s in ((.42, 1), (2.88, -1)):
        m.box(x, .3, -3.57, .17, .6, .19, "moss", r=.02)
        for i in range(5):
            bar = x + s * (.115 + .05 * i)
            m.box(bar, .46, -3.57 + .03 * (-1) ** i, .022, .84, .035, "shutter_blue" if i % 2 else "shutter_line", r=.006, seg=1)
        for y in (.14, .78): m.box(x + s * .215, y, -3.57, .25, .03, .03, "steel_dark", r=.008, seg=1)
    m.box(1.65, .012, -3.57, 2.3, .05, .3, "steel", r=.015, seg=1)
    m.box(1.65, .04, -3.57, 2.28, .006, .035, "steel_dark", r=0)
    m.sheet([(.62, .036, -3.72), (2.68, .036, -3.72), (2.78, .024, -4.02), (.52, .024, -4.02)], "steel", facing=(0, 1, 0))
    m.box(1.65, .014, -3.12, 1.15, .022, .5, "leaf_dark", r=.01, seg=1)
    m.box(1.65, .02, -3.12, 1.0, .018, .36, "moss", r=.006, seg=1)


def house_of_the_shop(big):
    """What makes the shop a house. env_sides: the walls at the sides, always there, for they never stand before anything.
    env_front: the wall to the street and the roof, which fade when the shopkeeper is inside. TapHoa/House reads from the
    whole part of u what stays of a piece: 0 nothing, 1 a hint, 2 a clear hint."""
    end, name = (-8.55, "_2") if big else (-4.05, "")
    top, line = 2.6, -3.57
    m = model("env_sides" + name)
    for x, a, b in ((end, -3.64, 3.3), (5.05, -3.64, -.58), (5.05, .33, 3.3)):
        z, d, f = (a + b) / 2, b - a, 1 if x < 0 else -1
        m.box(x, (.91 + top) / 2, z, .15, top - .91, d, "cream", r=0, shade=(-1.0, 2.6))
        m.box(x + .083 * f, .95, z, .03, .06, d - .04, "moss_dark", r=.01, seg=1)
    m.box(5.05, 2.36, -.125, .15, .48, .95, "cream", r=0, shade=(-1.0, 2.6))
    for x in (end, 5.05): m.box(x, top, -.17, .24, .1, 6.98, "cream_dark", r=.03)
    for z in (-.55, .3): m.box(5.05, 1.06, z, .2, 2.12, .1, "moss", r=.02)
    m.box(5.05, 2.12, -.125, .22, .1, .98, "moss_dark", r=.02)
    for x, z, wide in ((end, .9, 1.3), (5.05, 1.75, 1.3)):  # A window on both sides, with green shutters outside.
        m.box(x, 1.72, z, .19, 1.0, wide, "wood", r=.02)
        m.box(x, 1.72, z, .205, .84, wide - .16, "window_dark", r=0)
        m.box(x, 1.72, z, .22, .84, .05, "wood", r=0)
        m.box(x, 1.72, z, .22, .05, wide - .16, "wood", r=0)
        s = -1 if x < 0 else 1
        for k in (-1, 1): m.box(x + .12 * s, 1.72, z + (wide / 2 + .24) * k, .04, .96, .46, "green_shutter", r=.015, seg=1)
    # Inside: a paper with the prices on the right.
    m.box(4.965, 1.75, -2.0, .015, .7, .95, "paper", r=0)
    m.box(4.955, 1.98, -2.0, .012, .16, .85, "red", r=0)
    for i in range(4): m.box(4.955, 1.8 - .1 * i, -2.0 - .08 * (i % 2), .012, .035, .62 - .12 * (i % 2), "ink", r=0)

    m = model("env_front" + name)
    def keep(kind, build):
        first = len(m.uv); build()
        for i in range(first, len(m.uv), 2): m.uv[i] += kind
    wall = lambda a, b, low, high: m.box((a + b) / 2, (low + high) / 2, line, b - a, high - low, .15, "cream", r=0, shade=(-1.0, 2.6))
    holes = ([(-7.7, -5.0, .95, 2.05)] if big else []) + [(-3.3, -.6, .95, 2.05), (3.45, 4.6, 1.05, 2.0)]
    def walls():
        for a, b in ((end, .33), (2.97, 5.05)):
            at = a
            for l, r, low, high in holes:
                if not a < l < b: continue
                wall(at, l, .39, top); wall(l, r, .39, low); wall(l, r, high, top); at = r
            wall(at, b, .39, top)
        wall(.33, 2.97, 2.2, top)
        m.box((end + .33) / 2, .66, line - .085, .33 - end, .54, .03, "moss", r=0)
        m.box((2.97 + 5.05) / 2, .66, line - .085, 5.05 - 2.97, .54, .03, "moss", r=0)
    def frames():
        for x in (.36, 2.94): m.box(x, 1.36, line, .16, 1.62, .2, "moss", r=.02)
        m.box(1.65, 2.17, line, 2.74, .13, .22, "moss_dark", r=.025)
        m.box((end + 5.05) / 2, top, line, 5.05 - end + .1, .1, .22, "cream_dark", r=.03)
        for l, r, low, high in holes:
            for y in (low, high): m.box((l + r) / 2, y, line, r - l + .12, .08, .2, "wood", r=.015, seg=1)
            for x in (l, r): m.box(x, (low + high) / 2, line, .08, high - low, .2, "wood", r=.015, seg=1)
            n = int((r - l) / .19)
            for i in range(1, n): m.box(l + (r - l) * i / n, (low + high) / 2, line, .022, high - low, .022, "steel_dark", r=0)
    def outside():
        # Tiles on two slopes, the ridge along the street, and the walls under its ends.
        x, wide = (end + 5.05) / 2, 5.05 - end + .7
        ridge, low, front, back = 3.75, 2.68, -4.2, 3.95
        mid = (front + back) / 2; half = (back - front) / 2; tilt = math.degrees(math.atan2(ridge - low, half)); long = math.hypot(half, ridge - low)
        for s in (-1, 1): m.wave(x, (ridge + low) / 2, mid + s * half / 2, wide, long + .05, "roof_b", waves=int(wide / .3), high=.045, thick=.06, rot=(tilt * s, 0, 0))
        m.box(x, ridge + .04, mid, wide + .04, .13, .26, "cream_dark", r=.05)
        m.box(x, low - .03, front + .02, wide, .12, .07, "wood_dark", r=.015, seg=1)
        for e in (end, 5.05): m.sheet([(e, top, line), (e, top, 3.3), (e, ridge - .06, mid)], "cream", both=True)
        # The striped cloth over the door.
        for i in range(10):
            m.box(1.65 + .32 * (i - 4.5), 2.3, -4.02, .32, .035, 1.0, "white" if i % 2 else "red", r=0, rot=(20, 0, 0))
            m.box(1.65 + .32 * (i - 4.5), 2.06, -4.49, .32, .2, .03, "white" if i % 2 else "red", r=.01, seg=1)
        # The name of the shop, above the eaves.
        m.box(.5, 3.08, -4.3, 5.4, .84, .07, "altar_gold", r=.02, seg=1, rot=(14, 0, 0))
        m.box(.5, 3.08, -4.325, 5.26, .72, .07, "sign_red", r=.015, seg=1, rot=(14, 0, 0))
        m.text("TẠP HÓA ĐẦU HẺM", .5, 3.09, -4.38, .66, "flag_gold", rot=(14, 0, 0), fine=2)
        for k in (-1, 1): m.box(.5 + 2.2 * k, 2.85, -4.15, .06, .5, .06, "steel_dark", r=0)
        m.text("GẠO  MÌ  NƯỚC NGỌT", (end + .33) / 2 if not big else -1.95, .67, line - .11, .36, "flag_gold")
        m.text("THẺ CÀO", 4.0, .67, line - .11, .36, "flag_gold")
    keep(1, walls); keep(2, frames); keep(0, outside)


def wing(m):
    """The room next door, after the wall was knocked out: the blue wall of the neighbour, a fridge, a hammock, the altar
    of the ancestors, and what is left of the old wall."""
    m.box(-6.3, 1.3, 3.32, 4.6, 2.6, .14, "cream", r=.03, shade=(-1.0, 2.6))
    m.box(-6.3, .48, 3.245, 4.46, .96, .03, "shutter_blue", r=.008, seg=1)
    m.box(-6.3, .98, 3.235, 4.46, .05, .05, "shutter_line", r=.015, seg=1)
    m.box(-6.3, 2.6, 3.31, 4.66, .1, .24, "cream_dark", r=.035)
    m.box(-6.3, .05, 3.22, 4.46, .1, .05, "terra", r=.012, seg=1)
    m.box(-6.3, .015, -3.46, 4.6, .07, .2, "steel", r=.025)
    # The old wall: a low piece behind the computer and a pillar at the back. Bare bricks where it broke.
    m.box(-4.05, .27, -2.74, .15, .56, 1.42, "cream", r=.03, shade=(-.3, .6))
    m.box(-4.05, .57, -2.82, .22, .07, 1.28, "cream_dark", r=.028)
    m.box(-4.05, 1.3, 3.13, .24, 2.6, .28, "cream", r=.03, shade=(-1.0, 2.6))
    for i in range(3): m.box(-4.05 + .012 * (-1) ** i, .1 + .17 * i, -2.02 + .035 * (i % 2), .16, .13, .1, "brick", r=.018, seg=1)
    for i in range(13): m.box(-4.05 + .014 * (-1) ** i, .12 + .185 * i, 2.98 - .03 * (i % 2), .2, .14, .1, ("brick", "roof_b")[i % 3 == 1], r=.018, seg=1)
    m.box(-4.05, 2.44, 3.12, .3, .22, .36, "cream_dark", r=.03)
    fridge(m, -8.12, 2.88)
    hammock(m, -8.1, -.12)
    ancestors(m, -4.6, 3.05)
    # Over the new shelves: a tube, a folk picture of a hen with chicks, and strips of small bags.
    m.box(-6.25, 2.44, 3.215, 1.3, .07, .04, "white", r=.01, seg=1)
    m.lathe([(0, -.6), (.024, -.6), (.024, .6), (0, .6)], "tube", -6.25, 2.42, 3.175, seg=8, rot=(0, 0, 90))
    m.box(-5.62, 1.87, 3.22, .74, .6, .03, "wood", r=.012, seg=1)
    m.box(-5.62, 1.87, 3.2, .64, .5, .02, "paper", r=0)
    m.ball(-5.62, 1.86, 3.19, .15, .1, .014, "brick", seg=10, rings=4)
    m.ball(-5.77, 1.96, 3.188, .055, .055, .012, "gold_dark", seg=8, rings=4)
    m.ball(-5.77, 2.02, 3.186, .03, .022, .01, "red", seg=6, rings=3)
    m.ball(-5.46, 1.93, 3.188, .07, .08, .012, "leaf_dark", seg=7, rings=3)
    for i in range(4): m.ball(-5.82 + .13 * i, 1.7, 3.186, .036, .032, .012, "banana", seg=6, rings=3)
    for k in range(4):
        m.box(-7.36 + .2 * k, 2.28, 3.21, .025, .05, .05, "steel", r=0)
        for i in range(4):
            m.box(-7.36 + .2 * k, 2.12 - .2 * i, 3.2, .15, .165, .045, ("orange", "leaf_light", "blue", "yellow")[(k + i // 2) % 4], r=.02, seg=1, rot=(0, 0, 4 * (-1) ** (i + k)))


def fridge(m, x, z):
    """A cooler with a glass door. It looks to -z."""
    m.box(x, .93, z, .7, 1.78, .62, "sign_red", r=.04)
    m.box(x, .06, z, .6, .12, .5, "steel_dark", r=.01, seg=1)
    m.box(x, 1.6, z - .315, .64, .3, .03, "white", r=.012, seg=1)
    m.text("NƯỚC NGỌT", x, 1.6, z - .333, .165, "sign_red")
    m.box(x, .8, z - .312, .62, 1.24, .02, "screen", r=.01, seg=1)
    for y in (.28, .68, 1.08):
        m.box(x, y - .03, z - .325, .56, .025, .02, "steel", r=0)
        for i in range(5):
            c = (("coffee", "orange", "leaf"), ("leaf_light", "coffee", "yellow"), ("orange", "blue", "coffee"))[int(y * 2.5) % 3][i % 3]
            m.lathe([(0, 0), (.042, 0), (.045, .15), (.02, .2), (.018, .25), (0, .25)], c, x - .21 + .105 * i, y - .015, z - .325, seg=6, sz=.35)
    for s in (-1, 1): m.box(x + .3 * s, .8, z - .325, .04, 1.26, .035, "white", r=.01, seg=1)
    for y in (.17, 1.43): m.box(x, y, z - .325, .62, .04, .035, "white", r=.01, seg=1)
    m.box(x + .25, .85, z - .36, .03, .34, .04, "steel", r=.012, seg=1)
    # A carton and a basket on top.
    m.box(x - .12, 1.92, z + .02, .34, .2, .34, "carton", r=.015, seg=1, rot=(0, 8, 0))


def hammock(m, x, z):
    """The folding steel frame with a net, as in every house. It is as long as three cells."""
    for s in (-1, 1):
        for side in (-1, 1): m.tube([(x + .29 * side, .03, z + .72 * s), (x, .98, z + 1.04 * s)], .024, "plate_blue", seg=6)
        m.tube([(x - .31, .03, z + .72 * s), (x + .31, .03, z + .72 * s)], .024, "plate_blue", seg=6)
        m.tube([(x, .95, z + 1.03 * s), (x, .8, z + .8 * s)], .012, "steel", seg=4)
    m.tube([(x, .06, z - .72), (x, .06, z + .72)], .02, "plate_blue", seg=6)
    n = 10
    def low(t): return .34 + .46 * (2 * t - 1) ** 2
    def wide(t): return .04 + .3 * math.sin(math.pi * t) ** .7 if 0 < t < 1 else .04
    for i in range(n):
        a, b = i / n, (i + 1) / n
        za, zb = z - .82 + 1.64 * a, z - .82 + 1.64 * b
        for s in (-1, 1):  # Two halves: the cloth sags in the middle.
            m.sheet([(x, low(a), za), (x, low(b), zb), (x + wide(b) * s, low(b) + .13 * wide(b) / .34, zb), (x + wide(a) * s, low(a) + .13 * wide(a) / .34, za)],
                    "teal" if i % 2 else "teal_soft", facing=(0, 1, 0), both=True)
    m.ball(x, .46, z + .42, .17, .06, .11, "flower_light", seg=8, rings=5, rot=(-12, 0, 0))  # A small pillow.


def ancestors(m, x, z):
    """The altar of the ancestors, high on the wall. It looks to -z."""
    m.box(x, 1.6, z + .02, .82, .05, .42, "wood_dark", r=.012, seg=1)
    m.box(x, 1.53, z - .16, .78, .1, .03, "altar", r=.01, seg=1)
    for s in (-1, 1): m.box(x + .34 * s, 1.48, z + .08, .04, .2, .26, "wood_dark", r=.01, seg=1)
    m.box(x, 1.98, z + .19, .74, .7, .025, "altar", r=.01, seg=1)
    m.box(x, 1.98, z + .172, .64, .6, .015, "altar_gold", r=0)
    for s in (-1, 1):  # Two pictures of grandparents.
        m.box(x + .15 * s, 1.83, z + .13, .23, .32, .02, "wood_dark", r=.008, seg=1, rot=(-6, 0, 0))
        m.box(x + .15 * s, 1.83, z + .117, .18, .26, .01, "paper", r=0, rot=(-6, 0, 0))
        m.ball(x + .15 * s, 1.865, z + .112, .042, .05, .008, "skin", seg=7, rings=4)
        m.ball(x + .15 * s, 1.905, z + .11, .046, .026, .008, "hair_grey" if s < 0 else "ink", seg=7, rings=4)
        m.ball(x + .15 * s, 1.77, z + .112, .07, .05, .008, "steel_dark" if s < 0 else "plum_shirt", seg=7, rings=4)
        m.lathe([(0, 0), (.022, 0), (.026, .07), (0, .12)], "candle", x + .33 * s, 1.625, z - .06, seg=6)
    m.lathe([(0, 0), (.045, 0), (.062, .075), (0, .065)], "plate_blue", x, 1.625, z - .06, seg=9)
    for k in (-1, 0, 1): m.tube([(x + .012 * k, 1.68, z - .06), (x + .03 * k, 1.86, z - .06)], .005, "candle", seg=3)
    m.lathe([(0, 0), (.06, .0), (.1, .03), (0, .025)], "white", x - .19, 1.625, z - .08, seg=9)
    for k, c in enumerate(("orange", "banana", "dragon", "leaf_light")): m.ball(x - .23 + .04 * (k % 3), 1.675 + .035 * (k == 3), z - .08 + .03 * (k % 2), .035, .033, .033, c, seg=6, rings=4)
    m.lathe([(0, 0), (.025, 0), (.035, .06), (.018, .1), (.02, .11)], "plate_blue", x + .2, 1.625, z - .07, seg=7)
    for k in range(4): m.ball(x + .2 + .035 * (k - 1.5), 1.78 + .025 * (k % 2), z - .07, .028, .028, .028, ("flag_gold", "flower")[k % 2], seg=5, rings=4)


def altar(m, x, z):
    """The little red house on the floor for the god of the soil and the god of wealth. Its open side looks to -z."""
    m.box(x, .05, z, .5, .1, .44, "altar", r=.015, seg=1)
    m.box(x, .4, z + .16, .42, .62, .04, "altar_gold", r=0)
    for s in (-1, 1):
        m.box(x + .215 * s, .39, z + .03, .035, .6, .3, "altar", r=.01, seg=1)
        m.lathe([(.022, .1), (.022, .66), (0, .66)], "altar_gold", x + .215 * s, 0, z - .15, seg=6)
    m.box(x, .7, z + .02, .54, .06, .42, "altar", r=.015, seg=1, rot=(-8, 0, 0))
    m.box(x, .77, z + .1, .38, .1, .06, "altar_gold", r=.03, seg=1)
    m.box(x, .635, z - .15, .42, .07, .02, "altar_gold", r=0)
    # The two gods: round, laughing.
    for s, c in ((-1, "flag_gold"), (1, "sign_red")):
        m.ball(x + .1 * s, .2, z + .05, .075, .09, .07, c, seg=8, rings=5)
        m.ball(x + .1 * s, .33, z + .04, .05, .052, .05, "skin", seg=7, rings=5)
        m.ball(x + .1 * s, .365, z + .05, .052, .03, .05, "ink", seg=6, rings=4)
    # A bowl with incense, fruit, two red lamps.
    m.lathe([(0, 0), (.035, 0), (.045, .05), (0, .045)], "plate_blue", x, .1, z - .12, seg=8)
    for k in (-1, 0, 1): m.tube([(x + .01 * k, .14, z - .12), (x + .025 * k, .27, z - .12)], .005, "candle", seg=3)
    for k, c in enumerate(("orange", "banana", "orange")): m.ball(x - .15 + .05 * k, .13 + .03 * (k == 1), z - .13, .032, .03, .03, c, seg=6, rings=4)
    for s in (-1, 1): m.lathe([(0, 0), (.018, 0), (.022, .06), (0, .1)], "candle", x + .17 * s, .1, z - .17, seg=6)


def house(m, x, z, w, d, h, wall, roof, front=-1, windows=()):
    m.box(x, h / 2, z, w, h, d, wall, r=.06, shade=(-1.2, h))
    m.box(x, h + .02, z, w + .16, .14, d + .16, "cream_dark", r=.05)
    m.wave(x, h + .17, z, w - .3, d - .3, roof, waves=max(4, int(w / .42)), high=.05, thick=.06)
    for i, (wx, wy, side) in enumerate(windows):
        glass = "window_dark" if i % 2 else "window"  # They do not come on at the same time.
        if side == "front":
            zz = z - d / 2
            m.box(wx, wy, zz, .74, .9, .1, "cream_dark", r=.03)
            m.box(wx, wy, zz - .03, .58, .74, .08, glass, r=.01, seg=1)
            for s in (-1, 1): m.box(wx + .43 * s, wy, zz - .07, .34, .84, .04, "green_shutter", r=.015, seg=1, rot=(0, 24 * s, 0))
        else:
            xx = x + side * w / 2
            m.box(xx, wy, wx, .1, .9, .74, "cream_dark", r=.03)
            m.box(xx + .03 * side, wy, wx, .08, .74, .58, glass, r=.01, seg=1)
            for s in (-1, 1): m.box(xx + .07 * side, wy, wx + .43 * s, .04, .84, .34, "green_shutter", r=.015, seg=1, rot=(0, -24 * s * side, 0))


def floor(big=False):
    m = model("env_floor_2" if big else "env_floor")  # Its own texture: one metre for each repeat.
    left = -8.5 if big else -4
    m.sheet([(left, 0, -3.5), (5, 0, -3.5), (5, 0, 3.28), (left, 0, 3.28)], "terra", axis=None)
    if m.n[1] < 0: m.t, m.n = m.t[::-1], [-c for c in m.n]
    m.uv = [c for i in range(0, len(m.v), 3) for c in (m.v[i], m.v[i + 2])]


def chalk(m, x, z):
    """A board of o an quan, drawn on the street: five squares on each side and a half circle at both ends."""
    def line(a, b):
        w = Vector((b[0] - a[0], b[1] - a[1])).normalized() * .014
        m.sheet([(a[0] - w.y, -.013, a[1] + w.x), (b[0] - w.y, -.013, b[1] + w.x), (b[0] + w.y, -.013, b[1] - w.x), (a[0] + w.y, -.013, a[1] - w.x)],
                "white", facing=(0, 1, 0))
    size, half = .3, .75
    for k in (-1, 0, 1): line((x - half, z + size * k), (x + half, z + size * k))
    for i in range(6): line((x - half + size * i, z - size), (x - half + size * i, z + size))
    for s in (-1, 1):
        arc = [(x + s * (half + .3 * math.sin(math.radians(t))), z + .3 * math.cos(math.radians(t))) for t in range(0, 181, 30)]
        for a, b in zip(arc, arc[1:]): line(a, b)
        m.ball(x + s * (half + .13), .01, z, .055, .035, .05, "steel", seg=6, rings=4)
    for i in range(5):
        for k in range(2 + i % 2): m.ball(x - .6 + .3 * i - .05 + .05 * k, 0, z + (.15 if i % 2 else -.15) + .03 * (k % 2), .022, .016, .02, ("leaf_dark", "coffee", "brick")[k], seg=5, rings=3)


def bougainvillea(m, x, y, z, along, hang, count):
    """Pink flowers that fall over an edge. along: how far the edge goes, as (x, z). hang: which way they fall, as (x, z)."""
    for i in range(count):
        t, low = (i * .618) % 1, (i * .37) % 1
        c = "leaf" if i % 5 == 4 else "leaf_dark" if i % 5 == 2 else "flower" if i % 3 else "flower_light"
        k = .085 + .05 * ((i * 7) % 4) / 3
        reach = (.35 + .65 * abs(math.sin(4 * t + 1))) * low
        m.ball(x + along[0] * t + hang[0] * (.02 + .16 * (1 - abs(2 * low - 1))), y + .1 - .95 * reach, z + along[1] * t + hang[1] * (.02 + .16 * (1 - abs(2 * low - 1))),
               k * 1.15, k * .8, k * 1.15, c, seg=5, rings=3, rot=(40 * low, 70 * i, 0))


def bread_cart(m, x, z):
    """The banh mi cart: glass on top, a sign, bread, and a big parasol."""
    m.box(x, .5, z, 1.5, .62, .62, "cub", r=.03, seg=1)
    m.box(x, .84, z, 1.6, .06, .7, "steel", r=.015, seg=1)
    m.box(x, .52, z - .315, 1.34, .4, .02, "flag_gold", r=0)
    m.text("BÁNH MÌ", x, .52, z - .33, .4, "sign_red")
    for sx in (-1, 1):
        m.lathe([(0, -.03), (.17, -.03), (.17, .03), (0, .03)], "tyre", x + .52 * sx, .17, z - .27, seg=10, rot=(90, 0, 0))
        for sz in (-1, 1): m.box(x + .74 * sx, 1.1, z + .28 * sz, .035, .48, .035, "steel", r=0)
    m.box(x, 1.35, z, 1.56, .04, .64, "steel", r=.01, seg=1)
    m.box(x, 1.03, z + .1, 1.4, .02, .4, "white", r=0)
    m.ball(x - .1, 1.28, z - .12, .05, .06, .05, "lamp", seg=8, rings=5)
    for i in range(6): m.ball(x - .55 + .2 * i, .94 + .03 * (i % 2), z - .1, .075, .055, .2, "bread", seg=6, rings=4, rot=(0, 12 * (-1) ** i, 0))
    for i in range(3): m.ball(x - .4 + .4 * i, 1.09, z + .05, .1, .05, .1, ("leaf_light", "red", "leaf")[i], seg=6, rings=4)
    m.tube([(x + .3, .85, z + .2), (x + .3, 2.2, z + .2)], .02, "steel", seg=5)
    m.lathe([(1.15, 0), (.8, .2), (.4, .33), (0, .38)], lambda c: "sign_red" if int((math.degrees(math.atan2(c.x - x - .3, c.z - z - .2)) + 360) // 45) % 2 else "flag_gold",
            x + .3, 1.95, z + .2, seg=16, both=True, facing=(0, 1, 0))


def hawker(m, x, z):
    """A shoulder pole with two baskets of fruit, and the hat of the one who carries it."""
    for s in (-1, 1):
        bx = x + .62 * s
        m.lathe([(0, .04), (.2, .04), (.27, .2), (.285, .2), (.285, .17), (.215, 0)], "rattan", bx, 0, z, seg=10)
        m.lathe([(.288, .15), (.295, .18), (.288, .21)], "rattan_dark", bx, 0, z, seg=10)
        for a in (0, 120, 240):
            m.tube([(bx + .27 * math.sin(math.radians(a)), .2, z + .27 * math.cos(math.radians(a))), (bx, .72, z)], .008, "rattan_dark", seg=3)
    m.tube([(x - .78, .7, z), (x - .3, .77, z), (x + .3, .77, z), (x + .78, .7, z)], .025, "rattan", seg=5)
    for i in range(6):
        a = math.radians(60 * i)
        m.ball(x - .62 + .13 * math.sin(a), .23, z + .13 * math.cos(a), .075, .07, .07, "dragon", seg=6, rings=4)
        m.lathe([(.025, 0), (0, .06)], "leaf_light", x - .62 + .13 * math.sin(a), .28, z + .13 * math.cos(a), seg=4)
    for i in range(7): m.tube([(x + .47 + .05 * i, .2, z - .12), (x + .47 + .05 * i, .29, z), (x + .47 + .05 * i, .25, z + .13)], [.018, .028, .016], "banana", seg=5)
    m.lathe([(.27, 0), (.13, .12), (0, .22)], "straw", x + .05, .0, z - .32, seg=14, both=True, facing=(0, 1, 0))
    m.lathe([(.275, -.004), (.262, .02)], "straw_dark", x + .05, .0, z - .32, seg=14)


def cub(m, bx, bz):
    """The old step-through motorbike, seen in every alley, with a basket in front. It looks to +x."""
    for dx in (.52, -.5):
        m.lathe([(.14, -.035), (.23, -.04), (.25, 0), (.23, .04), (.14, .035)], "tyre", bx + dx, .25, bz, seg=12, rot=(90, 0, 0))
        m.lathe([(0, -.03), (.15, -.025), (.15, .025), (0, .03)], "steel", bx + dx, .25, bz, seg=8, rot=(90, 0, 0))
    m.tube([(bx + .52, .27, bz), (bx + .4, .62, bz), (bx + .3, .92, bz)], .035, "cub", seg=6)
    m.ball(bx + .53, .45, bz, .22, .07, .07, "cub", seg=8, rings=4)
    m.ball(bx - .45, .47, bz, .3, .13, .11, "cub", seg=8, rings=5)
    m.tube([(bx + .33, .7, bz), (bx + .15, .42, bz), (bx - .1, .36, bz), (bx - .4, .5, bz)], .06, "cub", seg=6)
    for s in (-1, 1): m.box(bx + .24, .5, bz + .13 * s, .07, .46, .16, "cub_light", r=.03, seg=1, rot=(0, 0, 20))
    m.box(bx - .12, .24, bz, .3, .18, .2, "steel_dark", r=.03, seg=1)
    m.box(bx - .28, .66, bz, .5, .09, .22, "bike_dark", r=.04, seg=1)
    m.ball(bx + .33, .93, bz, .09, .08, .09, "cub", seg=7, rings=5)
    m.ball(bx + .41, .93, bz, .03, .055, .055, "white", seg=6, rings=4)
    m.tube([(bx + .2, 1.0, bz - .28), (bx + .3, .98, bz), (bx + .2, 1.0, bz + .28)], .018, "bike_dark", seg=5)
    m.tube([(bx - .1, .22, bz + .15), (bx - .75, .27, bz + .15)], [.03, .04], "steel", seg=6)
    m.box(bx + .56, .74, bz, .26, .2, .32, "rattan", r=.02, seg=1)
    m.box(bx + .56, .835, bz, .2, .02, .26, "rattan_dark", r=0)
    for k, c in ((-.07, "leaf_light"), (.06, "orange")): m.ball(bx + .56, .85, bz + k, .07, .055, .06, c, seg=6, rings=4)


def sandals(m, x, z, turn=0):
    """The honeycomb plastic sandals that everybody's uncle has."""
    for s in (-1, 1):
        a = math.radians(turn); px, pz = x + .075 * s * math.cos(a), z - .075 * s * math.sin(a)
        m.box(px, .035, pz, .1, .03, .25, "sandal", r=.012, seg=1, rot=(0, turn + 6 * s, 0))
        m.box(px + .05 * math.sin(a), .07, pz + .05 * math.cos(a), .11, .035, .09, "sandal", r=.015, seg=1, rot=(0, turn + 6 * s, 0))


def flag(m, x, y, z):
    """The national flag on a slanting pole: two to three, with the star of the law."""
    m.tube([(x - .1, y - .35, z + .35), (x + .1, y + .55, z - .1)], .018, "white", seg=5)
    w, h = .84, .56
    left, top = x + .08, y + .46
    # Two waves in the cloth, and it leans back a little, so the light of the sky falls on it.
    for i in range(6):
        def at(k, low): return (left + w * k / 6, top - .005 * k - h * low, z - .1 + .03 * math.sin(k * 1.4) - .16 * low)
        m.sheet([at(i, 0), at(i + 1, 0), at(i + 1, 1), at(i, 1)], "flag_red", facing=(0, 0, -1))
    bm = bmesh.new()
    cx, cy, rr = left + w / 2, top - .015 - h / 2, h * .3
    pts = [bm.verts.new((cx + (rr if i % 2 == 0 else rr * .382) * math.sin(math.radians(36 * i)), cy + (rr if i % 2 == 0 else rr * .382) * math.cos(math.radians(36 * i)), z - .225))
           for i in range(10)]
    middle = bm.verts.new((cx, cy, z - .225))
    for i in range(10): bm.faces.new((middle, pts[i], pts[(i + 1) % 10]))
    m.add(bm, "flag_gold", facing=(0, 0, -1))


def houses(big=False):
    m = model("env_houses_2" if big else "env_houses")
    left = -4.5 if big else 0  # The bigger shop took the room next door, so the neighbour stands further away.
    house(m, -8.5 + left, -.6, 6.6, 6.5, 2.5, "house_c", "roof_a", windows=((-1.9, 1.5, 1), (.5, 1.5, 1)))
    house(m, -7.6, 7.3, 8.0, 6.0, 2.95, "house_b", "roof_b", windows=((-6.2, 1.9, "front"),))
    house(m, 1.8, 7.7, 8.6, 6.8, 3.35, "house_a", "roof_a")
    house(m, 10.2, 4.6, 6.4, 5.0, 2.8, "house_d", "roof_b", windows=((8.4, 1.6, "front"), (11.4, 1.6, "front"), (3.4, 1.6, -1)))
    house(m, 18, 4.9, 7, 5.2, 3.4, "house_b", "roof_a", windows=((16.4, 1.8, "front"), (19, 1.8, "front")))
    # The front of the house on the left: a folding iron gate, its number, and the words found on every wall.
    front = -3.85
    m.box(-8.15 + left, .92, front, 1.9, 1.84, .08, "shutter_blue", r=.02, seg=1)
    for i in range(12): m.box(-9.02 + left + .158 * i, .92, front - .045, .03, 1.76, .03, "shutter_line", r=0)
    m.box(-8.15 + left, 1.88, front - .03, 2.05, .1, .16, "steel_dark", r=.02, seg=1)
    m.box(-6.75 + left, 1.72, front - .03, .36, .24, .03, "plate_blue", r=.02, seg=1)
    m.text("12/3", -6.75 + left, 1.72, front - .05, .2, "white")
    m.text("KHOAN CẮT\nBÊ TÔNG", -6.18 + left, 1.02, front - .012, .34, "stencil", rot=(0, 0, 3))
    flag(m, -5.32 + left, 1.75, front - .1)
    bougainvillea(m, -5.2 + left, 2.5, -2.9, (0, 2.6), (1, 0), 64)
    bougainvillea(m, 6.9, .62, -1.65, (2.2, 0), (0, -1), 34)
    # The steel water tank on the roof.
    for zz in (.35, 1.25): m.box(-6.6 + left, 2.85, zz, .8, .5, .06, "steel_dark", r=0)
    m.lathe([(0, -.72), (.36, -.7), (.44, -.6), (.44, .6), (.36, .7), (0, .72)], "tank", -6.6 + left, 3.3, .8, seg=12, rot=(90, 0, 0))
    for zz in (-.35, 0, .35): m.lathe([(.44, -.02), (.455, 0), (.44, .02)], "tank_dark", -6.6 + left, 3.3, .8 + zz, seg=12, rot=(90, 0, 0))
    # Door of the house across, with steps.
    m.box(9.9, 1.0, 2.08, .95, 2.0, .1, "moss_dark", r=.03)
    m.box(9.9, 1.0, 2.03, .78, 1.86, .08, "brick", r=.015, seg=1)
    m.box(9.9, .08, 1.85, 1.3, .16, .4, "steel", r=.03)
    m.wave(9.9, 2.22, 1.75, 1.6, .75, "roof_a", waves=5, high=.03, rot=(14, 0, 0))
    # Low wall of the yard with iron flowers, and washing.
    m.box(11, .25, -1.65, 10, .5, .18, "cream", r=.04, shade=(-.3, .5))
    m.box(11, .52, -1.65, 10.05, .08, .26, "cream_dark", r=.03)
    for x in (6.6, 9.4): m.box(x, .85, -1.65, .07, .7, .07, "steel_dark", r=.02, seg=1)
    m.tube([(6.6, 1.16, -1.65), (7.3, 1.09, -1.65), (8.0, 1.06, -1.65), (8.7, 1.09, -1.65), (9.4, 1.16, -1.65)], .012, "steel_dark", seg=4)
    # Power pole and slack wires.
    m.lathe([(.12, 0), (.1, 3.6), (0, 3.6)], "steel", 6.2, 0, 2.15, seg=8)
    m.box(6.2, 3.3, 2.15, .9, .09, .09, "wood_dark", r=.02, seg=1)
    m.box(6.32, 2.7, 2.02, .24, .3, .18, "plastic_dark", r=.03)
    for k in range(3):
        a, b = (5.85 + .35 * k, 3.36, 2.15), (17, 3.3 + .1 * k, 2.2 + .15 * k)
        m.tube([(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t - .9 * t * (1 - t) * (1 + .25 * k), a[2] + (b[2] - a[2]) * t) for t in (0, .2, .4, .6, .8, 1)], .017, "ink", seg=4)


def painted():
    """Sun and shadow that the shadow map is too coarse for: long panes of sun on the tiles, and the wires of the alley.
    Drawn by TapHoa/Painted. u is how much of it there is, soft at the edges, v is 0 for sun, 1 for shadow and 2 for the light
    of lamps at night."""
    m = model("env_painted")

    def grid(rows, up, kind):
        """rows: lists of (point, strength), all of one length."""
        first, wide = len(m.v) // 3, len(rows[0])
        for row in rows:
            for p, k in row: m.v += [round(c, 4) for c in p]; m.n += list(up); m.uv += [k, kind]
        a, b, c = (Vector(rows[i][j][0]) for i, j in ((0, 0), (0, 1), (1, 0)))
        turned = (b - a).cross(c - a).dot(Vector(up)) < 0
        for i in range(len(rows) - 1):
            for j in range(wide - 1):
                p = first + i * wide + j
                for t in ((p, p + 1, p + wide), (p + 1, p + wide + 1, p + wide)): m.t += t[::-1] if turned else t

    # The panes lie the way the afternoon sun shines, clear of the rings.
    along, soft = Vector((-.848, 0, .53)), .07
    def pane(x, z, wide, long):
        grid([[((x + u + along.x * s, .006, z + along.z * s), k * e) for u, k in ((-soft, 0), (0, 1), (wide, 1), (wide + soft, 0))]
              for s, e in ((-soft * 2, 0), (0, 1), (long, 1), (long + .5, 0))], (0, 1, 0), 0)
    for x in (1.3, 1.95, 2.6): pane(x, .05, .46, 2.5)
    for x in (-2.55, -1.9): pane(x, .35, .46, 1.7)
    pane(3.7, .3, .46, 1.9)

    def wire(points, side, up, half=.016, fade=.03):
        last = len(points) - 1
        grid([[(tuple(Vector(p) + Vector(side) * o), k if 0 < i < last else 0) for o, k in ((-half - fade, 0), (-half, 1), (half, 1), (half + fade, 0))]
              for i, p in enumerate(points)], up, 1)
    def bird(x, z):
        """A sparrow on the wire, as its shadow lies on the ground."""
        for dx, dz, rx, rz in ((0, .07, .1, .066), (.085, .135, .05, .046), (-.14, .04, .085, .024)):
            ring = lambda k: [(x + dx + rx * k * math.cos(2 * math.pi * i / 10), .031, z + dz + rz * k * math.sin(2 * math.pi * i / 10)) for i in range(11)]
            grid([[(p, 1) for p in ring(.02)], [(p, 1) for p in ring(.85)], [(p, 0) for p in ring(1.35)]], (0, 1, 0), 1)
    def low(k, x): return -4.02 - .27 * k - .34 * math.cos(math.pi * (x - 1.5 + 1.2 * k) / 15) ** 2
    for k in range(3): wire([(x, .031, low(k, x)) for x in [-13 + 1.0 * i for i in range(29)]], (0, 0, 1), (0, 1, 0))
    for x in (-.35, .1, 1.15): bird(x, low(0, x))
    for k in range(2):  # Across the front of the house on the other side.
        wire([(7.0 + .55 * i, 2.35 - .16 * k - .3 * math.sin(math.pi * i / 11), 2.092) for i in range(12)], (0, 1, 0), (0, 0, -1))

    # At night: what falls out of the shop, to the pavement and to the alley, and out of the two windows across.
    def spill(a, b, c, d, y, k, edge=.12):
        """a and b are the ends of the bright side, c and d those of the far side, where the light has gone."""
        a, b, c, d = (Vector((p[0], y, p[1])) for p in (a, b, c, d))
        rows = []
        for t, e in ((0, 0), (.04, 1), (.3, .72), (.65, .28), (1, 0)):
            l, r = a.lerp(c, t), b.lerp(d, t)
            rows.append([(tuple(l.lerp(r, u)), k * e * f) for u, f in ((0, 0), (edge, 1), (1 - edge, 1), (1, 0))])
        grid(rows, (0, 1, 0), 2)
    spill((.5, -3.66), (2.8, -3.66), (-.5, -5.35), (3.8, -5.35), .041, 1, .1)
    for a, b in ((-4.0, .3), (3.0, 5.0)): spill((a, -4.0), (b, -4.0), (a - .3, -5.3), (b + .3, -5.3), .031, .5, .12)
    spill((5.2, .24), (5.2, -.49), (7.0, .7), (7.0, -.95), .012, .9)
    for x in (8.4, 11.4): spill((x - .42, 1.98), (x + .42, 1.98), (x - .8, .1), (x + .8, .1), .012, .8, .2)


def world():
    m = model("env_ground")
    m.box(1, -.08, 20, 160, .1, 180, "pave", r=0, shade=(-1, 1))
    m.box(1, -.07, -8.35, 60, .1, 5.4, "road", r=0, shade=(-1, 1))
    m.box(1, -.045, -4.5, 60, .13, 1.7, "pave", r=.03, seg=1, shade=(-.3, .1))
    for i in range(78):
        for j in range(4):
            px, pz = -17.32 + .42 * i, -5.12 + .42 * j
            m.sheet([(px, .022, pz), (px + .4, .022, pz), (px + .4, .022, pz + .4), (px, .022, pz + .4)],
                    "tile_red" if (i + j) % 2 else "tile_cream", facing=(0, 1, 0))
    chalk(m, .3, -6.12)
    old_road(m)
    m.lathe([(0, 0), (.3, 0), (.32, -.01)], "steel_dark", -4.4, -.012, -6.15, seg=16)
    for k in (-.15, -.05, .05, .15): m.box(-4.4, -.01, -6.15 + k, .36, .006, .03, "ink", r=0)
    m.box(1, -.02, -5.42, 60, .16, .14, "steel", r=.03, seg=1)
    for i in range(12): m.box(-15 + 3 * i, -.018, -8.2, 1.3, .004, .12, "line", r=0)
    m.box(20, -.055, -.12, 30, .1, 2.4, "alley", r=0, shade=(-1, 1))
    for i in range(12): m.box(5.9 + 1.3 * i, -.003, -.12, .02, .004, 2.3, "line", r=0)
    for z in (-1.3, 1.06): m.box(13, -.0, z, 15, .02, .1, "steel", r=0)

    houses(); houses(big=True); painted()

    m = model("prop_laundry")  # On the line above. The origin is on the line, so it can grow down from there.
    for x, c, w in ((-.95, "white", .3), (.72, "gold", .28)):  # Two shirts, sleeves out.
        m.box(x, -.21, 0, w, .4, .035, c, r=.012, seg=1)
        for s in (-1, 1): m.box(x + (w / 2 + .055) * s, -.1, 0, .17, .13, .034, c, r=.012, seg=1, rot=(0, 0, -38 * s))
        m.box(x, -.03, -.02, .11, .05, .01, "cream_dark", r=0)
    m.box(-.4, -.06, 0, .34, .1, .035, "blue", r=.012, seg=1)  # Trousers.
    for s in (-1, 1): m.box(-.4 + .09 * s, -.27, 0, .145, .38, .034, "blue", r=.012, seg=1, rot=(0, 0, 3 * s))
    m.box(.18, -.18, 0, .36, .34, .02, "pink", r=.006, seg=1)  # A checked scarf from the south.
    for k in range(3): m.box(.06 + .12 * k, -.18, -.012, .03, .34, .004, "white", r=0)
    for k in range(3): m.box(.18, -.08 - .1 * k, -.0125, .36, .025, .004, "white", r=0)
    for x in (-1.05, -.85, -.52, -.28, .04, .32, .62, .82): m.box(x, .0, 0, .022, .07, .05, "red" if x < 0 else "teal", r=0)

    m = model("env_street_props")
    for x, z, k, c in ((-3.2, -4.02, .66, "pot_clay"), (-2.55, -4.05, .55, "pot_white"), (5.6, -4.0, .66, "pot_clay"), (5.5, 1.55, 1.25, "pot_white"),
                       (6.0, 1.5, .9, "pot_clay"), (11.1, 1.8, 1.1, "pot_clay"), (-4.7, -3.75, .66, "pot_white")):
        potted(m, x, 0, z, k, c)
    hawker(m, -2.5, -4.75)
    cub(m, 7.2, -4.0)
    sandals(m, 3.3, -3.92, 20)
    sandals(m, 5.45, .62, 80)
    # A board on the pavement.
    m.box(-3.9, .42, -4.5, .84, .74, .04, "wood", r=.015, seg=1, rot=(24, 0, 0))
    m.box(-3.9, .425, -4.512, .74, .64, .035, "leaf_dark", r=0, rot=(24, 0, 0))
    m.text("TRÀ ĐÁ\n3K", -3.9, .435, -4.535, .27, "white", rot=(24, 0, 0))
    # Red plastic stools and a low table on the pavement.
    for x, z in ((-5.75, -4.45), (-4.6, -4.55)): stool(m, x, .02, z)
    m.box(-5.17, .4, -4.52, .56, .04, .5, "plastic_red", r=.02)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box(-5.17 + .22 * sx, .2, -4.52 + .19 * sz, .045, .4, .045, "plastic_red", r=.01, seg=1)
    # Chinese chess between two glasses of iced tea.
    m.box(-5.17, .43, -4.52, .34, .02, .36, "chess", r=0)
    for k in range(4): m.box(-5.17, .441, -4.64 + .08 * k, .3, .002, .006, "wood_dark", r=0)
    for k, (px, pz) in enumerate(((-.12, -.12), (-.04, -.12), (.08, -.04), (.12, -.13), (-.1, .04), (.03, .12), (.11, .1), (-.05, .13))):
        m.lathe([(.02, 0), (.02, .014), (0, .014)], "sign_red" if k < 4 else "ink", -5.17 + px, .44, -4.52 + pz, seg=6)
    for dx, dz in ((-.23, .1), (.23, -.1)):
        m.lathe([(0, 0), (.026, 0), (.034, .1), (0, .09)], "glass_tea", -5.17 + dx, .42, -4.52 + dz, seg=7)

    bread_cart(model("prop_bread_cart"), 0, 0)  # In front of the shop, or further away from the bigger one.

    m = model("prop_bike_home")  # It comes home in the afternoon. In front of the house across.
    bx, bz = 0, 0
    for dx in (.5, -.5):
        m.lathe([(.12, -.045), (.2, -.05), (.225, -.025), (.225, .025), (.2, .05), (.12, .045)], "tyre", bx + dx, .225, bz, seg=12, rot=(90, 0, 0))
        m.lathe([(0, -.04), (.13, -.035), (.13, .035), (0, .04)], "steel", bx + dx, .225, bz, seg=8, rot=(90, 0, 0))
    m.box(bx, .33, bz, .6, .14, .18, "bike_dark", r=.05)
    m.box(bx - .28, .48, bz, .5, .18, .22, "bike_red", r=.07)
    m.box(bx - .18, .61, bz, .56, .08, .2, "bike_dark", r=.035)
    m.box(bx + .36, .55, bz, .09, .44, .28, "bike_red", r=.04, rot=(0, 0, 14))
    m.ball(bx + .34, .83, bz, .09, .1, .1, "bike_red", seg=9, rings=6)
    m.tube([(bx + .26, .89, bz - .27), (bx + .33, .88, bz), (bx + .26, .89, bz + .27)], .02, "bike_dark", seg=5)
    m.ball(bx + .52, .43, bz, .19, .06, .075, "bike_red", seg=8, rings=5)

    m = model("prop_cat")  # Asleep on the pavement.
    m.ball(0, .085, 0, .2, .095, .14, "cat", seg=12, rings=8)
    m.ball(.05, .12, -.03, .1, .07, .09, "orange", seg=9, rings=6)
    m.ball(-.17, .09, .07, .085, .075, .08, "cat", seg=10, rings=7)
    m.ball(-.15, .125, .055, .055, .045, .055, "orange", seg=8, rings=5)
    for s in (-1, 1): m.lathe([(.026, 0), (0, .05)], "orange", -.17 + .04 * s, .145, .07, seg=5, rot=(0, 0, -14 * s))
    for s in (-1, 1): m.tube([(-.175 + .033 * s - .013, .092, .148), (-.175 + .033 * s, .087, .152), (-.175 + .033 * s + .013, .092, .148)], .004, "ink", seg=3)
    m.tube([(.17, .06, -.03), (.2, .045, .08), (.1, .04, .16), (-.03, .04, .17)], [.034, .032, .028, .02], "orange", seg=6)


def old_road(m):
    """What years do to a road: patches of new tar, the pale tracks of wheels, cracks, and leaves of the alley's tree."""
    def spot(x, z, w, d, colour, turn=0, seed=0, y=-.0165):
        pts = []
        for i in range(24):
            a = 2 * math.pi * i / 24
            k = 1 + .05 * math.sin(3 * a + seed) + .035 * math.sin(5 * a + 2 * seed)
            px = w / 2 * max(-1, min(1, 1.3 * math.cos(a))) * k
            pz = d / 2 * max(-1, min(1, 1.3 * math.sin(a))) * k
            t = math.radians(turn)
            pts.append((x + px * math.cos(t) + pz * math.sin(t), y, z - px * math.sin(t) + pz * math.cos(t)))
        bm = bmesh.new()
        bm.faces.new([bm.verts.new(q) for q in pts])
        m.add(bm, colour, facing=(0, 1, 0))
    for z in (-6.75, -7.75): m.box(1, -.0195, z, 60, .004, .26, "road_light", r=0)
    for i, (x, z, w, d, turn) in enumerate(((-9.5, -6.4, 1.3, .7, 4), (-2.1, -6.6, 1.0, .5, -7), (5.0, -6.3, 1.4, .55, 3), (9.8, -7.0, 1.4, 1.0, 12), (-6.4, -7.5, 1.2, .8, -10), (2.7, -7.6, 1.7, .8, 8))):
        spot(x, z, w, d, "road_dark", turn, i)
    for x, z, turn in ((-7.6, -6.0, 20), (-.9, -5.85, -14), (3.1, -6.5, 30), (7.6, -5.9, -25), (-3.4, -7.2, 10)):
        px, pz = x, z
        for i in range(5):
            t = math.radians(turn + 38 * (-1) ** i)
            qx, qz = px + .24 * math.cos(t), pz + .24 * math.sin(t)
            n = .009 + .004 * (i % 2)
            m.sheet([(px, -.012, pz - n), (qx, -.012, qz - n * .6), (qx, -.012, qz + n * .6), (px, -.012, pz + n)], "stencil", facing=(0, 1, 0))
            px, pz = qx, qz
    for i in range(34):
        x, z, t = -11 + (i * 7.31) % 23, -5.62 - ((i * .618) % 1) ** 2 * 1.9, math.radians(i * 77)
        c = ("leaf", "gold", "leaf_dark", "flower_light", "bread")[i % 5]
        u, v = (.05 * math.cos(t), .05 * math.sin(t)), (-.024 * math.sin(t), .024 * math.cos(t))
        m.sheet([(x - u[0], -.008, z - u[1]), (x + v[0], -.004, z + v[1]), (x + u[0], -.008, z + u[1]), (x - v[0], -.004, z - v[1])], c, facing=(0, 1, 0))


# ---------------------------------------------------------------- who rides past. They look along +z.
def wheel(m, y, z, r, x=0, thick=.022, spokes="steel"):
    m.lathe([(r * .86, -thick), (r, 0), (r * .86, thick)], "tyre", x, y, z, seg=16, rot=(0, 0, 90))
    m.lathe([(0, -.008), (r * .86, -.008), (r * .86, .008), (0, .008)], spokes, x, y, z, seg=12, rot=(0, 0, 90))


def rider(m, shirt, pants, hip, z, hands, feet, shoe, lean=0):
    """Somebody who sits and steers. hands and feet: (how far out, y, z)."""
    for s in (-1, 1):
        far = 1 if feet[3] == 0 else (1 if s > 0 else -1)
        fy, fz = feet[1] + feet[3] * far, feet[2]
        knee = (.14 * s, (hip + fy) / 2 + .13, max(z + .27, fz + .1))
        m.limb((.09 * s, hip + .03, z), knee, .088, .072, pants, seg=7)
        m.limb(knee, (feet[0] * s, fy + .05, fz - .02), .068, .052, pants, seg=7)
        m.ball(feet[0] * s, fy, fz + .03, .055, .045, .095, shoe, seg=7, rings=4)
        elbow = (.25 * s, hip + .27, z + .13)
        m.limb((.19 * s, hip + .4, z + lean), elbow, .064, .056, shirt, seg=7)
        m.limb(elbow, (hands[0] * s, hands[1], hands[2] - .02), .046, .042, "skin", seg=6)
        m.ball(hands[0] * s, hands[1] + .01, hands[2], .05, .046, .05, "skin", seg=6, rings=4)
    m.lathe([(0, hip - .02), (.17, hip - .015), (.2, hip + .05), (.19, hip + .2), (.15, hip + .34), (.08, hip + .44), (0, hip + .44)], shirt, 0, 0, z, seg=12, sz=.86, crease=80)


def rider_head(m, y, z, colour="hair"):
    """A head on the shoulders of a rider, turned to where they look."""
    m.ball(0, y, z, .235, .218, .215, "skin", seg=14, rings=9)
    for s in (-1, 1):
        m.ball(.233 * s, y - .03, z - .01, .026, .038, .026, "skin", seg=5, rings=3)
        m.ball(.078 * s, y - .02, z + .208, .02, .028, .012, "ink", seg=7, rings=4)
        m.ball(.125 * s, y - .07, z + .185, .028, .017, .01, "blush", seg=6, rings=3, rot=(0, 26 * s, 0))
    m.tube([(-.024, y - .082, z + .206), (0, y - .092, z + .21), (.024, y - .082, z + .206)], .0055, "brick", seg=3)
    m.ball(0, y + .03, z - .035, .248, .225, .222, colour, seg=14, rings=9, shape=lambda v: (v.x, v.y, v.z) if v.y > .35 or v.z < .1 else (v.x * .8, v.y * .8, v.z * .8))


def palm_hat(m, y, z, r=.4):
    m.lathe([(r, 0), (r + .006, .012), (r * .7, .1), (r * .37, .2), (.02, .28), (0, .284)], "straw", 0, y, z, seg=18, crease=60)
    m.lathe([(0, .19), (r * .47, .13), (r - .005, 0)], "straw_dark", 0, y, z, seg=18, crease=60)
    for a, b in ((.8, .068), (.52, .152), (.26, .222)): m.lathe([(r * a + .008, b - .008), (r * a + .004, b + .012)], "straw_dark", 0, y, z, seg=18)


def passers():
    # The bicycle that sells flowers.
    m = model("passer_flowers")
    for z in (.5, -.48): wheel(m, .3, z, .3)
    for a, b, r in (((0, .3, -.48), (0, .28, -.02), .016), ((0, .28, -.02), (0, .68, -.16), .02), ((0, .62, -.14), (0, .66, .34), .02), ((0, .28, -.02), (0, .6, .35), .022),
                    ((0, .3, -.48), (0, .62, -.14), .014), ((0, .3, .5), (0, .84, .32), .02)): m.tube([a, b], r, "bicycle", seg=5)
    m.tube([(-.25, .86, .2), (-.12, .88, .32), (.12, .88, .32), (.25, .86, .2)], .016, "steel_dark", seg=5)
    m.ball(0, .72, -.17, .09, .035, .13, "bike_dark", seg=8, rings=4)
    m.lathe([(0, -.05), (.07, -.05), (.07, .05), (0, .05)], "steel_dark", 0, .28, -.02, seg=8, rot=(0, 0, 90))
    m.box(0, .62, -.6, .3, .03, .5, "steel_dark", r=0)
    for s in (-1, 1):  # Two baskets, full of flowers.
        m.lathe([(0, 0), (.14, 0), (.19, .26), (.17, .26), (.13, .05)], "rattan", .25 * s, .38, -.6, seg=9)
        m.lathe([(.196, .24), (.204, .26), (.196, .28)], "rattan_dark", .25 * s, .38, -.6, seg=9)
    blooms = ("flower", "yellow", "white", "red", "flower_light", "purple")
    for i in range(38):
        a, k = i * 2.39996, math.sqrt((i + .5) / 38)
        x, z = .4 * k * math.sin(a), -.62 + .33 * k * math.cos(a)
        y = 1.02 - .3 * k * k + .03 * (i % 3)
        m.ball(x, y, z, .062, .05, .062, blooms[(i // 5 + i % 2) % 6], seg=6, rings=3)
    for i in range(12):
        a = i * .5236
        m.ball(.4 * math.sin(a), .7 + .04 * (i % 2), -.62 + .33 * math.cos(a), .06, .11, .03, ("leaf", "leaf_dark")[i % 2], seg=5, rings=3, rot=(35 * math.cos(a), math.degrees(a), 0))
    m.lathe([(0, .5), (.2, .55), (.33, .78), (0, .9)], "leaf_dark", 0, 0, -.62, seg=9)
    rider(m, "plum_shirt", "ink", .76, -.17, (.23, .88, .21), (.11, .22, .02, .1), "sandal")
    m.lathe([(.11, 1.16), (.125, 1.19), (.1, 1.21)], "plum_soft", 0, 0, -.17, seg=10, sz=.9)
    rider_head(m, 1.38, -.15)
    m.ball(0, 1.28, -.4, .085, .09, .07, "hair", seg=7, rings=4)
    palm_hat(m, 1.49, -.19, .33)

    # The motorbike with crates of lemonade, as high as they go.
    m = model("passer_crates")
    for z in (.54, -.5):
        m.lathe([(.14, -.035), (.23, -.04), (.25, 0), (.23, .04), (.14, .035)], "tyre", 0, .25, z, seg=14, rot=(0, 0, 90))
        m.lathe([(0, -.03), (.15, -.025), (.15, .025), (0, .03)], "steel", 0, .25, z, seg=9, rot=(0, 0, 90))
    m.tube([(0, .27, .54), (0, .62, .42), (0, .92, .32)], .035, "banana", seg=6)
    m.ball(0, .45, .55, .07, .07, .22, "banana", seg=8, rings=4)
    m.ball(0, .47, -.4, .13, .11, .34, "banana", seg=8, rings=5)
    m.tube([(0, .7, .35), (0, .42, .17), (0, .36, -.08), (0, .5, -.4)], .06, "banana", seg=6)
    for s in (-1, 1): m.box(.13 * s, .5, .26, .16, .46, .07, "cub_light", r=.03, seg=1, rot=(-20, 0, 0))
    m.box(0, .24, -.1, .2, .18, .3, "steel_dark", r=.03, seg=1)
    m.box(0, .65, -.2, .24, .09, .5, "bike_dark", r=.04, seg=1)
    m.ball(0, .92, .35, .09, .08, .09, "banana", seg=8, rings=5)
    m.ball(0, .92, .43, .05, .05, .03, "lamp", seg=7, rings=4)
    m.tube([(-.28, 1.0, .22), (0, .97, .33), (.28, 1.0, .22)], .018, "bike_dark", seg=5)
    m.tube([(.14, .22, -.1), (.15, .27, -.72)], [.03, .04], "steel", seg=6)
    m.box(0, .69, -.66, .5, .04, .5, "steel_dark", r=0)
    for k, c in enumerate(("red", "blue", "red")):
        y = .72 + .27 * k
        m.box(0, y + .11, -.66, .54, .22, .42, c, r=.02, seg=1)
        for s in (-1, 1): m.box(.272 * s, y + .12, -.66, .01, .07, .16, "ink", r=0)
        for i in range(4 if k == 2 else 0):
            for j in range(3): m.lathe([(.035, 0), (.035, .06), (.014, .1), (.014, .13), (0, .13)], "leaf_light" if (i + j) % 3 else "orange", -.19 + .127 * i, y + .2, -.79 + .13 * j, seg=6)
    for z in (-.79, -.53): m.tube([(-.28, .7, z), (-.285, 1.47, z), (.285, 1.47, z), (.28, .7, z)], .012, "ink", seg=3)
    rider(m, "white", "navy", .69, -.12, (.26, 1.0, .2), (.15, .32, .14, 0), "sandal")
    rider_head(m, 1.31, -.1)
    m.ball(0, 1.36, -.115, .268, .235, .262, "flag_gold", seg=14, rings=9, shape=lambda v: (v.x, v.y, v.z) if v.y > (-.05 if v.z > .35 else -.4) else (v.x * .78, v.y * .78, v.z * .78))
    m.box(0, 1.4, .15, .25, .02, .1, "flag_gold", r=.008, seg=1, rot=(12, 0, 0))

    # The cyclo, with a hen that goes to town.
    m = model("passer_cyclo")
    wheel(m, .32, -.72, .32)
    for s in (-1, 1): wheel(m, .3, .5, .3, x=.42 * s)
    m.tube([(-.42, .3, .5), (.42, .3, .5)], .022, "steel_dark", seg=5)
    for a, b, r in (((0, .32, -.72), (0, .78, -.62), .02), ((0, .74, -.62), (0, .5, .1), .026), ((0, .32, -.72), (0, .3, -.3), .018), ((0, .3, -.3), (0, .74, -.62), .02), ((0, .3, -.3), (0, .42, .15), .024)): m.tube([a, b], r, "bicycle", seg=5)
    m.lathe([(0, -.05), (.07, -.05), (.07, .05), (0, .05)], "steel_dark", 0, .3, -.3, seg=8, rot=(0, 0, 90))
    m.ball(0, .82, -.64, .1, .04, .13, "bike_dark", seg=8, rings=4)
    m.box(0, .42, .42, .66, .07, .56, "canopy", r=.03, seg=1)
    m.box(0, .52, .42, .56, .12, .48, "flag_gold", r=.05, seg=1)
    m.box(0, .74, .13, .62, .56, .08, "canopy", r=.035, seg=1, rot=(-10, 0, 0))
    m.box(0, .78, .18, .5, .42, .05, "flag_gold", r=.03, seg=1, rot=(-10, 0, 0))
    for s in (-1, 1):
        m.box(.33 * s, .62, .4, .06, .07, .46, "canopy", r=.025, seg=1)
        m.tube([(.33 * s, .45, .63), (.33 * s, .62, .6)], .02, "canopy", seg=5)
        m.tube([(.31 * s, .3, .72), (.31 * s, .24, .94)], .018, "steel_dark", seg=5)
        m.box(.42 * s, .63, .5, .1, .02, .5, "canopy", r=0)
    m.box(0, .235, .92, .66, .03, .18, "steel_dark", r=0)
    m.tube([(-.3, .98, .05), (.3, .98, .05)], .02, "steel", seg=5)
    # The roof opens to the front, as an old pram.
    ribs = [(1.0, .02), (1.2, -.03), (1.36, .02), (1.42, .16), (1.4, .3)]
    for (y0, z0), (y1, z1) in zip(ribs, ribs[1:]):
        m.sheet([(-.36, y0, z0), (.36, y0, z0), (.36, y1, z1), (-.36, y1, z1)], "canopy", both=True)
        for s in (-1, 1): m.sheet([(.36 * s, 1.0, .06), (.36 * s, y0, z0), (.36 * s, y1, z1)], "canopy", both=True)
    m.tube([(-.36, 1.4, .31), (.36, 1.4, .31)], .018, "flag_gold", seg=5)
    # The hen.
    m.ball(0, .72, .44, .15, .15, .19, "hen", seg=10, rings=7)
    m.ball(0, .9, .56, .085, .1, .085, "hen", seg=8, rings=6)
    for i in range(3): m.ball(0, .99 - .012 * abs(i - 1), .53 + .035 * i, .014, .03, .024, "red", seg=5, rings=3)
    m.lathe([(.024, 0), (0, .06)], "orange", 0, .89, .635, seg=5, rot=(90, 0, 0))
    for s in (-1, 1):
        m.ball(.05 * s, .92, .625, .012, .015, .008, "ink", seg=5, rings=3)
        m.ball(.145 * s, .73, .42, .035, .09, .12, "hen_shade", seg=7, rings=5)
    m.ball(0, .84, .27, .05, .11, .05, "hen_shade", seg=6, rings=4, rot=(-30, 0, 0))
    rider(m, "indigo_shirt", "steel_dark", .85, -.62, (.24, .99, -.06), (.11, .24, -.28, .1), "sandal")
    rider_head(m, 1.47, -.6, "hair_grey")
    m.lathe([(.27, 0), (.36, -.03), (.365, -.015), (.262, .03), (.235, .13), (.12, .175), (0, .18)], "leaf_shirt", 0, 1.56, -.61, seg=14, crease=60)


def decor():
    """What the player buys. The back wall is at +z, the front looks to -z. At most 500 triangles each."""
    m = model("decor_plastic_stool")
    m.lathe([(0, .465), (.13, .465), (.15, .45), (.155, .42), (.14, .418)], "plastic_red", seg=12)
    for i in range(4):
        a = math.radians(45 + 90 * i)
        m.tube([(.115 * math.sin(a), .43, .115 * math.cos(a)), (.17 * math.sin(a), .01, .17 * math.cos(a))], [.034, .028], "plastic_red", seg=5)
    m.lathe([(.125, .2), (.15, .2), (.15, .235), (.125, .235), (.125, .2)], "plastic_red", seg=12)
    m.lathe([(.03, .467), (0, .467)], "brick", seg=6)

    m = model("decor_stand_fan")
    m.lathe([(0, 0), (.17, 0), (.18, .025), (.05, .06), (.024, .075), (.022, .82), (0, .82)], "teal", seg=12)
    m.ball(0, .93, .07, .07, .07, .1, "teal", seg=8, rings=5)
    m.lathe([(.225, -.05), (.24, 0), (.225, .05), (.215, 0), (.225, -.05)], "white", 0, .95, -.05, seg=13, rot=(90, 0, 0))
    for i in range(3): m.ball(.09 * math.sin(i * 2.094), .95 + .09 * math.cos(i * 2.094), -.05, .058, .095, .012, "screen", seg=5, rings=3, rot=(0, 0, -math.degrees(i * 2.094)))
    for i in range(4): m.box(0, .95, -.1, .45, .011, .008, "steel", r=0, rot=(0, 0, 45 * i))
    m.ball(0, .95, -.105, .042, .042, .02, "orange", seg=8, rings=4)
    m.box(0, .3, -.03, .05, .1, .03, "white", r=.01, seg=1)

    m = model("decor_plant_pot")
    potted_big(m)

    m = model("decor_lantern")  # A bamboo pole on a stand, with a silk lantern as in Hoi An.
    m.lathe([(0, 0), (.13, 0), (.14, .03), (.03, .06), (0, .06)], "wood_dark", -.08, 0, 0, seg=10)
    m.tube([(-.08, .04, 0), (-.085, .7, 0), (-.06, 1.22, 0), (.02, 1.33, 0), (.1, 1.3, 0)], [.022, .02, .018, .015, .013], "wood_light", seg=6)
    m.tube([(.1, 1.3, 0), (.1, 1.16, 0)], .006, "ink", seg=3)
    m.lathe([(0, 1.17), (.055, 1.17), (.06, 1.14)], "gold_dark", .1, 0, 0, seg=10)
    m.lathe([(.055, 1.145), (.135, 1.08), (.165, .98), (.14, .88), (.06, .8)], lambda c: "silk" if int((math.atan2(c.x - .1, c.z) + 9) * 10 / 6.2832) % 2 else "silk_light", .1, 0, 0, seg=20, crease=80)
    m.lathe([(.06, .81), (.055, .78), (0, .78)], "gold_dark", .1, 0, 0, seg=10)
    m.tube([(.1, .79, 0), (.1, .7, 0)], .012, "gold", seg=4)
    m.lathe([(.012, .7), (.028, .6), (0, .59)], "gold", .1, 0, 0, seg=6)

    m = model("decor_rug")
    m.box(0, .009, 0, 1.36, .018, 1.36, "brick", r=0)
    m.sheet([(-.6, .0185, -.6), (-.6, .0185, .6), (.6, .0185, .6), (.6, .0185, -.6)], "cream")
    m.sheet([(-.53, .019, -.53), (-.53, .019, .53), (.53, .019, .53), (.53, .019, -.53)], "teal")
    m.sheet([(-.42, .0193, 0), (0, .0193, .42), (.42, .0193, 0), (0, .0193, -.42)], "cream")
    m.sheet([(-.3, .0196, 0), (0, .0196, .3), (.3, .0196, 0), (0, .0196, -.3)], "orange")
    m.sheet([(-.12, .0199, 0), (0, .0199, .12), (.12, .0199, 0), (0, .0199, -.12)], "cream")
    for s in (-1, 1):
        for t in (-1, 1): m.sheet([(.36 * s - .07, .0193, .36 * t), (.36 * s, .0193, .36 * t + .07), (.36 * s + .07, .0193, .36 * t), (.36 * s, .0193, .36 * t - .07)], "gold")
    # A flat sheet has no top side of its own.
    for i in range(0, len(m.t), 3):
        a, b, c = m.t[i:i + 3]
        if m.n[3 * a + 1] < -.9 and m.v[3 * a + 1] > .018: m.t[i + 1], m.t[i + 2] = c, b
    m.n = [abs(n) if k % 3 == 1 and m.v[k] > .0181 else n for k, n in enumerate(m.n)]

    m = model("decor_plastic_table")
    m.box(0, .505, 0, .6, .035, .6, "plastic_red", r=.016, seg=1)
    m.box(0, .47, 0, .52, .05, .52, "brick", r=.01, seg=1)
    for sx in (-1, 1):
        for sz in (-1, 1): m.tube([(.22 * sx, .47, .22 * sz), (.265 * sx, .01, .265 * sz)], [.034, .026], "plastic_red", seg=5)
    m.lathe([(0, .522), (.036, .522), (.046, .6), (.04, .6), (.036, .575), (0, .575)], "coffee", -.1, 0, -.06, seg=8)
    m.lathe([(0, .522), (.05, .522), (.075, .56), (.07, .56), (0, .54)], "white", .12, 0, .08, seg=8)
    for i in range(3): m.ball(.1 + .03 * i, .565, .07 + .02 * (i % 2), .024, .024, .024, "orange", seg=5, rings=3)

    m = model("decor_deck_chair")
    for s in (-1, 1):
        m.tube([(.27 * s, .02, -.6), (.27 * s, .36, -.02), (.27 * s, .83, .6)], .022, "wood_light", seg=5)
        m.tube([(.29 * s, .02, .5), (.29 * s, .52, .02), (.29 * s, .42, -.42)], .02, "wood", seg=5)
        m.box(.29 * s, .475, -.16, .05, .025, .5, "wood_light", r=.01, seg=1, rot=(-13, 0, 0))
    for y, z in ((.02, -.6), (.83, .6), (.02, .5)): m.tube([(-.3, y, z), (.3, y, z)], .02, "wood", seg=5)
    line = [(.3, -.55), (.23, -.3), (.24, -.08), (.4, .18), (.62, .4), (.82, .59)]
    for i in range(5):
        x0, x1 = -.25 + .1 * i, -.25 + .1 * (i + 1)
        for (y0, z0), (y1, z1) in zip(line, line[1:]):
            m.sheet([(x0, y0, z0), (x0, y1, z1), (x1, y1, z1), (x1, y0, z0)], "leaf" if i % 2 == 0 else "cream", both=True)

    m = model("decor_radio")
    m.box(0, .335, 0, .56, .04, .32, "wood_light", r=.014, seg=1)
    for sx in (-1, 1):
        for sz in (-1, 1): m.tube([(.22 * sx, .33, .11 * sz), (.25 * sx, .01, .14 * sz)], [.024, .018], "wood", seg=5)
    m.box(0, .5, 0, .46, .28, .22, "brick", r=.045)
    m.box(0, .5, -.105, .4, .22, .03, "cream", r=.012, seg=1)
    m.lathe([(.082, 0), (.082, .015), (.06, .02), (0, .016)], "wood_dark", -.1, .48, -.12, seg=12, rot=(-90, 0, 0))
    m.box(.1, .55, -.122, .13, .055, .01, "lamp", r=0)
    m.box(.115, .55, -.128, .01, .05, .008, "red", r=0)
    for x in (.06, .14): m.lathe([(.025, 0), (.02, .025), (0, .025)], "gold", x, .45, -.12, seg=7, rot=(-90, 0, 0))
    m.tube([(-.12, .645, .02), (-.1, .7, .02), (.1, .7, .02), (.12, .645, .02)], .013, "wood_dark", seg=4)
    m.tube([(.17, .63, .05), (.28, .98, .08)], .007, "steel", seg=4)
    m.ball(.28, .985, .08, .014, .014, .014, "steel", seg=5, rings=3)

    m = model("decor_bicycle")
    for z in (-.42, .42):
        m.lathe([(.225, -.018), (.252, 0), (.225, .018), (.213, 0), (.225, -.018)], "tyre", 0, .255, z, seg=10, rot=(0, 0, 90))
        for i in range(2): m.box(0, .255, z, .008, .43, .012, "steel", r=0, rot=(90 * i + 45, 0, 0))
        m.lathe([(.03, -.03), (.03, .03), (0, .03)], "steel", 0, .255, z, seg=5, rot=(0, 0, 90))
    for a, b in (((0, .255, .42), (0, .3, .02)), ((0, .3, .02), (0, .62, .12)), ((0, .62, .12), (0, .255, .42)), ((0, .3, .02), (0, .56, -.28)), ((0, .255, -.42), (0, .72, -.24))):
        m.tube([a, b], .02, "teal", seg=4)
    m.ball(0, .665, .13, .062, .035, .11, "wood_dark", seg=6, rings=3)
    m.tube([(-.21, .73, -.13), (-.13, .755, -.24), (.13, .755, -.24), (.21, .73, -.13)], .014, "steel_dark", seg=4)
    m.box(0, .6, -.5, .3, .17, .21, "wood_light", r=.02, seg=1)
    m.box(0, .69, -.5, .26, .01, .17, "wood_dark", r=0)
    for i, c in enumerate(("leaf", "leaf_light", "pink")): m.ball(-.08 + .08 * i, .715, -.5 + .03 * (i % 2), .055, .045, .055, c, seg=5, rings=2)
    m.box(0, .48, .47, .13, .02, .32, "steel_dark", r=0)
    m.tube([(-.1, .28, .02), (.1, .28, .02)], .016, "steel_dark", seg=4)

    m = model("decor_fruit_tray")  # Five fruits of Tet on a small table.
    m.box(0, .52, 0, .5, .04, .46, "brick", r=.016, seg=1)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box(.19 * sx, .26, .17 * sz, .05, .5, .05, "brick", r=0)
    m.box(0, .44, 0, .4, .08, .36, "wood_dark", r=0)
    m.lathe([(0, .54), (.08, .54), (.06, .59), (.19, .64), (.2, .655), (0, .64)], "gold", seg=10)
    m.ball(-.02, .715, .03, .085, .075, .085, "leaf", seg=7, rings=5)
    m.ball(.1, .69, -.03, .06, .055, .06, "orange", seg=6, rings=4)
    m.ball(-.11, .69, -.05, .055, .062, .055, "leaf_dark", seg=6, rings=4)
    m.ball(.01, .685, -.11, .048, .045, .048, "red", seg=6, rings=4)
    for i in range(3): m.tube([(-.06 + .05 * i, .66, .12), (-.05 + .05 * i, .76, .13), (-.02 + .04 * i, .82, .08)], [.014, .026, .01], "yellow", seg=5)

    m = model("decor_apricot_tree")  # Yellow blossoms of the south.
    m.lathe([(0, 0), (.13, 0), (.2, .12), (.19, .24), (.16, .25), (0, .22)], "teal", seg=10)
    m.lathe([(.198, .13), (.202, .16)], "gold", seg=10)
    tips = []
    m.tube([(0, .2, 0), (.03, .45, .01), (-.02, .7, 0)], [.036, .03, .022], "wood_dark", seg=5)
    for i in range(6):
        a = i * 2.4
        y = .5 + .06 * i
        tip = (.25 * math.sin(a) * (1 - .07 * i), y + .27, .25 * math.cos(a) * (1 - .07 * i))
        m.tube([(.0, y - .05, 0), (tip[0] * .6, y + .12, tip[2] * .6), tip], [.018, .013, .007], "wood_dark", seg=3)
        tips += [tip, (tip[0] * .62, y + .15, tip[2] * .62)]
    for i, (x, y, z) in enumerate(tips):
        m.ball(x, y, z, .062, .05, .062, "yellow" if i % 3 else "gold", seg=5, rings=3)
        if i % 4 == 0: m.ball(x + .05, y - .045, z, .035, .016, .035, "leaf_light", seg=4, rings=2)
    m.box(.12, .62, -.17, .05, .09, .01, "red", r=0)


def potted_big(m):
    m.lathe([(0, 0), (.15, 0), (.2, .22), (.22, .235), (.22, .3), (.18, .3), (.17, .27), (0, .27)],
            lambda c: "soil" if math.hypot(c.x, c.z) < .13 and c.y > .2 else ("pot_white" if .1 < c.y < .17 else "pot_clay"), seg=10)
    for i in range(11):
        a, reach, high = i * 137.5, .14 + .055 * (i % 3), .56 - .025 * i
        t = math.radians(a)
        m.tube([(0, .26, 0), (math.sin(t) * reach * .5, .26 + high * .6, math.cos(t) * reach * .5)], .011, "leaf_dark", seg=3)
        m.ball(math.sin(t) * reach, .26 + high * .78, math.cos(t) * reach, .072, .02, .125, ("leaf", "leaf_light", "leaf_dark")[i % 3], seg=6, rings=3,
               rot=(-35 + 28 * (i % 3), a, 0))


def goods_for_icons():
    """The same goods with more detail. They are only used for the pictures in the interface."""
    m = model("icon_good_noodle")
    m.box(0, .125, 0, .18, .2, .075, "yellow", r=.034, seg=5)
    for y in (.238, .012):
        m.box(0, y, 0, .176, .03, .014, "gold", r=.005, seg=2)
        for i in range(8): m.box(-.077 + .022 * i, y, -.008, .006, .028, .006, "yellow", r=0)
    m.ball(0, .118, -.036, .072, .062, .012, "red", seg=28, rings=8)
    m.lathe([(0, 0), (.03, .002), (.05, .03), (.054, .032), (0, .034)], "white", 0, .078, -.05, seg=24, sz=.25)
    for i in range(6): m.tube([(-.042 + .017 * i, .108, -.056), (-.036 + .015 * i, .126 + .006 * (i % 2), -.058), (-.026 + .012 * i, .11, -.06)], .006, "yellow", seg=6)
    m.ball(.022, .121, -.06, .018, .014, .008, "white", seg=14, rings=8)
    m.ball(.022, .122, -.067, .009, .008, .004, "orange", seg=12, rings=6)
    m.ball(-.02, .13, -.062, .01, .006, .004, "leaf", seg=8, rings=5)
    m.box(0, .205, -.032, .12, .018, .012, "red", r=.005, seg=2)

    m = model("icon_good_soda")
    m.lathe([(0, 0), (.052, 0), (.06, .008), (.072, .024), (.073, .04), (.073, .225), (.07, .24), (.056, .262), (.058, .27), (.054, .27), (.05, .262), (0, .262)],
            lambda c: "steel" if c.y < .02 or c.y > .243 else "red", seg=36, crease=40)
    wave = [(-60 + 7.5 * i, .13 + .028 * math.sin(math.radians(-60 + 7.5 * i) * 2.4)) for i in range(17)]
    for (a0, y0), (a1, y1) in zip(wave, wave[1:]):
        p = lambda a, y: (.0745 * math.sin(math.radians(a)), y, -.0745 * math.cos(math.radians(a)))
        m.sheet([p(a0, y0 - .022), p(a0, y0 + .022), p(a1, y1 + .022), p(a1, y1 - .022)], "white", both=True)
        m.sheet([p(a0, y0 - .036), p(a0, y0 - .028), p(a1, y1 - .028), p(a1, y1 - .036)], "yellow", both=True)
    m.ball(0, .268, -.012, .018, .004, .024, "steel_dark", seg=14, rings=5)

    m = model("icon_good_snack")
    m.ball(0, .145, 0, .098, .13, .058, "blue", seg=28, rings=16, shape=lambda v: (v.x * (1 + .16 * abs(v.y)), v.y, v.z))
    for y in (.272, .018):
        m.box(0, y, 0, .19, .034, .014, "blue", r=.005, seg=2)
        for i in range(9): m.box(-.08 + .02 * i, y, -.008, .006, .03, .006, "screen", r=0)
    m.ball(0, .135, -.048, .066, .056, .012, "white", seg=26, rings=8)
    for x, y, a in ((-.024, .15, 25), (.026, .142, -30), (0, .115, 5)):
        m.ball(x, y, -.064, .032, .022, .007, "yellow", seg=18, rings=8, rot=(0, 0, a))
        for i in range(3): m.ball(x - .012 + .012 * i, y + .004 * (-1) ** i, -.071, .0025, .0025, .002, "orange_dark", seg=5, rings=3)
    m.box(0, .222, -.04, .11, .018, .012, "yellow", r=.005, seg=2, rot=(10, 0, 0))

    m = model("icon_good_candy")
    m.lathe([(0, 0), (.062, 0), (.076, .012), (.08, .035), (.08, .12), (.07, .15), (.056, .163)], "jar", seg=32, crease=80)
    for ring, (y, count) in enumerate(((.022, 9), (.053, 9), (.084, 9), (.113, 8))):
        for i in range(count):
            a = math.radians(360 / count * i + 20 * ring)
            m.ball(.066 * math.sin(a), y, .066 * math.cos(a), .021, .019, .021, ("pink", "blush", "pink", "red")[(i + ring) % 4], seg=12, rings=8)
    m.lathe([(.06, .158), (.066, .162), (.066, .2), (.06, .207), (0, .21)], "red", seg=30)
    for i in range(18): m.box(.066 * math.sin(i * .349), .181, .066 * math.cos(i * .349), .006, .032, .006, "brick", r=0, rot=(0, math.degrees(i * .349), 0))

    m = model("icon_good_coffee")
    m.lathe([(0, 0), (.044, 0), (.048, .006), (.052, .055), (.0605, .135), (.064, .16), (.066, .163), (.06, .163), (.058, .148), (0, .148)],
            lambda c: "coffee" if c.y < .052 else ("ice" if c.y < .13 else "jar"), seg=32, crease=60)
    for x, y, z, a in ((.02, .158, -.02, 20), (-.025, .156, -.012, 50), (.0, .156, .022, 10)):
        m.box(x, y, z, .036, .034, .036, "white", r=.008, seg=3, rot=(18, a, 12))
    m.tube([(.012, .08, .01), (.03, .245, .022), (.036, .262, .024), (.075, .278, .03)], .0075, "red", seg=10)
    m.lathe([(.0645, .1), (.0555, .06)], "white", seg=24, arc=(150, 210))
    m.ball(0, .08, -.0605, .012, .015, .004, "coffee", seg=12, rings=8)

    m = model("icon_good_fish_sauce")
    m.lathe([(0, 0), (.05, 0), (.057, .008), (.058, .02), (.058, .15), (.05, .178), (.028, .205), (.023, .225), (.023, .25)], "brick", seg=32, crease=80)
    m.lathe([(.027, .24), (.028, .243), (.028, .282), (.024, .288), (0, .289)], "red", seg=26)
    m.lathe([(.0595, .042), (.0595, .135)], "cream", seg=32)
    m.lathe([(.06, .042), (.06, .05)], "red", seg=32); m.lathe([(.06, .127), (.06, .135)], "red", seg=32)
    m.ball(-.004, .09, -.06, .024, .013, .004, "teal", seg=18, rings=8)
    m.sheet([(.014, .09, -.0625), (.034, .104, -.0575), (.034, .076, -.0575)], "teal", both=True)
    m.ball(-.016, .093, -.064, .003, .003, .002, "white", seg=6, rings=4)

    m = model("icon_good_melon_seed")
    m.lathe([(0, 0), (.08, 0), (.086, .006), (.086, .075)], "red", seg=36)
    m.lathe([(.088, .075), (.088, .098), (.082, .102), (.078, .098), (.078, .085), (0, .085)], "gold", seg=36)
    m.lathe([(.0872, .012), (.0872, .02)], "gold", seg=36)
    m.ball(0, .086, 0, .076, .036, .076, "wood_dark", seg=20, rings=10)
    for i in range(34):
        a, r = i * 2.4, .011 * math.sqrt(i)
        m.ball(r * math.sin(a), .125 - 6.5 * r * r, r * math.cos(a), .0135, .0055, .0075, "ink" if i % 3 else "white", seg=9, rings=5, rot=(12 * (i % 3), i * 67, 14 * (i % 2)))
    m.ball(0, .045, -.084, .028, .026, .006, "gold", seg=20, rings=8)
    for i in range(5): m.ball(.011 * math.sin(i * 1.2566), .045 + .011 * math.cos(i * 1.2566), -.09, .0075, .0075, .003, "red", seg=8, rings=5)


def shop_for_icon():
    """The bigger shop on its cell in the computer panel: a small house with a new wing."""
    m = model("icon_shop_tier")
    for x, w, h, c, roof in ((.22, .62, .5, "cream", "sign_red"), (-.36, .5, .42, "shutter_blue", "roof_a")):
        m.box(x, h / 2, 0, w, h, .46, c, r=.02)
        m.wave(x, h + .06, -.02, w + .1, .6, roof, waves=5, high=.02, thick=.05)
    m.box(.22, .17, -.235, .3, .34, .03, "wood_dark", r=.01, seg=1)
    m.box(.22, .38, -.3, .56, .03, .16, "flag_gold", r=.01, seg=1, rot=(-24, 0, 0))
    m.box(-.36, .22, -.235, .26, .2, .03, "window", r=.01, seg=1)
    m.box(-.07, .2, -.2, .05, .4, .12, "brick", r=.01, seg=1)


def stool(m, x, y, z):
    m.box(x, y + .3, z, .27, .04, .27, "plastic_red", r=.018)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box(x + .11 * sx, y + .15, z + .11 * sz, .045, .3, .045, "plastic_red", r=.012, seg=1, rot=(-6 * sz, 0, 6 * sx))
    for s in (-1, 1):
        m.box(x, y + .13, z + .115 * s, .2, .035, .02, "plastic_red", r=.006, seg=1)
        m.box(x + .115 * s, y + .13, z, .02, .035, .2, "plastic_red", r=.006, seg=1)


if __name__ == "__main__":
    out = sys.argv[sys.argv.index("--") + 1]
    goods(); people(); furniture(); room(); room(big=True); floor(); floor(big=True); world(); passers(); decor(); goods_for_icons(); shop_for_icon()
    more_items.goods(model); more_items.goods(model, fine=True); more_items.decor(model)
    os.makedirs(out, exist_ok=True)
    write_palette(os.path.join(out, "clay_palette.png"))
    for i, shirt in enumerate(SHIRTS): write_palette(os.path.join(out, "clay_palette_shirt_%d.png" % i), {"white_plain": shirt})
    write_floor(os.path.join(out, "clay_floor.png"))
    save([m for m in ALL if not m.name.startswith("icon_")], os.path.join(out, "clay_models.json"))
    save([m for m in ALL if m.name.startswith("icon_")], os.path.join(out, "clay_icon_models.json"))
