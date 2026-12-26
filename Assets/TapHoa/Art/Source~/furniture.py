"""Shelves, the counter with its glass, the cash register, the desk with the old computer, the altar on the floor and the plastic
stool, after design/art/concept/04-noi-that-va-hem.png. Sizes and places are those the game counts on."""
import math
from parts import jar, plant, ring


# After design/art/concept/07-tu-cu-lam-lai.png and 08-tu-moi.png. Where the goods stand on each of them is written once
# more in Logic/Core/ShelfForms.cs: change both together. w and d are those of the space, sizes in metres.
ROWS = (.17, .515, .86)


def shelf(m, w, d):
    """The rack of every shop: slotted steel posts with bolts, and boards of plywood."""
    side, deep = w / 2 - .025, d / 2 - .035
    for s in (-1, 1):
        for z in (-1, 1):
            m.box(side * s, .655, z * deep, .05, 1.31, .05, "shutter_blue", r=.006, seg=1); m.box(side * s, .012, z * deep, .075, .024, .075, "shutter_blue", r=0)
        for i in range(11): m.box(side * s, .1 + .112 * i, -deep - .026, .014, .034, .004, "navy", r=0)
        for i in range(7): m.box((side + .026) * s, .13 + .17 * i, -deep, .004, .034, .014, "navy", r=0)
        for y in ROWS: m.box(side * s, y - .02, 0, .03, .05, d - .1, "shutter_blue", r=0)
    for y in (*ROWS, 1.287):
        m.box(0, y - .016, 0, w - .06, .032, d - .03, "wood_light", r=.006, seg=1); m.box(0, y - .02, -d / 2 + .014, w - .1, .046, .012, "wood", r=0)
        for s in (-1, 1): m.ball((side - .012) * s, y - .02, -deep - .028, .011, .011, .006, "white_plain", seg=5, rings=2)
    for s in (-1, 1): m.tube([(side * s, .22, deep), (-side * s, 1.1, deep)], .012, "shutter_blue", seg=4)


def ice_box(m, w, d):
    """The tall cooler for drinks of every shop: one door, a cold light and a grille."""
    b, top = .96, 1.6
    for s in (-1, 1): m.box((b / 2 - .035) * s, top / 2 + .02, .01, .07, top - .04, d - .05, "white_plain", r=.02, seg=1)
    m.box(0, .9, d / 2 - .05, b - .1, 1.36, .05, "glass", r=0); m.box(0, .14, .01, b - .06, .22, d - .06, "white_plain", r=0)
    m.box(0, top - .03, .01, b, .12, d - .04, "white_plain", r=.03, seg=2)
    f = -d / 2 + .022
    for s in (-1, 1): m.box((b / 2 - .045) * s, .87, f, .06, 1.24, .03, "steel_dark", r=.008, seg=1)  # The frame of the door.
    m.box(0, 1.505, f, b - .06, .05, .03, "steel_dark", r=.008, seg=1); m.box(0, .245, f, b - .06, .05, .03, "steel_dark", r=.008, seg=1)
    m.tube([(-b / 2 + .045, .72, f - .012), (-b / 2 + .045, .74, f - .045), (-b / 2 + .045, 1.02, f - .045), (-b / 2 + .045, 1.04, f - .012)], .014, "ink", seg=5)
    for i in range(4): m.box(0, .07 + .038 * i, -d / 2 + .034, b * .66, .016, .012, "steel_dark", r=0)
    for s in (-1, 1): m.box((b / 2 - .085) * s, .88, -d / 2 + .1, .012, 1.2, .02, "tube", r=0); m.box((b / 2 - .09) * s, .02, -d / 2 + .09, .07, .04, .07, "ink", r=0)
    for y in (.28, .585, .89, 1.195):
        m.box(0, y - .01, 0, b - .15, .02, d - .12, "glass", r=0); m.box(0, y - .012, -d / 2 + .062, b - .15, .03, .014, "white_plain", r=0)


def hanging(m, w, d):
    """A stand of wire on two feet, with strips of bags on coloured pegs."""
    side = w / 2 - .02; r = .1
    m.tube([(-side, .05, .1), (-side, 1.3 - r, .1), (-side + r * .3, 1.3 - r * .3, .1), (-side + r, 1.3, .1), (side - r, 1.3, .1), (side - r * .3, 1.3 - r * .3, .1), (side, 1.3 - r, .1), (side, .05, .1)], .022, "shutter_blue", seg=6)
    for s in (-1, 1): m.tube([(side * s, .02, -d / 2 + .06), (side * s, .05, -d / 2 + .16), (side * s, .07, .1), (side * s, .05, d / 2 - .1), (side * s, .02, d / 2 - .02)], .026, "shutter_blue", seg=6)
    n = 13
    for i in range(n): x = -side + 2 * side * (i + .5) / n; m.box(x, .73, .1, .009, 1.12, .009, "steel", r=0)
    for i in range(7): m.box(0, .19 + .175 * i, .092, 2 * side, .009, .009, "steel", r=0)
    m.box(0, 1.322, .1, w - .16, .02, .15, "shutter_blue", r=.006, seg=1)
    span = min(w - .1, 1.2)
    for k, y in enumerate((.2, .55, .9)):
        m.box(0, y - .008, -.02, w - .08, .012, .16, "steel", r=0); m.box(0, y + .012, -.1, w - .08, .01, .008, "steel_dark", r=0)
        for i in range(6):
            x = span * ((i + .5) / 6 - .5); m.box(x, y + .29, .06, .026, .06, .05, ("red", "yellow", "blue", "leaf_light", "pink", "orange")[(i + 2 * k) % 6], r=0)


def candy_stand(m, w, d):
    """Three wooden steps for jars, as they stand beside the till."""
    n = len(STEPS)
    for i, (y, z) in enumerate(STEPS):
        z *= d / .75
        m.box(0, y - .02, z, w - .02, .04, .2, "wood_light", r=.01, seg=1); m.box(0, y - .045, z - .098, w - .04, .06, .014, "wood", r=0)
        m.box(0, (y - .04) / 2 + .04, z - .07, w - .12, y - .12, .02, "wood", r=0, grain=0)
        for s in (-1, 1): m.box((w / 2 - .05) * s, (y - .04) / 2, z, .05, y - .04, .19, "wood", r=.006, seg=1)
        m.box(0, y + .025, z - .096, w - .06, .014, .012, "wood_dark", r=0)
    m.box(0, .52, d / 2 - .04, w - .02, 1.0, .04, "wood", r=.01, seg=1); m.box(0, 1.03, d / 2 - .09, w + .02, .04, .17, "wood_light", r=.012, seg=1)
    for s in (-1, 1): m.ball((w / 2 - .03) * s, .03, -d / 2 + .05, .035, .03, .035, "wood_dark", seg=6, rings=4)


STEPS = ((.24, -.24), (.46, -.04), (.68, .16))


def freezer(m, w, d):
    """The chest for ice cream: a blue rim, glass that slides, wheels and a little rust."""
    k = d / .75
    side = w / 2 - .03
    m.box(0, .3, 0, w - .04, .44, d - .05, "white_plain", r=.03, seg=2)
    for s in (-1, 1): m.box(side * s, .6, .0, .05, .2, d - .06, "white_plain", r=0)
    m.box(0, .56, -d / 2 + .045, w - .06, .12, .04, "white_plain", r=0); m.box(0, .66, d / 2 - .06, w - .06, .3, .07, "white_plain", r=0)
    m.box(0, .5, 0, w - .1, .03, d - .1, "glass", r=0)
    m.tube([(-side, .635, -d / 2 + .04), (side, .635, -d / 2 + .04)], .036, "blue", seg=6)
    m.box(0, .83, d / 2 - .09, w, .06, .17, "blue", r=.02, seg=2)
    curve = [(.635, -d / 2 + .04), (.74, -d / 2 + .13), (.81, -.08 * k), (.835, d / 2 - .12)]  # The curved edges the glass slides on.
    for s in (-1, 1):
        m.tube([(side * s, y, z) for y, z in curve], .032, "blue", seg=6)
        m.sheet([(side * s, .6, -d / 2 + .05), *[(side * s, y, z) for y, z in curve], (side * s, .6, d / 2 - .1)], "white_plain", both=True)
    m.tube([(0, y, z) for y, z in curve], .02, "blue", seg=5)
    for s in (-1, 1): m.box(s * .05, .765, -d / 2 + .175, .06, .02, .02, "white", r=0)  # Handles.
    for i in range(6): m.ball(-w * .4 + w * .16 * i, .525, -d / 2 + .12 + .12 * (i % 3), .09, .02, .07, "white", seg=6, rings=3)  # Frost.
    m.box(0, .33, -d / 2 + .022, w - .1, .05, .01, "blue", r=0); m.box(0, .27, -d / 2 + .022, w - .1, .02, .01, "red", r=0)
    for i in range(4): m.box(w / 2 - .19, .13 + .025 * i, -d / 2 + .022, .16, .01, .01, "steel_dark", r=0)
    for x, y, a, b in ((-.44, .13, .1, .03), (-.3, .12, .05, .02), (.2, .12, .07, .022), (.46, .46, .05, .03)): m.ball(x * w / 1.3, y, -d / 2 + .026, a, b, .006, "tin_rust", seg=6, rings=2)
    for s in (-1, 1):
        for z in (-1, 1): m.lathe([(0, -.02), (.045, -.02), (.045, .02), (0, .02)], "ink", (w / 2 - .12) * s, .045, (d / 2 - .1) * z, seg=8, rot=(0, 0, 90))


def bakery(m, w, d):
    """The show case of a cake shop: a cabinet of wood, a stone top, curved glass in gold and warm light."""
    k = d / .75
    m.box(0, .06, .01, w - .08, .12, d - .08, "wood_dark", r=0); m.box(0, .25, 0, w - .02, .3, d - .04, "wood", r=.012, seg=1)
    n = 4
    for i in range(n):
        x, wide = (w - .08) * ((i + .5) / n - .5), (w - .08) / n - .03
        m.box(x, .25, -d / 2 + .017, wide, .24, .016, "wood_light", r=.006, seg=1); m.box(x, .25, -d / 2 + .009, wide - .07, .17, .01, "cream", r=0)
    m.box(0, .42, 0, w + .02, .045, d, "white", r=.014, seg=1)
    side = w / 2 - .035
    curve = [(.44, -d / 2 + .035), (.72, -d / 2 + .04), (.92, -d / 2 + .1), (1.1, -d / 2 + .24), (1.2, -d / 2 + .46)]
    for s in (-1, 1):
        m.tube([(side * s, y, z) for y, z in curve], .016, "gold", seg=5); m.box(side * s, .82, d / 2 - .05, .035, .78, .035, "gold", r=0)
        m.sheet([(side * s, .44, d / 2 - .05), *[(side * s, y, z) for y, z in curve], (side * s, 1.2, d / 2 - .05)], "glass_pane", both=True)
    m.box(0, .8, d / 2 - .045, w - .08, .74, .02, "cream", r=0)
    m.tube([(-side, .45, -d / 2 + .035), (side, .45, -d / 2 + .035)], .014, "gold", seg=5); m.tube([(-side, 1.2, -d / 2 + .46), (side, 1.2, -d / 2 + .46)], .016, "gold", seg=5)
    m.box(0, 1.22, d / 2 - .13 * k, w, .045, .26 * k, "wood", r=.012, seg=1); m.box(0, 1.19, -d / 2 + .5, w - .12, .02, .05, "lamp", r=0)
    for y, z in ((.48, -.21), (.69, -.06), (.9, .09)):
        z *= k; m.box(0, y - .012, z + .02, w - .1, .02, .24, "white_plain", r=0); m.box(0, y - .004, z - .1, w - .1, .034, .012, "gold", r=0)
        m.box(0, y + .001, z + .02, w - .16, .006, .2, "cream", r=0)


def rice_stall(m, w, d):
    """Sloping bins of boards, sacks of jute full of rice, and a scoop."""
    k, f = d / .75, w / 1.3
    for i, (y, z) in enumerate(((.26, -.12), (.45, .07), (.64, .26))):
        z *= k; deep = d / 2 - .02 - (z - .1); mid = z - .1 + deep / 2
        m.box(0, y / 2 + .03, mid, w - .05, y - .06, deep, "wood", r=.008, seg=1, grain=0)
        m.box(0, y - .005, z, w - .09, .012, .18, "straw", r=0)
        m.box(0, y + .02, z - .1, w - .03, .075, .022, "wood_light", r=.005, seg=1)
        for s in (-1, 1): m.box((w / 2 - .03) * s, y + .04, z, .026, .11, .22, "wood_light", r=.005, seg=1)
        for x in (-1, 0, 1): m.box(x * w * .3, y - .05, z - .104, .03, .13, .012, "wood_dark", r=0)
    m.box(0, .7, d / 2 - .035, w - .02, .24, .035, "wood", r=.008, seg=1); m.box(0, .83, d / 2 - .075, w + .01, .035, .13, "wood_light", r=.01, seg=1)
    for s in (-1, 1): m.box((w / 2 - .08) * s, .035, .06, .08, .07, d - .22, "wood_dark", r=0)
    for x, r, h, c in ((-.45, .165, .27, "white"), (-.14, .13, .2, "banana")):
        x *= f; r *= f; z = -d / 2 + r * .8
        m.lathe([(0, 0), (r * .85, 0), (r, h * .3), (r * .95, h * .8), (r * .8, h)], "sack", x, 0, z, seg=10, sz=.8); m.lathe([(r * .8, h), (r * 1.02, h + .015), (r * .95, h + .05), (r * .76, h + .035)], "carton_light", x, 0, z, seg=10, sz=.8)
        m.ball(x, h + .02, z, r * .78, .05, r * .62, c, seg=10, rings=4)
    x = -.45 * f; m.tube([(x + .02, .32, -d / 2 + .1), (x + .1, .42, -d / 2 + .15)], .012, "steel_dark", seg=5); m.ball(x - .01, .315, -d / 2 + .1, .05, .02, .04, "steel", seg=7, rings=3)
    for x, low in ((.36, .14), (.5, .14)): m.ball(x * f, .15, -d / 2 + .118 * k + .02, .05, .035, .008, "leaf", seg=6, rings=2)


def pantry(m, w, d):
    """A rack of thick planks that leans back like a ladder, for bottles and heavy bags."""
    k = d / .75; rows = ((.16, -.2), (.5, -.06), (.84, .08))
    for s in (-1, 1):
        x = (w / 2 - .035) * s
        m.box(x, .6, -.0 * k, .055, 1.27, .08, "rattan_dark", r=.01, seg=1, rot=(18, 0, 0)); m.box(x, .61, d / 2 - .06, .055, 1.22, .07, "rattan_dark", r=.01, seg=1)
        for y in (.13, .47, .81): m.box(x, y - .02, .1 * k, .035, .05, d * .62, "rattan_dark", r=0)
    for y, z in rows:
        z *= k; m.box(0, y - .02, z + .02, w - .02, .04, .24, "rattan", r=.008, seg=1); m.box(0, y + .035, z - .105, w - .04, .03, .018, "rattan_dark", r=.005, seg=1)
        for i in range(3): m.box(0, y + .06 + .1 * i, d / 2 - .1, w - .09, .06, .018, "rattan", r=0)
    m.box(0, 1.2, d / 2 - .1, w + .02, .04, .17, "rattan", r=.01, seg=1); m.box(0, .07, -d / 2 + .1, w - .08, .06, .03, "rattan_dark", r=0)


def pallet(m, w, d):
    """Cartons of noodles on a pallet, piled like steps. The ones in front are cut open."""
    k = d / .75
    for x in (-1, 0, 1): m.box((w / 2 - .06) * x, .045, 0, .09, .07, d - .03, "rattan_dark", r=0)
    for i in range(5): m.box(0, .095, (d - .1) * (i / 4 - .5), w, .028, .1, "rattan", r=.005, seg=1)
    def whole(x, y, z, a, h, b):
        m.box(x, y + h / 2, z, a - .01, h - .006, b, "carton", r=.008, seg=1); m.box(x, y + h * .24, z - b / 2 - .001, a - .012, h * .34, .004, "red", r=0)
        m.box(x, y + h - .002, z, .05, .004, b - .01, "carton_light", r=0); m.ball(x, y + h * .58, z - b / 2 - .001, .05, .032, .005, "yellow", seg=8, rings=2)
    def opened(x, y, z, a, h, b):
        for s in (-1, 1): m.box(x + (a / 2 - .012) * s, y + h / 2, z, .014, h, b, "carton", r=0); m.box(x + (a / 2 + .012) * s, y + h - .03, z, .012, .075, b - .02, "carton_light", r=0, rot=(0, 0, 25 * s))
        m.box(x, y + h / 2, z + b / 2, a - .01, h, .014, "carton", r=0); m.box(x, y + h * .4, z - b / 2, a - .01, h * .8, .014, "carton", r=0); m.box(x, y + .015, z, a - .02, .01, b - .02, "wood_dark", r=0)
        m.box(x, y + h * .22, z - b / 2 - .008, a - .012, h * .32, .004, "red", r=0); m.box(x, y + h * .8 + .012, z - b / 2 - .035, a - .03, .012, .085, "carton_light", r=0, rot=(-28, 0, 0))
    for i in range(3):
        a = (w - .04) / 3; x = a * (i - 1)
        opened(x, .11, -.25 * k, a, .17, .22 * k); opened(x, .33, -.01 * k, a, .17, .22 * k)
        
    for s in (-1, 1): whole((w / 2 - .115) * s, .11, -.01 * k, .19, .22, .22 * k); whole((w / 2 - .115) * s, .11, .24 * k, .19, .44, .23 * k)  # Only what can be seen.
    a = (w * .72) / 3
    for i in range(3): opened(a * (i - 1), .55, .24 * k, a, .17, .22 * k)
    for s in (-1, 1): whole((w / 2 - w * .07) * s, .55, .24 * k, w * .125, .2, .2 * k)


def carousel(m, w, d):
    """A stand that turns, with rings of wire: what school children look for."""
    r = .25 * d / .75
    m.lathe([(0, 0), (.27, 0), (.29, .025), (.27, .05), (.08, .07), (0, .07)], "steel_dark", seg=14); m.lathe([(.026, .05), (.026, 1.42)], "steel", seg=7)
    for y in (.2, .6, 1.0):
        m.lathe([(.05, y + .06), (.05, y + .02)], "shutter_blue", seg=8)
        for q, h in ((r + .085, y - .004), (r + .1, y + .05)): m.tube([(q * a, h, q * b) for _, a, b in ring(12)] + [(0, h, q)], .009, "shutter_blue", seg=3)
        m.lathe([(r + .085, y - .012), (r - .08, y - .012)], "steel", seg=12)
        for i, a, b in ring(6, 30): m.tube([(.03 * a, y + .02, .03 * b), ((r + .1) * a, y - .004, (r + .1) * b), ((r + .1) * a, y + .05, (r + .1) * b)], .008, "shutter_blue", seg=3)
    m.lathe([(0, 1.36), (.2, 1.375), (.21, 1.39), (.2, 1.405), (0, 1.41)], "red", seg=14)


def market(m, w, d):
    """The stall for fruit and greens: three crates of green slats like steps, lined with banana leaves, the round scale
    of every market on top, and pumpkins below."""
    k, f = d / .75, w / 1.3
    for s in (-1, 1):
        x = (w / 2 - .035) * s
        for z, h in ((-.27, .33), (-.06, .55), (.14, .77), (.32, 1.0)): m.box(x, h / 2, z * k, .05, h, .045, "wood_dark", r=0)
        m.box(x, .1, .02, .04, .045, d - .1, "wood_dark", r=0)
    m.box(0, .11, .04 * k, w - .08, .022, d - .16, "wood", r=0)
    for y, z in ((.36, -.2), (.58, 0), (.8, .2)):
        z *= k
        m.box(0, y - .012, z, w - .06, .02, .22, "leaf_dark", r=0)
        for i, h in enumerate((-.035, .02)): m.box(0, y + h, z - .112, w - .01, .042, .018, "green_shutter", r=.004, seg=1)
        for s in (-1, 1): m.box((w / 2 - .012) * s, y + .015, z, .02, .11, .23, "green_shutter", r=.004, seg=1)
        for i in range(6):  # Tips of banana leaves over the edge.
            x = (w - .2) * (i / 5 - .5); q = .012 * (-1) ** i
            m.sheet([(x - .075, y + .046, z - .1), (x + .075, y + .046, z - .1), (x + .05 + q, y + .0, z - .127), (x + q, y - .045, z - .128), (x - .05 + q, y + .0, z - .127)], ("leaf", "leaf_light")[i % 2], both=True)
    m.box(0, 1.0, d / 2 - .06, w, .035, .13, "wood", r=.01, seg=1); m.box(0, .9, d / 2 - .03, w - .06, .17, .02, "wood_light", r=0)
    # The scale: a round face with one hand, a pan on top.
    z = d / 2 - .07
    m.box(0, 1.035, z, .16, .035, .12, "red", r=.008, seg=1); m.box(0, 1.12, z, .13, .14, .09, "red", r=.02, seg=2)
    m.lathe([(0, 0), (.066, 0), (.07, .012), (.0, .014)], "white", 0, 1.125, z - .042, seg=14, rot=(-90, 0, 0)); m.box(.012, 1.143, z - .06, .009, .05, .004, "ink", r=0, rot=(0, 0, -30)); m.ball(0, 1.125, z - .06, .01, .01, .006, "red", seg=6, rings=3)
    m.lathe([(0, 1.2), (.06, 1.2), (.13, 1.235), (.135, 1.232), (.06, 1.192), (0, 1.192)], "steel", 0, 0, z, seg=14, sz=.8); m.lathe([(.02, 1.18), (.02, 1.2)], "steel_dark", 0, 0, z, seg=6)
    for x, r, c in ((-.42, .125, "orange"), (-.17, .1, "orange_dark"), (.42, .12, "leaf")):
        x *= f; pz = -.17 * k
        m.ball(x, .12 + r * .72, pz, r, r * .74, r * .9, c, seg=10, rings=5); m.lathe([(.02, 0), (.012, .045), (0, .045)], "leaf_dark", x, .12 + r * 1.4, pz, seg=5)
    m.lathe([(0, 0), (.1, 0), (.13, .1), (.115, .1), (.1, .05)], "rattan", .13 * f, .12, -.17 * k, seg=10)
    for i in range(6): a = i * 2.4; q = .05 * min(1, i); m.ball(.13 * f + q * math.sin(a), .21, -.17 * k + q * math.cos(a), .04, .034, .038, ("brick", "plum_shirt")[i % 2], seg=6, rings=3)


KINDS = (("shelf", shelf), ("ice_box", ice_box), ("hanging", hanging), ("candy_stand", candy_stand), ("freezer", freezer),
         ("bakery", bakery), ("rice_stall", rice_stall), ("pantry", pantry), ("pallet", pallet), ("carousel", carousel), ("market", market))

# The goods on each, for the pictures in the shop: units, height, depth, width, how far they lean back, x. In a ring the depth is its radius.
FORMS = {
    "shelf": [(6, .17, -.235, 1.2, 0, 0), (6, .515, -.235, 1.2, 0, 0), (6, .86, -.235, 1.2, 0, 0)],
    "ice_box": [(5, .28, -.2, .8, 0, 0), (5, .585, -.2, .8, 0, 0), (4, .89, -.2, .8, 0, 0), (4, 1.195, -.2, .8, 0, 0)],
    "hanging": [(6, .2, -.03, 1.2, 0, 0), (6, .55, -.03, 1.2, 0, 0), (6, .9, -.03, 1.2, 0, 0)],
    "candy_stand": [(6, .24, -.24, 1.2, 0, 0), (6, .46, -.04, 1.2, 0, 0), (6, .68, .16, 1.2, 0, 0)],
    "freezer": [(6, .515, -.27, 1.14, 55, 0), (6, .515, -.12, 1.14, 55, 0), (6, .515, .03, 1.14, 55, 0)],
    "bakery": [(6, .485, -.21, 1.14, 50, 0), (6, .695, -.06, 1.14, 50, 0), (6, .905, .09, 1.14, 50, 0)],
    "rice_stall": [(5, .26, -.12, .95, 12, .11), (6, .45, .07, 1.14, 12, 0), (7, .64, .26, 1.2, 6, 0)],
    "pantry": [(6, .16, -.2, 1.16, 0, 0), (6, .5, -.06, 1.16, 0, 0), (6, .84, .08, 1.16, 0, 0)],
    "pallet": [(6, .15, -.25, 1.2, 10, 0), (6, .37, -.01, 1.2, 10, 0), (6, .59, .24, .88, 10, 0)],
    "market": [(6, .365, -.2, 1.16, 8, 0), (6, .585, 0, 1.16, 8, 0), (6, .805, .2, 1.16, 8, 0)],
    "carousel": [(6, .2, .25, 220, 0, 0), (6, .6, .25, 220, 0, 0), (6, 1.0, .25, 220, 0, 0)],
}


def filled(m, kind, goods, few=False):
    """Puts the goods where the game puts them. goods: one model for each row."""
    from mathutils import Matrix, Vector
    for (count, y, z, wide, lean, off), good in zip(FORMS[kind], goods):
        for i in range(count):
            if kind == "carousel":
                a = math.radians(wide * (i / (count - 1) - .5)); at, turn = Vector((z * math.sin(a), y, -z * math.cos(a))), Matrix.Rotation(-a, 3, "Y")
            else: at, turn = Vector((off + wide * ((i + .5) / count - .5), y, z)), Matrix.Rotation(math.radians(lean), 3, "X")
            first = len(m.v) // 3
            for k in range(0, len(good.v), 3):
                m.v.extend(turn @ Vector(good.v[k:k + 3]) + at); m.n.extend(turn @ Vector(good.n[k:k + 3]))
            m.uv += good.uv; m.p += good.p; m.c += good.c; m.t += [first + k for k in good.t]


def fixtures(model, have):
    """The shelves with goods on them: the pictures of the shop, and what the concept is compared with."""
    make = dict(KINDS)
    for kind, name, goods in (("ice_box", "ice_box", ("coffee", "soda", "soda", "coffee")), ("hanging", "hanging", ("melon_seed", "dried_squid", "snack")), ("candy_stand", "candy_jar", ("candy",) * 3),
                              ("freezer", "freezer", ("ice_cream",) * 3), ("bakery", "bakery", ("mooncake", "bread", "bread")), ("rice_stall", "rice_stall", ("egg", "rice", "rice")),
                              ("pantry", "pantry", ("tea", "detergent", "fish_sauce")), ("pallet", "pallet", ("noodle",) * 3), ("carousel", "carousel", ("top", "sandal", "notebook")), ("market", "market", ("mango", "greens", "mango"))):
        m = model("icon_shop_" + name); make[kind](m, 1.3, .75); filled(m, kind, [have["good_" + g] for g in goods])


def carton(model):
    # One metre high, because the view stretches it to how full the box is. The round edges are made at a usual height.
    m = model("prop_carton")
    usual = .24
    m.box(0, usual / 2, 0, .42, usual, .42, "carton", r=.012, seg=1)
    m.sheet([(-.045, .03, -.2115), (-.045, usual - .005, -.2115), (.045, usual - .005, -.2115), (.045, .03, -.2115)], "carton_light", facing=(0, 0, -1))
    m.sheet([(.09, .05, -.2115), (.09, .1, -.2115), (.17, .1, -.2115), (.17, .05, -.2115)], "paper", facing=(0, 0, -1))
    m.v = [v / usual if i % 3 == 1 else v for i, v in enumerate(m.v)]
    for i in range(0, len(m.n), 3):
        x, y, z = m.n[i], m.n[i + 1] * usual, m.n[i + 2]
        size = math.sqrt(x * x + y * y + z * z) or 1
        m.n[i:i + 3] = [x / size, y / size, z / size]
    m = model("prop_carton_lid")
    m.box(0, 0, 0, .435, .016, .435, "carton", r=.006, seg=1)
    m = model("prop_carton_flap")  # Hangs on its edge at z = 0.
    m.box(0, 0, -.11, .415, .014, .22, "carton_light", r=.005, seg=1)
    m = model("prop_carton_inside")
    m.box(0, 0, 0, .39, .004, .39, "wood_dark", r=0)


def counter(m):
    """Origin of the counter group; its middle is (.2, .97). The glass with sweets behind it looks to the street."""
    x0, x1, front, back = -1.23, 1.63, .68, 1.28
    mid, w = (x0 + x1) / 2, x1 - x0
    m.box(mid, .075, .98, w - .04, .15, .56, "wood_dark", r=.012, seg=1)
    m.box(mid, .18, .98, w, .07, .62, "wood", r=.014, seg=1)
    for i in range(4): m.box(x0 + w * (i + .5) / 4, .5, back - .02, w / 4 - .02, .6, .035, "wood_light", r=.008, seg=1)  # Planks at the side of the customers.
    for i in range(5):
        x = x0 + .035 + (w - .07) * i / 4
        m.box(x, .5, front, .06, .62, .06, "wood", r=.01, seg=1)
    for s in (-1, 1): m.box(mid + (w / 2 - .02) * s, .5, .98, .04, .62, .56, "wood", r=.01, seg=1)
    bay = (w - .07) / 4
    for k in range(4):  # What stands behind the glass, painted.
        m.picture("sweets", x0 + .035 + bay * (k + .5), .5, front - .024, bay - .05, .57, crop=(0, 0, 1, 1) if k % 2 == 0 else (1, 0, 0, 1))
    for k in range(4):  # Light on the glass.
        x = x0 + .16 + (w - .07) * k / 4
        for a, b in ((0, .03), (.07, .012)): m.sheet([(x + a, .24, front - .028), (x + a + .22, .76, front - .028), (x + a + .22 + b, .76, front - .028), (x + a + b, .24, front - .028)], "glass_pane", facing=(0, 0, -1))
    m.box(.93, .5, .6, 1.02, .56, .02, "paper", r=.006, seg=1, rot=(20, 0, 0))
    m.text("MAI\nBÁN CHỊU", .93, .508, .582, .285, "sign_red", rot=(20, 0, 0))
    m.box(mid, .845, .98, w + .06, .06, .7, "wood", r=.016, seg=1)
    for i in range(3): m.box(mid, .886, .98 + .235 * (i - 1), w + .12, .038, .23, "wood_light", r=.008, seg=1)
    jar(m, 1.16, .905, 1.12, .1, .29, "pink", "red", seg=12)
    jar(m, 1.42, .905, 1.1, .1, .33, "banana", "teal", seg=12)
    jar(m, 1.38, .905, .84, .085, .23, "coffee", "gold", seg=12)
    m.lathe([(0, 0), (.1, 0), (.12, .06), (.13, .06), (.105, -.0)], "rattan", .86, .905, 1.08, seg=10)
    for i in range(5): m.ball(.86 + .055 * math.sin(i * 1.3), .95 + .02 * (i == 4), 1.08 + .055 * math.cos(i * 1.3), .038, .03, .038, ("candle", "leaf_light", "banana")[i % 3], seg=6, rings=4)


def register(model):
    m = model("prop_register")  # Origin on the counter top, in the middle of the drawer.
    m.box(0, .115, .01, .48, .11, .38, "steel_dark", r=.018, seg=1)
    m.box(0, .195, .04, .44, .07, .3, "plastic", r=.025, seg=1)
    m.box(0, .25, .03, .42, .1, .27, "plastic", r=.03, seg=2, rot=(-24, 0, 0))
    m.picture("keys", -.05, .306, -.02, .27, .16, rot=(66, 0, 0), crop=(0, 0, 1, .86))
    m.box(.14, .315, -.01, .09, .02, .07, "leaf_light", r=0, rot=(-24, 0, 0))
    m.box(-.13, .4, .1, .13, .16, .012, "white", r=0, rot=(14, 0, 0))
    m.tube([(.12, .3, .12), (.12, .43, .12)], .016, "plastic_dark", seg=6)
    m.box(.12, .47, .12, .2, .1, .06, "plastic", r=.018, seg=1, rot=(-12, 0, 0))
    for z, a in ((.085, -12),): m.box(.12, .474, z, .16, .06, .012, "moss_dark", r=0, rot=(a, 0, 0))
    m = model("prop_till_drawer")
    m.box(0, 0, 0, .44, .085, .35, "steel", r=.014, seg=1)
    for s in (-1, 1): m.box(0, 0, .177 * s, .1, .022, .02, "steel_dark", r=.006, seg=1)
    m = model("prop_scanner")
    m.box(0, 0, 0, .3, .045, .26, "till", r=.018, seg=1)
    m.box(0, .024, 0, .22, .01, .17, "screen", r=0)


def desk(m):
    """Origin of the computer group. The screen looks along +x."""
    x, z = -1.1, .1
    for i in range(3): m.box(x - .2 + .2 * i, .685, z, .196, .05, .98, "wood_light", r=.01, seg=1)
    m.box(x, .63, z, .54, .06, .9, "wood", r=.008, seg=1)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box(x + .24 * sx, .31, z + .43 * sz, .06, .62, .06, "wood", r=.012, seg=1)
    m.box(x - .23, .14, z, .035, .05, .84, "wood_dark", r=0)
    m.box(x + .01, .42, z + .26, .46, .4, .34, "wood", r=.012, seg=1)
    for y in (.52, .34):
        m.box(x + .245, y, z + .26, .02, .15, .29, "wood_light", r=.006, seg=1)
        m.ball(x + .265, y, z + .26, .016, .016, .016, "gold", seg=6, rings=4)
    m.box(-1.16, .735, z, .28, .05, .32, "plastic_dark", r=.016, seg=1)
    m.box(-1.2, .985, z, .24, .44, .52, "plastic", r=.035, seg=2)
    m.box(-1.36, .975, z, .16, .34, .38, "plastic", r=.05, seg=1)
    for i in range(4): m.box(-1.36, 1.147, z - .12 + .08 * i, .11, .008, .035, "plastic_dark", r=0)
    m.box(-1.083, 1.0, z, .03, .33, .42, "plastic_dark", r=.01, seg=1)
    m.box(-1.07, 1.0, z, .02, .29, .38, "ink", r=.008, seg=1)
    m.picture("computer", -1.058, 1.0, z, .36, .27, rot=(0, -90, 0))
    m.ball(-1.07, .805, z + .19, .012, .012, .016, "leaf_light", seg=6, rings=4)
    m.box(-.94, .725, z - .02, .15, .03, .42, "plastic", r=.01, seg=1)
    for i in range(3):
        for j in range(5): m.box(-.98 + .042 * i, .744, z - .18 + .08 * j, .032, .012, .068, "white" if (i + j) % 6 else "teal_soft", r=0)
    m.ball(-.94, .73, z + .3, .045, .025, .032, "plastic", seg=9, rings=6)
    m.tube([(-.98, .725, z + .3), (-1.06, .72, z + .34), (-1.14, .72, z + .2)], .006, "plastic_dark", seg=3)
    plant(m, -1.12, .71, z - .39, .5, count=9)


def altar(m, x, z):
    """The little red house on the floor for the god of the soil and the god of wealth. Its open side looks to -z."""
    m.box(x, .035, z - .01, .54, .07, .48, "altar", r=.014, seg=1)
    m.box(x, .085, z, .48, .04, .42, "altar_gold", r=.008, seg=1)
    m.box(x, .4, z + .17, .42, .62, .03, "altar", r=0)
    m.picture("altar", x, .41, z + .152, .4, .58)
    for s in (-1, 1):
        m.box(x + .215 * s, .39, z + .03, .035, .6, .3, "altar", r=.008, seg=1)
        m.lathe([(.026, .1), (.026, .13), (.016, .15), (.024, .36), (.016, .58), (.026, .6), (.026, .66), (0, .66)], "altar_gold", x + .215 * s, 0, z - .15, seg=8)
    m.box(x, .7, z + .02, .56, .05, .44, "altar", r=.014, seg=1)
    m.box(x, .74, z + .03, .48, .04, .36, "altar_gold", r=.008, seg=1)
    m.box(x, .775, z + .03, .42, .05, .3, "altar", r=.014, seg=1)
    for i in range(5): m.ball(x - .16 + .08 * i, .635, z - .155, .045, .032 + .014 * (i % 2 == 0), .012, "altar_gold", seg=7, rings=3)
    # The two gods: round, laughing.
    for s, c in ((-1, "flag_gold"), (1, "leaf_light")):
        m.ball(x + .1 * s, .2, z + .06, .075, .09, .065, c, seg=9, rings=6)
        m.ball(x + .1 * s, .33, z + .05, .05, .052, .05, "skin", seg=8, rings=6)
        m.ball(x + .1 * s, .368, z + .06, .054, .03, .052, "ink", seg=7, rings=4)
        m.ball(x + .1 * s, .29, z + .012, .022, .03, .012, "white", seg=5, rings=3)
    # A bowl with incense, fruit, two red lamps.
    m.lathe([(0, 0), (.04, 0), (.055, .06), (.048, .06), (0, .05)], "plate_blue", x, .105, z - .11, seg=10)
    for k in (-1, 0, 1): m.tube([(x + .012 * k, .15, z - .11), (x + .03 * k, .3, z - .12)], .005, "candle", seg=3)
    m.lathe([(0, 0), (.05, 0), (.085, .025), (0, .02)], "white", x - .15, .105, z - .13, seg=9)
    for k, c in enumerate(("candle", "banana", "candle", "leaf_light")): m.ball(x - .18 + .04 * (k % 3) + .02 * (k == 3), .152 + .045 * (k == 3), z - .13 + .025 * (k == 1), .034, .032, .033, c, seg=7, rings=5)
    for s in (-1, 1): m.lathe([(0, 0), (.02, 0), (.026, .06), (.016, .075), (0, .11)], "candle", x + (.1 if s < 0 else .18), .105, z - .16, seg=7)


def stool(m, x, y, z, k=1.0):
    """The red plastic stool: a square seat with round corners and a hole, four legs that lean out, and a band around."""
    h = .465 * k
    m.box(x, y + h - .025, z, .31 * k, .05, .31 * k, "plastic_red", r=.022, seg=2)
    m.lathe([(.03, .0), (0, .0)], "brick", x, y + h + .001, z, seg=8, facing=(0, 1, 0))
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.tube([(x + .125 * k * sx, y + h - .03, z + .125 * k * sz), (x + .165 * k * sx, y + .005, z + .165 * k * sz)], [.038 * k, .026 * k], "plastic_red", seg=4)
    for s in (-1, 1):
        m.box(x, y + h * .42, z + .147 * k * s, .26 * k, .035, .018, "plastic_red", r=0)
        m.box(x + .147 * k * s, y + h * .42, z, .018, .035, .26 * k, "plastic_red", r=0)
        m.box(x, y + h - .07, z + .137 * k * s, .24 * k, .05, .018, "brick", r=0)
        m.box(x + .137 * k * s, y + h - .07, z, .018, .05, .24 * k, "brick", r=0)


def cup(m, metal, light):
    """Stands on a shelf whose goods sold well: design/gdd/trophies.md. Thick, for it is small on the screen."""
    m.box(0, .03, 0, .17, .06, .14, "wood_dark", r=.012, seg=1)
    m.lathe([(0, .06), (.055, .06), (.05, .075), (.022, .1), (.026, .135), (.07, .165), (.105, .22), (.115, .31), (.122, .325), (.105, .325), (.085, .24), (0, .2)], metal, seg=12)
    for s in (-1, 1): m.tube([(.1 * s, .3, 0), (.155 * s, .295, 0), (.16 * s, .235, 0), (.08 * s, .185, 0)], .014, metal, seg=5)
    m.ball(0, .255, -.105, .034, .034, .014, light, seg=8, rings=4)


def furniture(model):
    for name, metal, light in (("bronze", "pot_clay", "banana"), ("silver", "steel", "white"), ("gold", "gold", "sign_red")): cup(model("prop_cup_" + name), metal, light)
    for end, w, d in (("wide", 1.30, .75), ("small", .97, .68)):
        for kind, make in KINDS: make(model("prop_%s_%s" % (kind, end)), w, d)
    carton(model)
    m = model("prop_sign")  # One metre each way: the scene scales it.
    m.box(0, 0, 0, 1, 1, 1, "white_plain", r=0)
    counter(model("prop_counter"))
    register(model)
    desk(model("prop_computer"))
