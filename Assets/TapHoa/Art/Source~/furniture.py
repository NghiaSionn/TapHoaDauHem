"""Shelves, the counter with its glass, the cash register, the desk with the old computer, the altar on the floor and the plastic
stool, after design/art/concept/04-noi-that-va-hem.png. Sizes and places are those the game counts on."""
import math
from parts import jar, plant


# Every kind of shelf holds three rows of goods on the same heights, so the game only changes the mesh.
ROWS = (.17, .515, .86)


def shelf(m, w, d):
    side = w / 2 - .03
    for s in (-1, 1):
        for z in (-1, 1): m.box(side * s, .625, z * (d / 2 - .035), .06, 1.25, .07, "wood", r=.012, seg=1)
        for y in (.14, .485, 1.17): m.box(side * s, y, 0, .035, .07, d - .1, "wood", r=0)
        m.box((side - .004) * s, .66, 0, .024, 1.02, d - .1, "wood_light", r=0)
    n = 4  # Planks behind the goods.
    for i in range(n): m.box(-w / 2 + .06 + (w - .12) * (i + .5) / n, .64, d / 2 - .04, (w - .12) / n - .006, 1.16, .03, "wood_dark", r=0)
    for y in ROWS:
        m.box(0, y - .02, 0, w - .06, .04, d - .05, "wood_light", r=.008, seg=1)
        m.box(0, y - .012, -d / 2 + .012, w - .02, .06, .03, "wood", r=.01, seg=1)
    m.box(0, .06, -d / 2 + .05, w - .12, .08, .03, "wood_dark", r=0)
    m.box(0, 1.262, .01, w + .06, .05, d + .03, "wood", r=.014, seg=1)


def ice_box(m, w, d):
    """Steps of old foam boxes, full of ice."""
    for s in (-1, 1): m.box((w / 2 - .035) * s, .6, .02, .07, 1.2, d - .04, "aqua", r=.02, seg=1); m.box((w / 2 - .035) * s, 1.215, .02, .085, .035, d - .02, "white_plain", r=.01, seg=1)
    m.box(0, .62, d / 2 - .05, w - .1, 1.2, .05, "glass", r=0)
    for k, y in enumerate(ROWS):
        m.box(0, y - .075, 0, w - .14, .13, d - .06, "white_plain", r=.014, seg=1)
        m.box(0, y - .07, -d / 2 + .02, w - .13, .045, .016, "aqua", r=0)
        n = 9
        for i in range(n):
            x = -w / 2 + .12 + (w - .24) * i / (n - 1)
            m.box(x, y - .004, -d / 2 + .075 + .02 * ((i * 5 + k) % 3), .075, .045, .07, ("glass", "white_plain", "jar")[(i + k) % 3], r=0, rot=(14 * ((i + k) % 3 - 1), 31 * i + 17 * k, 11 * ((i * 2 + k) % 3 - 1)))
    m.box(0, 1.262, .02, w + .03, .05, d, "aqua", r=.014, seg=1)
    for i in range(5): m.lathe([(.02, .0), (.014, -.05), (.0, -.1 - .03 * (i % 2))], "white_plain", -w * .36 + w * .18 * i, 1.245, -d / 2 + .035, seg=5)


def hanging(m, w, d):
    """Bamboo poles with strings and clothes pegs, in front of an old mat."""
    for s in (-1, 1):
        x = (w / 2 - .035) * s
        m.tube([(x, 0, -d / 2 + .05), (x, 1.27, -d / 2 + .1)], .024, "rattan", seg=6); m.tube([(x, 0, d / 2 - .04), (x, 1.27, -d / 2 + .1)], .024, "rattan", seg=6)
        for y in (.4, .8, 1.15): m.lathe([(.026, y), (.031, y + .012), (.026, y + .024)], "rattan_dark", x, 0, -d / 2 + .05 + .04 * y, seg=6)
    m.box(0, .66, d / 2 - .16, w - .1, 1.16, .012, "straw", r=0, rot=(-13, 0, 0))
    for i in range(5): m.box(0, .24 + .22 * i, d / 2 - .078 - .051 * i, w - .1, .022, .012, "straw_dark", r=0, rot=(-13, 0, 0))
    m.tube([(-w / 2 - .03, 1.255, -d / 2 + .1), (w / 2 + .03, 1.255, -d / 2 + .1)], .026, "rattan", seg=6)
    for y in ROWS:
        z = -d / 2 + .14
        m.box(0, y - .012, z, w - .07, .024, .15, "rattan", r=0)  # The goods stand on a split pole, and hang from a string.
        line = y + .315; m.tube([(-w / 2 + .05, line, z), (0, line - .014, z), (w / 2 - .05, line, z)], .006, "bike_red", seg=4)
        for i in range(6):
            x = (w - .16) * (i / 5 - .5) * .92; m.box(x, line - .012, z - .004, .02, .06, .026, ("leaf_light", "yellow", "pink", "blue")[(i + int(y * 10)) % 4], r=0)


def candy_stand(m, w, d):
    """A glass case with a scalloped roof in red and white."""
    for s in (-1, 1):
        m.box((w / 2 - .03) * s, .62, -d / 2 + .04, .05, 1.24, .05, "pink", r=.012, seg=1); m.box((w / 2 - .03) * s, .62, d / 2 - .04, .05, 1.24, .05, "pink", r=.012, seg=1)
        m.box((w / 2 - .03) * s, .62, 0, .012, 1.1, d - .12, "glass_pane", r=0)
    m.box(0, .62, d / 2 - .035, w - .08, 1.16, .03, "cream", r=0)
    for i in range(6): m.box(-w / 2 + .12 + (w - .24) * i / 5, .62, d / 2 - .053, .05, 1.14, .006, "blush", r=0)
    for y in ROWS:
        m.box(0, y - .02, 0, w - .06, .04, d - .05, "white_plain", r=.008, seg=1); m.box(0, y - .014, -d / 2 + .014, w - .03, .055, .026, "pink", r=.008, seg=1)
    m.box(0, .06, -d / 2 + .05, w - .1, .1, .03, "flower", r=0)
    n = 8; step = (w + .08) / n
    for i in range(n):
        x = -w / 2 - .04 + step * (i + .5); c = ("red", "white_plain")[i % 2]
        m.box(x, 1.262, 0, step, .045, d + .04, c, r=0); m.ball(x, 1.243, -d / 2 - .02, step / 2, .055, .016, c, seg=8, rings=4)


def freezer(m, w, d):
    """An upright ice-cream freezer with round corners, a light inside and frost."""
    for s in (-1, 1): m.box((w / 2 - .045) * s, .635, .01, .09, 1.27, d - .02, "white_plain", r=.03, seg=2); m.box((w / 2 - .045) * s, .635, -d / 2 + .012, .03, 1.1, .012, "blue", r=0)
    m.box(0, .62, d / 2 - .05, w - .1, 1.2, .06, "glass", r=0); m.box(0, .06, 0, w - .1, .12, d - .04, "blue", r=.01, seg=1)
    for i in range(5): m.box(0, .03 + .018 * i, -d / 2 + .016, w * .5, .006, .01, "navy", r=0)
    for k, y in enumerate(ROWS):
        m.box(0, y - .014, .01, w - .16, .026, d - .08, "white_plain", r=0)
        for i in range(8): m.box(-w / 2 + .13 + (w - .26) * i / 7, y - .008, -d / 2 + .036, .012, .034, .02, "steel", r=0)
        m.box(0, y - .012, -d / 2 + .03, w - .16, .012, .016, "steel", r=0)
    m.box(0, 1.262, .0, w + .02, .08, d, "blue", r=.03, seg=2); m.box(0, 1.2, -d / 2 + .05, w - .2, .02, .03, "tube", r=0)
    for i in range(7): m.ball(-w / 2 + .14 + (w - .28) * i / 6, 1.205, -d / 2 + .1, .075, .03 + .012 * (i % 3), .05, "white_plain", seg=7, rings=3)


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
        for kind, make in (("shelf", shelf), ("ice_box", ice_box), ("hanging", hanging), ("candy_stand", candy_stand), ("freezer", freezer)): make(model("prop_%s_%s" % (kind, end)), w, d)
    for kind, make in (("ice_box", ice_box), ("hanging", hanging), ("candy_jar", candy_stand), ("freezer", freezer)): make(model("icon_shop_" + kind), 1.0, .6)  # On the cell in the shop.
    carton(model)
    m = model("prop_sign")  # One metre each way: the scene scales it.
    m.box(0, 0, 0, 1, 1, 1, "white_plain", r=0)
    counter(model("prop_counter"))
    register(model)
    desk(model("prop_computer"))
