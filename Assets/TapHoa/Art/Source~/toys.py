"""The toys of the gift machine, the machine itself and its small pictures. Childhood toys of Vietnam, as big as a stool so that
they can be seen from above. The front looks to -z. At most 850 triangles each. Rules: design/gdd/gift-machine.md."""
import math
from parts import blade, ring
from decor import FRONT, bench, legs


def stand(m, w=.34, d=.3, h=.12, colour="wood", top="wood_light"):
    m.box(0, h / 2, 0, w, h, d, colour, r=.012, seg=1); m.box(0, h + .012, 0, w + .04, .024, d + .04, top, r=0)
    return h + .024


def eyes(m, x, y, z, r=.03, tilt=0):
    for s in (-1, 1):
        m.ball(x * s, y, z, r, r * 1.15, r * .5, "white", seg=8, rings=5, rot=(0, -tilt * s, 0)); m.ball(x * s * 1.02, y, z - r * .42, r * .52, r * .62, r * .28, "ink", seg=6, rings=4, rot=(0, -tilt * s, 0))


def common(model):
    m = model("decor_pinwheel")  # Paper that turns in the wind.
    m.lathe([(0, 0), (.13, 0), (.15, .04), (.15, .17), (.13, .19), (0, .17)], "pot_clay", seg=12); m.tube([(0, .15, .02), (0, .86, 0)], .014, "wood_light", seg=5)
    for i in range(6):
        a, b = math.radians(60 * i), math.radians(60 * i + 52); r = .3
        p = [(0, .84, -.05), (r * math.sin(a), .84 + r * math.cos(a), -.04), (r * .92 * math.sin(b), .84 + r * .92 * math.cos(b), -.1), (.1 * math.sin(b), .84 + .1 * math.cos(b), -.1)]
        c = ("red", "banana", "leaf_light", "blue", "flower_light", "orange")[i]
        m.sheet([p[0], p[1], p[2]], c, both=True, facing=(0, .2, -1)); m.sheet([p[0], p[2], p[3]], "white", both=True, facing=(0, .2, -1))
    m.ball(0, .84, -.11, .035, .035, .03, "sign_red", seg=8, rings=5)

    m = model("decor_to_he")  # Figures of coloured rice dough on sticks.
    y = stand(m, .4, .24, .14)
    def stick(x, top): m.tube([(x, y - .02, 0), (x, top, 0)], .01, "straw", seg=4)
    stick(-.13, .42); stick(0, .52); stick(.13, .42)
    m.lathe([(0, 0), (.055, .02), (.075, .08), (.05, .14), (0, .16)], "red", -.13, .4, 0, seg=9)  # A rose.
    for i, x, z in ring(5): m.ball(-.13 + .05 * x, .49, .05 * z, .042, .05, .042, "flower" if i % 2 else "red", seg=6, rings=4)
    m.ball(-.13, .53, 0, .035, .03, .035, "flower_light", seg=6, rings=4); m.ball(-.07, .4, 0, .04, .012, .022, "leaf_light", seg=6, rings=3, rot=(0, 0, 24))
    m.ball(0, .58, 0, .06, .075, .05, "banana", seg=8, rings=6); m.ball(0, .69, -.01, .055, .055, .05, "skin", seg=8, rings=6); m.lathe([(.058, 0), (.04, .035), (0, .05)], "red", 0, .71, 0, seg=8)
    eyes(m, .02, .695, -.055, .011); m.ball(.075, .63, -.02, .05, .02, .02, "banana", seg=6, rings=3, rot=(0, 0, 50)); m.tube([(.1, .52, -.02), (.12, .8, -.02)], .009, "sign_red", seg=4)
    m.ball(.13, .5, 0, .06, .065, .08, "leaf_light", seg=8, rings=6); m.ball(.13, .58, -.04, .045, .045, .045, "leaf_light", seg=8, rings=5); m.lathe([(.016, 0), (0, .04)], "orange", .13, .575, -.08, seg=5, rot=(-90, 0, 0))
    m.ball(.13, .625, -.04, .012, .025, .03, "red", seg=5, rings=3); m.ball(.13, .53, .09, .03, .07, .02, "blue", seg=6, rings=4, rot=(30, 0, 0))
    for s in (-1, 1): m.ball(.13 + .025 * s, .59, -.077, .008, .008, .006, "ink", seg=4, rings=2)

    m = model("decor_paper_boat")  # Folded from a page of a school book.
    m.box(0, .02, 0, .66, .04, .4, "aqua", r=.015, seg=1); m.box(0, .045, 0, .6, .012, .34, "glass", r=0)
    a, b, h = .3, .11, .22
    for s in (-1, 1):
        m.sheet([(-a, .06 + h, 0), (a, .06 + h, 0), (a * .55, .05, b * s), (-a * .55, .05, b * s)], "white" if s < 0 else "paper", both=True, facing=(0, .4, s))
        m.sheet([(-.14, .19, .045 * s), (.14, .19, .045 * s), (0, .47, 0)], "white" if s < 0 else "paper", both=True, facing=(0, .4, s))
        for i in range(3): m.box(0, .1 + .035 * i, (b - .018 - .036 * i) * s * 1.05, .3 + .05 * i, .006, .004, "blue", r=0, rot=(20 * s, 0, 0))
    m.sheet([(-.145, .3, .0), (-.145, .2, .03), (-.02, .24, .03)], "paper", both=True, facing=(0, .2, -1))
    m.tube([(0, .45, 0), (0, .56, 0)], .006, "wood", seg=4); m.sheet([(0, .56, 0), (0, .49, 0), (.11, .525, 0)], "red", both=True, facing=(0, .2, -1))

    m = model("decor_marble_jar")  # A big jar of glass marbles.
    m.lathe([(0, 0), (.2, 0), (.22, .03), (.22, .36), (.17, .43), (.17, .46), (0, .46)], "glass", seg=14)
    for j in range(4):
        for i, x, z in ring(8, 22 * j): m.ball(.196 * x, .07 + .082 * j, .196 * z, .048, .048, .048, ("red", "blue", "banana", "leaf_light", "purple", "orange", "aqua")[(i * 3 + j * 2) % 7], seg=5, rings=4)
    m.lathe([(.185, .44), (.19, .5), (.17, .52), (0, .52)], "sign_red", seg=14)
    for i, (x, z, c) in enumerate(((-.27, -.12, "blue"), (.26, -.18, "banana"), (.1, -.28, "red"))): m.ball(x, .04, z, .04, .04, .04, c, seg=7, rings=5)

    m = model("decor_grasshopper")  # Woven from a coconut leaf.
    y = stand(m, .5, .28, .06)
    g, d = "leaf_light", "leaf"
    m.ball(0, y + .17, .02, .075, .075, .22, g, seg=9, rings=7); m.ball(0, y + .2, -.2, .065, .07, .065, g, seg=8, rings=6); eyes(m, .045, y + .23, -.24, .022, 20)
    for i in range(5): m.lathe([(.078 - .006 * i, -.008), (.084 - .006 * i, 0), (.078 - .006 * i, .008)], d, 0, y + .17, -.1 + .065 * i, seg=9, rot=(90, 0, 0))
    for s in (-1, 1):
        m.tube([(.05 * s, y + .17, .05), (.15 * s, y + .36, .14), (.17 * s, y, .24)], [.024, .018, .01], d, seg=5)
        for z in (-.12, -.02): m.tube([(.05 * s, y + .13, z), (.13 * s, y + .15, z), (.16 * s, y, z - .03)], .011, d, seg=4)
        m.tube([(.02 * s, y + .26, -.23), (.06 * s, y + .42, -.32), (.1 * s, y + .44, -.42)], .007, g, seg=4)
        m.ball(.035 * s, y + .245, .1, .02, .03, .2, d, seg=6, rings=5, rot=(-10, 6 * s, 0))

    m = model("decor_piggy_bank")  # The red clay pig with its slot.
    c = "sign_red"
    m.ball(0, .27, .02, .2, .19, .25, c, seg=14, rings=9)
    for sx in (-1, 1):
        for z in (-.12, .15): m.lathe([(.055, 0), (.06, .02), (.055, .14)], c, .1 * sx, 0, z, seg=7)
        m.lathe([(.05, 0), (.03, .06), (0, .09)], c, .1 * sx, .41, -.12, seg=6, rot=(-24, 0, -20 * sx)); m.ball(.1 * sx, .27, -.22, .03, .022, .016, "flower_light", seg=6, rings=4, rot=(0, -24 * sx, 0))
    m.lathe([(0, 0), (.06, 0), (.068, .02), (.062, .05), (0, .05)], "flower_light", 0, .28, -.21, seg=10, **FRONT)
    for s in (-1, 1): m.ball(.022 * s, .28, -.262, .01, .016, .005, "sign_red", seg=5, rings=3)
    eyes(m, .075, .36, -.2, .026, 22); m.box(0, .46, .04, .1, .008, .02, "ink", r=0)
    m.tube([(0, .3, .26), (.04, .35, .3), (0, .37, .31), (-.02, .33, .33)], .012, c, seg=5)
    for s in (-1, 1):
        for i, x, z in ring(5): m.ball(.187 * s, .29 + .045 * x, .06 + .045 * z, .01, .026, .026, "banana", seg=5, rings=3)
        m.ball(.192 * s, .29, .06, .012, .02, .02, "white", seg=5, rings=3)

    m = model("decor_drum_frog")  # The tin toy of the autumn feast: pull it and it drums.
    m.box(0, .06, 0, .44, .05, .3, "blue", r=.01, seg=1)
    for sx in (-1, 1):
        for z in (-.11, .11): m.lathe([(0, -.02), (.06, -.02), (.06, .02), (0, .02)], "banana", .235 * sx, .06, z, seg=9, rot=(0, 0, 90))
    m.ball(0, .24, .07, .12, .14, .1, "leaf_light", seg=10, rings=7); m.ball(0, .22, -.005, .08, .1, .05, "cream", seg=8, rings=5); m.ball(0, .42, .04, .12, .09, .1, "leaf_light", seg=10, rings=6)
    for s in (-1, 1): m.ball(.06 * s, .5, .02, .038, .04, .036, "leaf_light", seg=7, rings=5)
    eyes(m, .06, .505, -.008, .026); m.tube([(-.07, .4, -.05), (0, .375, -.064), (.07, .4, -.05)], .008, "ink", seg=4)
    m.lathe([(0, 0), (.1, 0), (.11, .04), (.1, .08), (0, .08)], "sign_red", 0, .09, -.1, seg=12); m.lathe([(.09, 0), (0, .004)], "cream", 0, .171, -.1, seg=12)
    for s in (-1, 1): m.tube([(.11 * s, .3, .03), (.16 * s, .27, -.05), (.06 * s, .21, -.1)], [.024, .02, .01], "leaf_light", seg=5); m.ball(.06 * s, .2, -.1, .018, .018, .018, "white", seg=5, rings=4)
    m.tube([(0, .07, -.15), (0, .04, -.3), (.05, .02, -.36)], .007, "red", seg=4)

    m = model("decor_dragonfly")  # Bamboo, it balances on its nose.
    m.lathe([(0, 0), (.13, 0), (.12, .03), (.03, .05), (.02, .42), (.028, .44), (0, .45)], "straw", seg=10)
    m.ball(0, .5, -.02, .045, .045, .06, "red", seg=8, rings=6); eyes(m, .035, .52, -.055, .02, 24); m.tube([(0, .485, -.06), (0, .45, -.03)], [.012, .004], "banana", seg=4)
    m.tube([(0, .5, 0), (0, .51, .1), (0, .5, .4)], [.034, .026, .014], "red", seg=6)
    for i in range(4): m.lathe([(.027 - .002 * i, -.006), (.03 - .002 * i, 0), (.027 - .002 * i, .006)], "banana", 0, .507, .13 + .06 * i, seg=6, rot=(90, 0, 0))
    for s in (-1, 1):
        for z, w, c, back in ((.02, .34, "leaf_light", -26), (.1, .3, "aqua", 4)):
            m.ball(.19 * s, .545, z + (-.06 if back < 0 else .02), w / 2, .012, .055, c, seg=10, rings=5, rot=(0, back * s, 5 * s)); m.ball(.27 * s, .556, z + (-.1 if back < 0 else .022), .035, .012, .026, "banana", seg=6, rings=3, rot=(0, back * s, 5 * s))

    m = model("decor_tin_frog")  # Wind it up and it jumps.
    c = "leaf"
    m.ball(0, .17, .04, .19, .13, .22, c, seg=12, rings=8, rot=(-14, 0, 0)); m.ball(0, .13, -.02, .165, .09, .21, "cream", seg=10, rings=6, rot=(-10, 0, 0))
    for s in (-1, 1): m.ball(.09 * s, .32, -.1, .055, .055, .05, c, seg=8, rings=5)
    eyes(m, .09, .33, -.14, .036, 10); m.tube([(-.13, .2, -.15), (0, .165, -.2), (.13, .2, -.15)], .01, "red", seg=4)
    for s in (-1, 1):
        m.ball(.18 * s, .1, .14, .06, .09, .13, c, seg=7, rings=5, rot=(0, -10 * s, 0)); m.box(.2 * s, .015, .04, .1, .03, .2, "banana", r=.01, seg=1, rot=(0, 12 * s, 0)); m.tube([(.12 * s, .15, -.1), (.17 * s, .03, -.17)], [.035, .024], c, seg=5); m.ball(.18 * s, .02, -.2, .045, .018, .05, "banana", seg=6, rings=3)
        for x, z in ((.09, .06), (.06, .17)): m.ball(x * s, .285 - .1 * z, z, .026, .012, .03, "banana", seg=6, rings=3)
    m.tube([(.17, .2, .08), (.27, .22, .08)], .012, "steel", seg=5)
    for s in (-1, 1): m.lathe([(.02, -.008), (.045, -.008), (.045, .008), (.02, .008)], "steel", .3, .22 + .042 * s, .08, seg=8, rot=(0, 0, 90))

    m = model("decor_milk_can")  # Portulaca in an old milk can.
    y = stand(m, .36, .36, .16, "wood_dark", "wood")
    m.lathe([(0, 0), (.13, 0), (.13, .26), (.115, .26), (.115, .22), (0, .22)], lambda c: "soil" if c.y > y + .2 and c.x ** 2 + c.z ** 2 < .012 else "white" if .05 < c.y - y < .2 else "blue", 0, y, 0, seg=14)
    m.lathe([(.132, .09), (.132, .17)], "sign_red", 0, y, 0, seg=14); m.box(0, y + .13, -.132, .1, .045, .008, "white", r=0)
    for j, (n, r, up) in enumerate(((7, .13, .26), (6, .09, .33), (3, .04, .39))):
        for i, x, z in ring(n, 25 * j): m.ball(r * x, y + up, r * z, .05, .035, .05, "leaf_light" if (i + j) % 2 else "leaf", seg=5, rings=4)
    for i, x, z in ring(8, 12):
        r, c = (.13, ("flower", "banana", "orange", "flower_light")[i % 4])
        m.ball(r * x, y + .31 + .05 * (i % 2), r * z, .042, .022, .042, c, seg=6, rings=3, rot=(30 * z, 0, -30 * x)); m.ball(r * 1.08 * x, y + .33 + .05 * (i % 2), r * 1.08 * z, .014, .012, .014, "banana" if c != "banana" else "orange", seg=4, rings=2)

    m = model("decor_palm_fan")  # The fan of every grandmother, on a stand.
    y = stand(m, .36, .2, .05); m.tube([(0, y, .03), (0, .34, 0)], [.018, .014], "wood", seg=5)
    n = 16; rim = [(.3 * math.sin(math.radians(a)), .5 + (.27 + .02 * (i % 2)) * -math.cos(math.radians(a)), -.012 if i % 2 else .012) for i, a in enumerate([28 + 304 * k / n for k in range(n + 1)])]
    for i in range(n): m.sheet([(0, .33, 0), rim[i], rim[i + 1]], "straw" if i % 2 else "straw_dark", both=True, facing=(0, .2, -1))
    m.tube(rim, .011, "wood_light", seg=4); m.tube([(0, .3, 0), (0, .77, 0)], .008, "wood", seg=4)
    m.box(0, .33, -.004, .07, .05, .03, "sign_red", r=0)
    for i, x, z in ring(5): m.ball(.035 * x, .56 + .035 * z, -.022, .024, .024, .008, "flower", seg=6, rings=3)
    m.ball(0, .56, -.028, .018, .018, .008, "banana", seg=6, rings=3)


def rare(model):
    m = model("decor_tin_ship")  # It runs on a candle in a basin of water.
    m.lathe([(0, .02), (.27, .02), (.33, .12), (.345, .13), (.32, .1), (0, .1)], lambda c: "aqua" if c.y < .115 and c.x ** 2 + c.z ** 2 < .09 and c.y > .09 else "steel", seg=18, sz=.72)
    m.lathe([(.3, .112), (0, .114)], "aqua", seg=18, sz=.72, facing=(0, 1, 0))
    m.box(0, .15, 0, .42, .09, .13, "sign_red", r=0); m.box(0, .2, 0, .46, .02, .15, "white", r=0)
    for s in (-1, 1): m.sheet([(-.21, .105, .065 * s), (-.21, .21, .075 * s), (-.33, .23, 0), (-.29, .105, 0)], "sign_red", both=True, facing=(0, .2, -1))
    m.sheet([(-.21, .21, -.075), (-.21, .21, .075), (-.33, .23, 0)], "white", both=True, facing=(0, .2, -1))
    m.box(.03, .255, 0, .24, .09, .1, "blue", r=0); m.box(-.02, .325, 0, .12, .05, .08, "banana", r=0)
    for i in range(4): m.lathe([(.016, 0), (0, .003)], "white", -.06 + .06 * i, .26, -.052, seg=7, **FRONT)
    m.lathe([(.03, 0), (.03, .1), (.022, .1), (0, .08)], lambda c: "ink" if c.y > .4 else "red", .09, .3, 0, seg=8); m.tube([(-.13, .21, 0), (-.13, .42, 0)], .006, "steel_dark", seg=4)
    m.sheet([(-.13, .42, 0), (-.13, .36, 0), (-.04, .36, 0), (-.04, .42, 0)], "flag_red", both=True, facing=(0, .2, -1)); m.ball(-.085, .39, 0, .015, .015, .005, "flag_gold", seg=5, rings=2)
    for x, y, r in ((.1, .45, .03), (.13, .5, .04), (.18, .56, .05)): m.ball(x, y, .01, r, r * .85, r, "white", seg=6, rings=4)

    m = model("decor_flute_kite")  # The big kite of the north, with bamboo flutes.
    y = stand(m, .4, .24, .06); m.tube([(0, y, .06), (0, .5, .05)], .016, "wood", seg=5)
    n = 14; pts = [(.44 * t, .72 - .1 * t * t) for t in [2 * i / n - 1 for i in range(n + 1)]]
    def deep(t): return .13 * (1 - abs(t) ** 2.2) + .004
    for i in range(n):
        t, u = 2 * i / n - 1, 2 * (i + 1) / n - 1; (x0, y0), (x1, y1) = pts[i], pts[i + 1]
        c = "sign_red" if abs(t + u) / 2 > .72 else "banana" if abs(t + u) / 2 > .42 else "orange"
        m.sheet([(x0, y0 + deep(t), 0), (x1, y1 + deep(u), 0), (x1, y1 - deep(u), 0), (x0, y0 - deep(t), 0)], c, both=True, facing=(0, .2, -1))
    m.tube([(x, y0, -.012) for x, y0 in pts[::2]], .009, "wood", seg=4); m.tube([(0, .88, 0), (0, .42, .01)], .009, "wood", seg=4)
    for s in (-1, 1): m.tube([(.05 * s, .43, .01), (.1 * s, .33, .02), (.05 * s, .24, .02), (.12 * s, .14, .03)], [.02, .016, .014, .004], "sign_red", seg=4)
    for k, (w, r) in enumerate(((.24, .035), (.17, .028), (.11, .02))):
        m.lathe([(0, -w / 2), (r, -w / 2), (r, w / 2), (0, w / 2)], "straw", 0, .87 + .055 * k, -.01, seg=8, rot=(0, 0, 90))
        for s in (-1, 1): m.lathe([(r * 1.05, -.012), (r * 1.05, .012)], "ink", s * w / 2, .87 + .055 * k, -.01, seg=8, rot=(0, 0, 90))
    m.ball(0, .72, -.02, .06, .06, .01, "white", seg=10, rings=3); m.ball(0, .72, -.03, .035, .035, .006, "sign_red", seg=8, rings=3)

    m = model("decor_carp_lantern")  # Glows at night.
    y = stand(m, .4, .24, .05, "wood_dark", "wood"); m.tube([(0, y, .02), (0, .34, .02)], .014, "wood", seg=5)
    c = lambda p: "silk_light" if p.y > .5 else "candle"
    m.ball(-.02, .5, 0, .27, .17, .11, c, seg=14, rings=9)
    for i in range(3):
        for j in range(-1, 2):
            for s in (-1, 1): m.lathe([(.032, 0), (0, .004)], "flag_gold", -.02 + .1 * i, .5 + .07 * j + (.03 if i % 2 else 0), (.106 - .012 * i - .025 * abs(j)) * s, seg=6, rot=(90 * s, 0, 0))
    for s in (-1, 1):
        m.sheet([(.22, .5, 0), (.44, .5 + .17 * s, .02), (.36, .5 + .03 * s, 0)], "flag_gold", both=True, facing=(0, .2, -1)); m.lathe([(.05, 0), (.04, .012), (0, .016)], "white", -.17, .54, .085 * s, seg=9, rot=(90 * s, 0, 0)); m.lathe([(.026, 0), (0, .006)], "ink", -.175, .54, .102 * s, seg=7, rot=(90 * s, 0, 0))
        m.sheet([(-.05, .43, .1 * s), (.08, .36, .17 * s), (.07, .45, .1 * s)], "flag_gold", both=True, facing=(0, .2, -1))
        m.tube([(-.27, .47, .03 * s), (-.34, .43, .06 * s), (-.35, .36, .07 * s)], .008, "flag_gold", seg=4)
    m.sheet([(-.12, .65, 0), (.0, .78, 0), (.12, .75, 0), (.14, .63, 0)], "flag_gold", both=True, facing=(0, .2, -1)); m.sheet([(-.03, .34, 0), (.08, .24, 0), (.12, .36, 0)], "flag_gold", both=True, facing=(0, .2, -1))
    m.lathe([(.03, -.02), (.045, 0), (.03, .02)], "sign_red", -.29, .48, 0, seg=8, rot=(0, 0, 90)); m.tube([(-.02, .67, 0), (-.02, .86, 0)], .006, "sign_red", seg=4)

    m = model("decor_ong_dia")  # The laughing mask that dances in front of the lion, with his fan.
    y = stand(m, .34, .26, .1, "sign_red", "altar_gold"); m.tube([(0, y, .03), (0, .3, .03)], .03, "wood", seg=6)
    m.ball(0, .48, .02, .235, .235, .2, "skin", seg=16, rings=11); m.ball(0, .67, .07, .17, .09, .15, "ink", seg=12, rings=5); m.ball(0, .75, .08, .05, .05, .05, "ink", seg=7, rings=5); m.lathe([(.05, -.01), (.06, 0), (.05, .01)], "red", 0, .73, .08, seg=8)
    for s in (-1, 1):
        m.ball(.1 * s, .43, -.135, .065, .06, .05, "blush", seg=8, rings=5); m.ball(.235 * s, .47, .03, .035, .075, .04, "skin", seg=7, rings=5)
        m.tube([(.045 * s, .52, -.172), (.085 * s, .55, -.168), (.13 * s, .52, -.145)], .011, "ink", seg=4); m.tube([(.04 * s, .59, -.165), (.09 * s, .615, -.152), (.14 * s, .59, -.125)], [.008, .013, .006], "ink", seg=4)
    m.ball(0, .47, -.18, .035, .035, .035, "skin_dark", seg=7, rings=5)
    m.ball(0, .37, -.145, .09, .045, .04, "sign_red", seg=10, rings=5); m.box(0, .385, -.18, .11, .02, .012, "white", r=0)
    for i, a in enumerate(range(-50, 60, 20)):
        r = math.radians(a); m.box(.27 + .1 * math.sin(r), .26 + .1 * math.cos(r), -.1, .042, .2, .008, "straw" if i % 2 else "straw_dark", r=0, rot=(0, 0, -a))
    m.tube([(.27, .27, -.1), (.27, .15, -.1)], .012, "wood", seg=4)

    m = model("decor_water_puppet")  # Chú Tễu, who opens every water puppet show.
    m.lathe([(0, 0), (.25, 0), (.27, .05), (.25, .06), (0, .06)], lambda c: "aqua" if c.y > .055 else "wood_dark", seg=16)
    for r in (.12, .18): m.lathe([(r, .064), (r + .012, .064)], "white", seg=16)
    m.lathe([(0, .06), (.15, .06), (.13, .16), (.1, .2), (0, .2)], "sign_red", seg=12); m.ball(0, .3, 0, .11, .13, .09, "skin", seg=10, rings=7)
    for s in (-1, 1):
        m.sheet([(.015 * s, .24, -.095), (.03 * s, .4, -.07), (.12 * s, .38, -.02), (.115 * s, .22, -.05)], "flag_gold", both=True, facing=(0, .2, -1)); m.tube([(.09 * s, .37, 0), (.2 * s, .36, -.03), (.23 * s, .46 if s > 0 else .28, -.08)], [.035, .03, .024], "flag_gold", seg=6); m.ball(.235 * s, .49 if s > 0 else .26, -.085, .028, .032, .025, "skin", seg=6, rings=4)
    m.ball(0, .52, 0, .105, .115, .1, "skin", seg=12, rings=8); m.ball(0, .595, .02, .085, .05, .08, "ink", seg=9, rings=5); eyes(m, .04, .535, -.09, .019)
    for s in (-1, 1): m.ball(.06 * s, .635, .02, .032, .036, .03, "ink", seg=7, rings=5); m.ball(.06 * s, .49, -.082, .02, .015, .01, "blush", seg=5, rings=3)
    m.tube([(-.04, .485, -.095), (0, .465, -.103), (.04, .485, -.095)], .008, "sign_red", seg=4); m.ball(0, .51, -.105, .014, .014, .014, "skin_dark", seg=5, rings=4)
    m.sheet([(.235, .5, -.09), (.235, .72, -.09), (.36, .68, -.09), (.34, .54, -.09)], "sign_red", both=True, facing=(0, .2, -1)); m.tube([(.235, .42, -.088), (.235, .74, -.088)], .009, "wood", seg=4)

    m = model("decor_tin_cyclo")  # A small cyclo bent from old cans.
    y = stand(m, .56, .34, .05)
    def rad(x, z, r):
        m.lathe([(r * .82, -.012), (r, -.012), (r, .012), (r * .82, .012)], "steel_dark", x, y + r, z, seg=14, rot=(90, 0, 0)); m.lathe([(.02, -.018), (.02, .018)], "steel", x, y + r, z, seg=6, rot=(90, 0, 0))
        for k in range(3): m.box(x, y + r, z, r * 1.7, .008, .006, "steel", r=0, rot=(0, 0, 60 * k))
    rad(.2, 0, .12); rad(-.12, .11, .1); rad(-.12, -.11, .1)
    m.tube([(.2, y + .12, 0), (.12, y + .3, 0), (-.05, y + .16, 0)], .012, "teal", seg=5); m.tube([(.12, y + .28, 0), (.2, y + .12, 0)], .01, "teal", seg=5); m.ball(.13, y + .33, 0, .05, .018, .035, "ink", seg=7, rings=3)
    m.tube([(.0, y + .36, -.09), (.0, y + .36, .09)], .01, "steel", seg=5); m.box(-.14, y + .15, 0, .2, .03, .19, "sign_red", r=0); m.box(-.12, y + .19, 0, .17, .05, .17, "flag_gold", r=.01, seg=1); m.box(-.04, y + .28, 0, .03, .22, .19, "sign_red", r=0, rot=(0, 0, -10))
    for s in (-1, 1): m.box(-.13, y + .23, .1 * s, .17, .025, .02, "sign_red", r=0); m.box(-.27, y + .1, .06 * s, .06, .012, .05, "steel", r=0)
    for i in range(4):
        a, b = math.radians(-10 + 38 * i), math.radians(28 + 38 * i); c = (-.05, y + .36); r = .15
        m.sheet([(c[0] + r * math.cos(a) * .2 - r * .9 * math.sin(a) * .9 + .06, c[1] + r * math.cos(a), -.105), (c[0] + r * math.cos(b) * .2 - r * .9 * math.sin(b) * .9 + .06, c[1] + r * math.cos(b), -.105), (c[0] + r * math.cos(b) * .2 - r * .9 * math.sin(b) * .9 + .06, c[1] + r * math.cos(b), .105), (c[0] + r * math.cos(a) * .2 - r * .9 * math.sin(a) * .9 + .06, c[1] + r * math.cos(a), .105)], "teal" if i % 2 else "teal_soft", both=True, facing=(0, .2, -1))


def epic(model):
    m = model("decor_xe_lam")  # The three-wheeled Lambro that carried whole markets. Two cells wide and deep.
    c, t = "shutter_blue", "cream"
    m.box(0, .3, .16, .92, .1, .84, "steel_dark", r=.02, seg=1); m.box(0, .56, .2, .94, .46, .8, c, r=.03, seg=1); m.box(0, .6, .2, .96, .1, .82, t, r=0)
    for s in (-1, 1):
        m.box(.482 * s, .86, .2, .01, .2, .7, "ink", r=0)
        for z in (-.12, .2, .52): m.box(.47 * s, .87, z, .03, .22, .03, t, r=0)
        m.lathe([(0, -.05), (.15, -.05), (.15, .05), (0, .05)], "tyre", .44 * s, .15, .34, seg=12, rot=(0, 0, 90)); m.lathe([(.08, 0), (0, .01)], "steel", .492 * s, .15, .34, seg=9, rot=(0, 0, -90 * s), facing=(s, 0, 0))
    m.box(0, 1.03, .16, 1.0, .09, .94, t, r=.035, seg=1)
    m.box(0, .5, -.34, .72, .36, .3, c, r=.07, seg=1); m.ball(0, .42, -.48, .2, .17, .12, c, seg=10, rings=7); m.box(0, .84, -.42, .74, .3, .03, "glass_pane", r=0, rot=(12, 0, 0))
    for s in (-1, 1): m.box(.37 * s, .84, -.4, .03, .36, .035, c, r=0, rot=(12, 0, 0)); m.lathe([(.05, 0), (.045, .03), (0, .04)], "lamp", .23 * s, .5, -.485, seg=9, **FRONT); m.ball(.3 * s, .4, -.49, .025, .02, .015, "orange", seg=6, rings=3)
    m.lathe([(.06, 0), (.055, .04), (0, .05)], "lamp", 0, .5, -.59, seg=10, **FRONT); m.lathe([(0, -.045), (.14, -.045), (.14, .045), (0, .045)], "tyre", 0, .14, -.46, seg=12, rot=(0, 0, 90)); m.box(0, .29, -.47, .16, .08, .28, t, r=.02, seg=1)
    m.box(0, .3, -.55, .18, .055, .012, "white", r=0)
    # The load on the roof: baskets, a mat and a hen that got away.
    m.lathe([(0, 0), (.13, 0), (.19, .16), (.17, .16), (0, .1)], "rattan", -.24, 1.07, .3, seg=10)
    for i, x, z in ring(5): m.ball(-.24 + .09 * x, 1.21, .3 + .09 * z, .06, .055, .06, "orange" if i % 2 else "leaf_light", seg=6, rings=4)
    m.lathe([(0, -.26), (.07, -.26), (.07, .26), (0, .26)], "straw", .2, 1.145, .36, seg=9, rot=(0, 0, 90)); m.box(.22, 1.17, .08, .34, .19, .22, "wood_light", r=0)
    m.ball(.2, 1.34, .06, .075, .075, .1, "hen", seg=8, rings=5); m.ball(.2, 1.43, .0, .045, .05, .045, "hen", seg=7, rings=5); m.ball(.2, 1.48, .0, .012, .025, .03, "red", seg=5, rings=3); m.lathe([(.014, 0), (0, .03)], "orange", .2, 1.425, -.04, seg=4, **FRONT)

    m = model("decor_fire_dragon")  # A dragon of silk and light, curled around the pearl.
    y = stand(m, .5, .4, .07, "altar", "altar_gold")
    n = 16; path = []
    for i in range(n + 1):
        t = i / n; a = math.radians(-200 + 470 * t); r = .17 - .04 * t; path.append((r * math.sin(a), y + .06 + .5 * t, r * .8 * math.cos(a)))
    m.tube(path, [.015 + .058 * min(1, i / 6) for i in range(n + 1)], lambda c: "silk_light" if int(c.y * 26) % 2 else "candle", seg=8)
    for i in range(3, n, 1):
        x, h, z = path[i]; k = 1 / max(.01, math.hypot(x, z)); m.lathe([(.024, 0), (0, .06)], "flag_gold", x + .05 * x * k, h + .045, z + .05 * z * k, seg=4)
    hx, hy, hz = path[-1]; hz -= .08; hx = 0; hy += .06
    m.ball(hx, hy, hz, .11, .1, .13, "silk_light", seg=12, rings=8); m.ball(hx, hy - .02, hz - .12, .075, .05, .07, "candle", seg=9, rings=6); m.ball(hx, hy - .065, hz - .09, .06, .025, .07, "flag_gold", seg=8, rings=4)
    eyes(m, .05, hy + .055, hz - .105, .028, 14)
    for s in (-1, 1):
        m.tube([(.05 * s, hy + .08, hz), (.09 * s, hy + .19, hz + .05), (.07 * s, hy + .27, hz + .08)], [.02, .014, .004], "flag_gold", seg=5); m.tube([(.09 * s, hy + .14, hz + .02), (.15 * s, hy + .18, hz)], [.01, .003], "flag_gold", seg=4)
        m.tube([(.04 * s, hy - .02, hz - .18), (.13 * s, hy - .05, hz - .24), (.17 * s, hy + .03, hz - .26)], [.008, .007, .003], "flag_gold", seg=4); m.ball(.03 * s, hy + .015, hz - .18, .018, .015, .014, "sign_red", seg=5, rings=3)
        for k in range(3): m.lathe([(.03, 0), (0, .1)], ("flag_gold", "candle", "flag_gold")[k], .1 * s, hy + .04 - .05 * k, hz + .05, seg=4, rot=(20 - 20 * k, 0, -80 * s))
    m.ball(0, y + .27, -.24, .065, .065, .065, "lamp", seg=11, rings=8); m.tube([(0, y, -.22), (0, y + .21, -.24)], .01, "altar_gold", seg=5)
    for k in range(3): m.lathe([(.022, 0), (0, .07)], "candle", .05 * (k - 1), y + .32, -.235, seg=4, rot=(0, 0, -30 * (k - 1)))

    m = model("decor_lucky_cat")  # Golden, and it waves for guests.
    g, d = "gold", "gold_dark"
    m.lathe([(0, 0), (.24, 0), (.25, .03), (.25, .09), (.23, .12), (0, .12)], lambda c: "altar_gold" if c.y > .1 else "sign_red", seg=16)
    m.ball(0, .33, .02, .2, .23, .18, g, seg=14, rings=10); m.ball(0, .31, -.06, .14, .17, .13, "banana", seg=10, rings=7); m.ball(0, .64, 0, .19, .165, .165, g, seg=14, rings=10)
    for s in (-1, 1):
        m.lathe([(.065, 0), (.03, .08), (0, .11)], g, .115 * s, .745, 0, seg=6, rot=(0, 0, -16 * s)); m.lathe([(.035, 0), (0, .07)], "sign_red", .115 * s, .76, -.028, seg=5, rot=(-8, 0, -16 * s))
        m.tube([(.045 * s, .655, -.152), (.075 * s, .68, -.146), (.105 * s, .655, -.132)], .01, "ink", seg=4); m.ball(.11 * s, .6, -.125, .03, .02, .015, "blush", seg=6, rings=3)
        for k in (-1, 1): m.tube([(.1 * s, .6 + .012 * k, -.14), (.21 * s, .605 + .03 * k, -.12)], .004, "ink", seg=3)
        m.ball(.1 * s, .15, -.13, .06, .04, .07, g, seg=8, rings=5)
    m.ball(0, .625, -.162, .018, .014, .012, "sign_red", seg=6, rings=3); m.tube([(-.035, .595, -.155), (0, .605, -.163), (.035, .595, -.155)], .007, "ink", seg=4)
    m.lathe([(.125, -.018), (.14, 0), (.125, .018)], "sign_red", 0, .5, .0, seg=14); m.ball(0, .475, -.14, .034, .034, .03, "flag_gold", seg=8, rings=6); m.box(0, .465, -.17, .03, .007, .004, "ink", r=0)
    m.tube([(-.16, .43, -.03), (-.24, .55, -.06), (-.235, .72, -.08)], [.05, .046, .042], g, seg=8); m.ball(-.235, .76, -.09, .055, .055, .05, g, seg=9, rings=6)
    for k in range(-1, 2): m.ball(-.235 + .028 * k, .785, -.135, .012, .014, .008, "blush", seg=5, rings=3)
    m.lathe([(0, 0), (.085, 0), (.085, .02), (0, .02)], "flag_gold", .08, .3, -.2, seg=14, sz=1.35, **FRONT); m.box(.08, .3, -.223, .04, .04, .006, d, r=0); m.tube([(.17, .42, -.04), (.2, .33, -.14), (.13, .28, -.2)], [.046, .042, .036], g, seg=7)


def machine(model):
    """In front of the shop, at the wall: a red box on legs with a big ball of eggs."""
    m = model("gift_machine")
    legs(m, .22, .16, .09, "ink", .06)
    m.box(0, .36, 0, .58, .56, .46, "sign_red", r=.045, seg=2); m.box(0, .67, 0, .62, .07, .5, "flag_gold", r=.025, seg=1)
    m.box(0, .37, -.235, .46, .42, .02, "cream", r=.01, seg=1)
    m.lathe([(.075, 0), (.08, .015), (.07, .03), (0, .034)], "steel", -.1, .42, -.243, seg=14, **FRONT); m.box(-.1, .42, -.29, .13, .035, .035, "steel_dark", r=.012, seg=1, rot=(0, 0, 28)); m.box(.12, .47, -.25, .07, .1, .02, "steel_dark", r=0); m.box(.12, .47, -.262, .012, .05, .006, "ink", r=0)
    m.box(.1, .26, -.25, .17, .13, .02, "ink", r=.012, seg=1); m.ball(.1, .235, -.28, .055, .062, .05, "banana", seg=9, rings=6)
    m.text("QUÀ", -.12, .27, -.248, .13, "sign_red")
    eggs = ("red", "banana", "leaf_light", "blue", "flower_light", "orange", "aqua", "purple")
    m.lathe([(.26, 0), (.31, .1), (.325, .2), (.3, .31), (.22, .4), (.1, .45), (0, .455)], "glass", 0, .7, 0, seg=16, crease=80)
    k = 0
    for h, r, n in ((.785, .262, 9), (.885, .285, 10), (.985, .278, 9)):
        for i, x, z in ring(n, 17 * k): m.ball(r * x, h, r * z, .072, .08, .072, eggs[(i * 3 + k * 5) % 8], seg=7, rings=5)
        k += 1
    m.lathe([(.13, 0), (.15, .03), (.12, .07), (.04, .1), (0, .1)], "sign_red", 0, 1.13, 0, seg=14); m.ball(0, 1.27, 0, .05, .05, .05, "flag_gold", seg=8, rings=6)
    m.box(0, 1.36, 0, .5, .2, .03, "sign_red", r=.02, seg=1); m.text("TRỨNG QUÀ", 0, 1.36, -.02, .125, "sign_glow")
    for i in range(7): m.ball(-.225 + .075 * i, 1.475, 0, .018, .018, .018, "lamp" if i % 2 else "candle", seg=6, rings=4)


def icons(model):
    """Pictures of the card and the money pill, no models of the shop."""
    m = model("icon_gift_ticket")
    m.box(0, .3, 0, .78, .42, .04, "flower_light", r=.02, seg=1, rot=(0, 0, 12)); m.box(-.02, .3, -.026, .5, .3, .012, "white", r=0, rot=(0, 0, 12))
    m.ball(-.02, .3, -.05, .1, .125, .05, "banana", seg=12, rings=8, rot=(0, 0, 12)); m.lathe([(.102, -.012), (.106, 0), (.102, .012)], "red", -.02, .3, -.05, seg=12, sz=.5, rot=(0, 0, 12))
    for s in (-1, 1): m.lathe([(.05, -.03), (.05, .03), (0, .03)], "sign_red", .39 * s * math.cos(math.radians(12)), .3 + .39 * s * math.sin(math.radians(12)), -.01, seg=10, rot=(90, 0, 0))
    m = model("icon_gift_shell")  # Half an egg.
    m.lathe([(0, 0), (.13, .02), (.24, .11), (.29, .25), (.29, .31), (.26, .31), (.26, .25), (.2, .13), (0, .05)], "banana", seg=18)
    for i, x, z in ring(9): m.lathe([(.05, 0), (0, .07)], "banana", .275 * x, .3, .275 * z, seg=4)
    m = model("icon_gift_egg")
    m.lathe([(0, 0), (.14, .015), (.25, .1), (.3, .24), (.3, .34)], "flower_light", seg=22, crease=80); m.lathe([(.305, .32), (.32, .34), (.32, .38), (.305, .4)], "white", seg=22); m.lathe([(.3, .38), (.27, .55), (.18, .7), (.08, .765), (0, .775)], "banana", seg=22, crease=80)
    for i, x, z in ring(6, 180): m.ball(.262 * x, .52, .262 * z, .04, .04, .03, "red", seg=7, rings=4, rot=(0, math.degrees(math.atan2(x, z)), 0))
    m = model("icon_gift_guests")
    for x, z, c, h in ((-.2, .1, "aqua", "hair"), (.2, .1, "banana", "ink"), (0, -.12, "red", "hair_light")):
        m.lathe([(0, 0), (.18, 0), (.17, .16), (.09, .27), (0, .29)], c, x, 0, z, seg=12, sz=.7); m.ball(x, .4, z, .125, .13, .12, "skin", seg=12, rings=8); m.ball(x, .46, z + .02, .135, .1, .13, h, seg=12, rings=7)
    m = model("icon_gift_shelf")
    for x in (-.36, .36): m.box(x, .34, 0, .05, .68, .26, "wood", r=.01, seg=1)
    for y in (.1, .42): m.box(0, y, 0, .72, .05, .28, "wood_light", r=.01, seg=1)
    for i, c in enumerate(("red", "banana", "blue")): m.box(-.22 + .22 * i, .22, 0, .16, .19, .16, c, r=.02, seg=1); m.box(-.22 + .22 * i, .54, 0, .16, .19, .16, ("leaf_light", "orange", "flower_light")[i], r=.02, seg=1)


# How round each one may be, so that it stays under 850 triangles. 1 is as written above.
ROUND = {"decor_to_he": .86, "decor_marble_jar": .8, "decor_grasshopper": .92, "decor_piggy_bank": .88, "decor_drum_frog": .88,
         "decor_dragonfly": .88, "decor_tin_frog": .84, "decor_milk_can": .82, "decor_ong_dia": .84, "decor_water_puppet": .83,
         "decor_xe_lam": .58, "decor_fire_dragon": .77, "decor_lucky_cat": .68, "gift_machine": .74}


def rounder(model):
    """A model whose round pieces have fewer sides."""
    def build(name):
        m, k = model(name), ROUND.get(name, 1)
        sheet = m.sheet

        # Paper is thin: it must not lie in its own shade.
        def paper(*a, **more):
            m.ghost = True; sheet(*a, **more); m.ghost = False
        m.sheet = paper
        if k == 1: return m
        ball, lathe, tube = m.ball, m.lathe, m.tube
        m.ball = lambda *a, seg=12, rings=8, **more: ball(*a, seg=max(4, round(seg * k)), rings=max(3, round(rings * k)), **more)
        m.lathe = lambda *a, seg=12, **more: lathe(*a, seg=max(4, round(seg * k)), **more)
        m.tube = lambda *a, seg=6, **more: tube(*a, seg=max(3, round(seg * k)), **more)
        return m
    return build


def more_icons(model):
    m = model("icon_gift_hot")  # A flame: guests want it now.
    m.lathe([(0, 0), (.16, .03), (.25, .15), (.24, .28), (.14, .44), (.05, .6), (0, .7)], "candle", seg=16, sz=.6, crease=80)
    m.lathe([(0, 0), (.1, .02), (.15, .11), (.13, .21), (.05, .34), (0, .4)], "banana", 0, .03, -.13, seg=14, sz=.5, crease=80)
    m = model("icon_gift_machine")
    machine(lambda name: m)


def toys(model):
    model = rounder(model)
    common(model); rare(model); epic(model); machine(model); icons(model); more_icons(model)
