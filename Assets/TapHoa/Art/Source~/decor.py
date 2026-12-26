"""What the player buys, after design/art/concept/02-trang-tri-1.png and 03-trang-tri-2.png. The back wall is at +z, the front
looks to -z. At most 700 triangles each, most have far fewer. The lion head has a picture of its own, see lion/."""
import math
from parts import blade, plant, pot, ring
import furniture

FRONT = dict(rot=(-90, 0, 0))  # Turns a lathe so that its top looks to -z.


def legs(m, w, d, h, colour, thick=.05, lean=1.0, y=0):
    for sx in (-1, 1):
        for sz in (-1, 1):
            if lean == 1: m.box(w * sx, y + h / 2, d * sz, thick, h, thick, colour, r=0)
            else: m.tube([(w * sx, y + h, d * sz), (w * lean * sx, y + .005, d * lean * sz)], thick * .62, colour, seg=4)


def rails(m, w, d, y, colour, thick=.03):
    for s in (-1, 1): m.box(0, y, d * s, 2 * w, thick, thick * .8, colour, r=0); m.box(w * s, y, 0, thick * .8, thick, 2 * d, colour, r=0)


def bench(m, x, z, w, d, h, colour="wood", top="wood_light", planks=1, bevel=True):
    """A small wooden table or stool."""
    for i in range(planks): m.box(x, h - .02, z + d * ((i + .5) / planks - .5), w, .04, d / planks - .004, top, r=.01 if bevel else 0, seg=1)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box(x + (w / 2 - .045) * sx, h / 2 - .02, z + (d / 2 - .045) * sz, .045, h - .04, .045, colour, r=0)


def wheel(m, x, y, z, r, seg=8, thick=.045, side=1):
    m.lathe([(0, -thick / 2), (r, -thick / 2), (r, thick / 2), (0, thick / 2)], "tyre", x, y, z, seg=seg, rot=(0, 0, 90))
    m.lathe([(r * .55, 0), (0, .004)], "steel", x + side * (thick / 2 + .003), y, z, seg=seg, rot=(0, 0, -90 * side), facing=(side, 0, 0))


def fruit(m, x, y, z, r, colour, seg=6, rings=4, high=.94): m.ball(x, y, z, r, r * high, r, colour, seg=seg, rings=rings)


def bananas(m, x, y, z, k=1, count=4, turn=0):
    for i in range(count):
        a = math.radians(turn + 20 * (i - (count - 1) / 2))
        u, w = math.sin(a), math.cos(a)
        m.tube([(x, y + .07 * k, z), (x + .06 * k * u, y + .02 * k, z - .07 * k * w), (x + .07 * k * u, y + .02 * k + .01 * i * k, z - .14 * k * w), (x + .06 * k * u, y + .06 * k, z - .19 * k * w)],
               [.01 * k, .024 * k, .022 * k, .007 * k], "banana", seg=4)


def basket(m, x, y, z, r, h, seg=12):
    m.lathe([(0, 0), (r * .7, 0), (r * .97, h * .75), (r * 1.03, h), (r * .9, h), (r * .8, h * .6), (0, h * .55)], lambda c: "rattan_dark" if c.y > y + h * .86 else "rattan", x, y, z, seg=seg)


def shirt(m, x, y, z, k, colour, stripe=None):
    """A T-shirt on a hanger, seen from the front."""
    m.box(x, y - .2 * k, z, .22 * k, .3 * k, .035, colour, r=0)
    for s in (-1, 1): m.box(x + .14 * k * s, y - .11 * k, z, .1 * k, .12 * k, .032, colour, r=0, rot=(0, 0, 32 * s))
    m.sheet([(x - .05 * k, y - .05 * k, z - .0185), (x + .05 * k, y - .05 * k, z - .0185), (x, y - .1 * k, z - .0185)], "wood_dark", facing=(0, 0, -1))
    if stripe:
        for i in range(3): m.box(x, y - (.15 + .08 * i) * k, z, .224 * k, .022, .037, stripe, r=0)


def shop_basket(m, y=0, colour="red", yaw=0, full=True, folded=False):
    """A plastic shopping basket, wider at the top, with slots in its sides and two handles that lie down. In a stack
    only the top one has an inside."""
    c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    def at(x, h, z): return (x * c + z * s, y + h, z * c - x * s)
    low, high, lx, lz, hx, hz = .0, .19, .19, .125, .235, .165
    def ring4(x, h, z): return [at(-x, h, -z), at(x, h, -z), at(x, h, z), at(-x, h, z)]
    a, b, t = ring4(lx, low, lz), ring4(hx, high, hz), ring4(hx + .018, high, hz + .018)
    d, u = ring4(hx + .018, high - .035, hz + .018), ring4(hx - .012, high, hz - .012)
    light = dict(shade=(y - .35, y + high))
    for i in range(4):
        j = (i + 1) % 4
        o = [a[i][k] + a[j][k] - 2 * at(0, 0, 0)[k] for k in range(3)]; away, back = (o[0], 0, o[2]), (-o[0], 0, -o[2])
        m.sheet([a[i], a[j], b[j], b[i]], colour, facing=away, **light)
        if full: m.sheet([a[i], a[j], b[j], b[i]], colour, facing=back, **light)
        m.sheet([d[i], d[j], t[j], t[i]], colour, facing=away, **light); m.sheet([t[i], t[j], u[j], u[i]], colour, facing=(0, 1, 0), **light)
        m.ghost = True
        n = 5 if i % 2 == 0 else 3
        for k in range(n):  # Slots, a little in front of the wall.
            p, w = (k + .5) / n, .3 / n
            def on(q, v):
                e = [a[i][o] + (a[j][o] - a[i][o]) * q for o in range(3)]; f = [b[i][o] + (b[j][o] - b[i][o]) * q for o in range(3)]
                g = [e[o] + (f[o] - e[o]) * v for o in range(3)]; mx, mz = at(0, 0, 0)[0], at(0, 0, 0)[2]
                return (mx + (g[0] - mx) * 1.02, g[1], mz + (g[2] - mz) * 1.02)
            m.sheet([on(p - w, .15), on(p + w, .15), on(p + w, .68), on(p - w, .68)], "ink", facing=away)
        m.ghost = False
    if full: m.sheet(ring4(lx, low + .008, lz), colour, facing=(0, 1, 0), **light)
    if folded:  # The handles hang down outside, so there is room for goods.
        for q in (-1, 1): m.tube([at(-.2, high + .004, .175 * q), at(-.17, high - .07, .195 * q), at(.17, high - .07, .195 * q), at(.2, high + .004, .175 * q)], .011, "ink", seg=5)
    elif full:
        for q in (-1, 1): m.tube([at(-.2, high + .004, .15 * q), at(-.17, high + .02, .03 * q), at(.17, high + .02, .03 * q), at(.2, high + .004, .15 * q)], .011, "ink", seg=5)


def decor(model):
    m = model("decor_plastic_stool")
    furniture.stool(m, 0, 0, 0)

    m = model("decor_stand_fan")
    m.box(0, .035, 0, .36, .07, .34, "teal_soft", r=.025, seg=1); m.box(0, .075, -.02, .2, .02, .22, "teal", r=0)
    for i in range(3): m.box(-.05 + .05 * i, .09, -.09, .032, .014, .04, "white" if i else "red", r=0)
    m.lathe([(.05, .08), (.032, .16), (.028, .8)], "plastic", seg=8)
    m.ball(0, .9, .06, .075, .08, .11, "plastic", seg=9, rings=5)
    from models import fan
    fan(m, 0, .92, -.06, .235, 9, colour="teal", frame="teal_soft")

    m = model("decor_plant_pot")
    plant(m, 0, 0, 0, .95, count=12, steps=3, seg=12)

    m = model("decor_lantern")  # A post of wood with a silk lantern as in Hoi An.
    m.box(-.16, .035, 0, .3, .07, .28, "wood_dark", r=.014, seg=1)
    m.box(-.2, .7, 0, .055, 1.3, .055, "wood", r=0); m.box(-.03, 1.3, 0, .46, .05, .05, "wood", r=0)
    m.box(-.13, 1.21, 0, .035, .22, .035, "wood", r=0, rot=(0, 0, -45))
    m.tube([(.12, 1.28, 0), (.12, 1.18, 0)], .008, "ink", seg=3)
    m.lathe([(0, 1.2), (.06, 1.2), (.066, 1.165)], "altar_gold", .12, 0, 0, seg=10)
    m.lathe([(.06, 1.17), (.135, 1.12), (.172, 1.02), (.16, .93), (.12, .865), (.06, .83)], lambda c: "silk" if int((math.atan2(c.x - .12, c.z) + 9) * 12 / 6.2832) % 2 else "silk_light", .12, 0, 0, seg=12, crease=30)
    m.lathe([(.064, .84), (.06, .8), (0, .8)], "altar_gold", .12, 0, 0, seg=10)
    m.lathe([(.056, .8), (.06, .73), (0, .74)], "flag_gold", .12, 0, 0, seg=9)
    m.tube([(.12, .74, 0), (.12, .67, 0)], .007, "silk", seg=3); m.lathe([(.01, .68), (.024, .57), (0, .565)], "silk", .12, 0, 0, seg=6)

    m = model("decor_rug")  # The sedge mat with its fringes.
    m.box(0, .009, 0, 1.24, .018, 1.36, "wood_dark", r=0)
    def band(z0, z1, colour): m.sheet([(-.62, .0186, z0), (-.62, .0186, z1), (.62, .0186, z1), (.62, .0186, z0)], colour, facing=(0, 1, 0))
    at = -.68
    for wide, colour in ((.13, "sign_red"), (.03, "banana"), (.06, "leaf"), (.03, "banana"), (.16, "straw"), (.03, "sign_red"), (.04, "leaf")): band(at, at + wide, colour); band(-at - wide, -at, colour); at += wide
    band(at, -at, "straw")
    for i in range(-3, 4):
        for z in (-.3, .3) if i % 2 else (0,): m.sheet([(.16 * i - .07, .019, z), (.16 * i, .019, z + .09), (.16 * i + .07, .019, z), (.16 * i, .019, z - .09)], "sign_red" if z == 0 else "leaf", facing=(0, 1, 0))
    for s in (-1, 1):
        for i in range(24):
            z = -.65 + 1.3 * i / 23
            m.sheet([(.62 * s, .014, z - .014), (.62 * s, .014, z + .014), (.685 * s, .004, z + .02 * (-1) ** i)], "straw", facing=(0, 1, 0))
    for z in [-.6 + .1 * i for i in range(13)]: m.sheet([(-.62, .0188, z - .003), (-.62, .0188, z + .003), (.62, .0188, z + .003), (.62, .0188, z - .003)], "straw_dark", facing=(0, 1, 0))

    m = model("decor_plastic_table")
    m.box(0, .5, 0, .64, .05, .56, "plastic_red", r=.022, seg=2); m.box(0, .463, 0, .54, .05, .46, "brick", r=0)
    m.box(0, .5265, 0, .53, .004, .45, "flag_red", r=0)
    for sx in (-1, 1):
        for sz in (-1, 1): m.tube([(.255 * sx, .48, .215 * sz), (.285 * sx, .3, .245 * sz), (.295 * sx, .005, .255 * sz)], [.05, .036, .028], "plastic_red", seg=4)
    m.lathe([(0, .53), (.034, .53), (.045, .61), (.038, .61), (.034, .585), (0, .585)], lambda c: "coffee" if c.y > .58 and math.hypot(c.x + .13, c.z + .05) < .03 else "glass_tea", -.13, 0, -.05, seg=8)
    m.lathe([(0, .53), (.05, .53), (.085, .57), (.08, .575), (0, .55)], "white", .1, 0, .04, seg=9)
    for i, x, z in ring(3): fruit(m, .1 + .034 * x, .585, .04 + .034 * z, .032, "orange", 6, 4)

    m = model("decor_deck_chair")  # Striped cloth between wooden bars.
    for s in (-1, 1):
        m.tube([(.28 * s, .02, -.42), (.28 * s, .98, .56)], .03, "wood", seg=4)
        m.tube([(.245 * s, .02, .6), (.245 * s, .4, -.6)], .028, "wood", seg=4)
        m.tube([(.3 * s, .52, .1), (.3 * s, .16, .5)], .02, "wood_dark", seg=4)
    for y, z, x in ((.96, .54, .3), (.4, -.6, .28), (.04, .56, .26), (.06, -.38, .29)): m.tube([(-x, y, z), (x, y, z)], .024, "wood_light", seg=5)
    line = [(.42, -.61), (.31, -.42), (.27, -.2), (.33, .02), (.52, .22), (.76, .4), (.98, .55)]
    for i in range(7):
        x0, x1 = -.225 + .45 * i / 7, -.225 + .45 * (i + 1) / 7
        for (y0, z0), (y1, z1) in zip(line, line[1:]): m.sheet([(x0, y0, z0), (x0, y1, z1), (x1, y1, z1), (x1, y0, z0)], "canopy" if i % 2 == 0 else "white", both=True)

    m = model("decor_radio")
    bench(m, 0, 0, .56, .36, .34)
    m.box(0, .49, 0, .52, .29, .24, "wood", r=.035, seg=2)
    m.picture("radio", 0, .492, -.1215, .455, .235)
    for s in (-1, 1): m.box(.19 * s, .345, 0, .05, .02, .16, "wood_dark", r=0)
    m.tube([(-.16, .63, .05), (.2, .95, .07)], .009, "steel", seg=4); m.ball(.2, .955, .07, .017, .017, .017, "steel", seg=6, rings=4)

    m = model("decor_bicycle")  # The green Phuong Hoang with its basket.
    for z in (-.42, .42):
        m.lathe([(.222, -.016), (.252, 0), (.222, .016)], "tyre", 0, .255, z, seg=16, rot=(0, 0, 90))
        for i in range(4): m.box(0, .255, z, .005, .42, .006, "steel", r=0, rot=(45 * i, 0, 0))
        for i in range(3):
            a, b = math.radians(-50 + 42 * i + (20 if z > 0 else -20)), math.radians(-8 + 42 * i + (20 if z > 0 else -20))
            q = [(s * .026, .255 + .272 * math.cos(t), z + .272 * math.sin(t)) for t, s in ((a, -1), (b, -1), (b, 1), (a, 1))]
            m.sheet(q, "bicycle", both=True)
    for a, b, r in (((0, .255, .42), (0, .29, .06), .014), ((0, .29, .06), (0, .66, .15), .018), ((0, .6, .14), (0, .255, .42), .013), ((0, .29, .06), (0, .6, -.27), .018), ((0, .42, .09), (0, .68, -.25), .015), ((0, .255, -.42), (0, .8, -.23), .018)): m.tube([a, b], r, "bicycle", seg=4)
    m.ball(0, .7, .17, .075, .035, .12, "ink", seg=8, rings=4)
    m.tube([(-.24, .8, -.08), (-.2, .84, -.18), (0, .82, -.23), (.2, .84, -.18), (.24, .8, -.08)], .012, "steel", seg=4)
    for s in (-1, 1): m.tube([(.24 * s, .8, -.09), (.245 * s, .79, .0)], .019, "wood_dark", seg=4)
    m.lathe([(.075, .56), (.115, .74), (.105, .74), (.07, .58), (0, .58)], "tin", 0, 0, -.42, seg=4, sx=1.25, crease=20)
    m.box(0, .56, .46, .13, .014, .32, "steel_dark", r=0); m.box(0, .34, .7, .05, .06, .02, "red", r=0)
    m.lathe([(.05, 0), (0, .008)], "steel", .03, .29, .06, seg=8, rot=(0, 0, -90)); m.tube([(-.09, .2, .02), (0, .29, .06), (.09, .38, .1)], .01, "steel_dark", seg=4)
    for k in (0, 1, 2): blade(m, (-.05 + .05 * k, .7, -.42), 70 + 130 * k, 55, .16, .05, ("leaf", "leaf_light", "leaf")[k], steps=2)
    m.ball(.02, .78, -.42, .05, .045, .05, "flower_light", seg=6, rings=4)

    m = model("decor_fruit_tray")  # Five fruits of Tet on a small table.
    bench(m, 0, 0, .58, .54, .46, "wood_dark", "wood", bevel=False); rails(m, .24, .22, .38, "wood_dark")
    basket(m, 0, .46, 0, .27, .1, seg=14)
    bananas(m, -.1, .57, .1, 1.35, 4, turn=20)
    fruit(m, .03, .62, .1, .07, "leaf_light", 7, 5, 1.1); fruit(m, -.13, .59, -.13, .062, "orange_dark", 7, 5, 1.15)
    fruit(m, .02, .585, -.16, .056, "orange", 7, 5); fruit(m, .14, .585, -.08, .056, "orange", 7, 5)
    m.ball(.14, .64, .06, .068, .085, .068, "dragon", seg=7, rings=5)
    for i in range(5): blade(m, (.14, .69 - .02 * i, .06), 72 * i, 45, .085, .02, "leaf_light", steps=1)

    m = model("decor_apricot_tree")  # Yellow blossoms of the south, in a pot with a blue pattern.
    m.lathe([(0, 0), (.12, 0), (.19, .1), (.195, .2), (.215, .21), (.215, .235), (.175, .235), (0, .215)], lambda c: "soil" if c.y > .2 and math.hypot(c.x, c.z) < .15 else "pot_white", seg=12)
    for i, x, z in ring(6, 15): m.ball(.183 * x, .13, .183 * z, .03, .026, .012, "shutter_blue", seg=5, rings=2, rot=(0, 15 + 60 * i, 0))
    m.tube([(0, .2, 0), (.04, .36, .01), (-.02, .5, 0), (.03, .68, 0)], [.045, .034, .028, .018], "wood_dark", seg=5)
    tips = []
    for i in range(8):
        a = i * 2.4; y = .4 + .048 * i; r = .27 * (1 - .06 * i)
        tip = (r * math.sin(a), y + .24, r * math.cos(a))
        m.tube([(0, y - .03, 0), (tip[0] * .6, y + .08, tip[2] * .6), tip], [.016, .012, .006], "wood_dark", seg=3)
        tips += [tip, (tip[0] * .6, y + .13, tip[2] * .6)]
    for i, (x, y, z) in enumerate(tips):
        for j, u, v in ring(5, 40 * i): m.sheet([(x, y + .012, z - .012), (x + .042 * u - .03 * v, y + .042 * v + .03 * u + .012, z - .036), (x + .074 * u, y + .074 * v + .012, z - .024), (x + .042 * u + .03 * v, y + .042 * v - .03 * u + .012, z - .036)], "flag_gold" if i % 3 else "yellow", facing=(0, .45, -1))
        m.box(x, y + .012, z - .022, .024, .024, .012, "orange_dark", r=0)
        if i % 3 == 0: blade(m, (x, y, z), 60 * i, 40, .1, .025, "leaf_light", steps=1)
    m.box(.13, .62, -.14, .05, .085, .008, "silk", r=0)

    # ---- Ăn sáng
    m = model("decor_bread_cart")
    m.box(0, .3, 0, .6, .36, .42, "wood_light", r=0)
    for i in range(5): m.box(-.24 + .12 * i, .3, -.214, .112, .34, .014, "banana" if i % 2 else "straw_dark", r=0)
    m.box(0, .5, 0, .68, .05, .5, "steel", r=.012, seg=1)
    for s in (-1, 1): wheel(m, .3 * s, .13, .1, .13, 10, .045, s); m.box(.24 * s, .07, -.17, .03, .13, .03, "steel_dark", r=0)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box(.12 + .17 * sx, .69, .06 + .13 * sz, .016, .34, .016, "steel", r=0)
    m.box(.12, .865, .06, .37, .02, .3, "steel", r=0); m.box(.12, .69, .06, .34, .012, .26, "tin", r=0); m.box(.12, .69, .19, .33, .34, .008, "glass", r=0)
    for i in range(3): m.ball(.02 + .1 * i, .565, .05, .04, .036, .11, "bread", seg=5, rings=3); m.ball(.02 + .1 * i, .735, .05, .04, .036, .11, "bread", seg=5, rings=3)
    m.tube([(-.2, .52, .1), (-.2, 1.1, .1)], .016, "steel", seg=5)
    for i in range(8): m.lathe([(.36, 1.02), (.36, 1.07), (.22, 1.19), (0, 1.25)], ("red", "yellow")[i % 2], -.08, 0, .02, seg=1, arc=(45 * i, 45 * i + 45), both=True)
    m.box(-.2, .57, -.1, .24, .09, .2, "rattan", r=0)
    for i in range(3): m.ball(-.27 + .07 * i, .63, -.1, .034, .032, .1, "bread", seg=5, rings=3)

    m = model("decor_coal_stove")
    m.lathe([(0, 0), (.18, 0), (.205, .05), (.225, .3), (.26, .33), (.26, .4), (.2, .41), (.16, .32), (0, .31)], lambda c: "ink" if c.y < .36 and c.y > .3 and math.hypot(c.x, c.z) < .15 else "terra", seg=14)
    for i, x, z in ring(3, 60): m.box(.215 * x, .43, .215 * z, .11, .07, .075, "terra", r=.015, seg=1, rot=(0, 60 + 120 * i, 0))
    for i in range(9):
        a, r = i * 2.4, .045 * math.sqrt(i)
        m.ball(r * math.sin(a), .35, r * math.cos(a), .042, .034, .04, "candle" if i % 3 == 0 else "ink", seg=5, rings=3, rot=(20 * i, 50 * i, 0))
    m.box(0, .12, -.2, .15, .11, .06, "ink", r=0, rot=(5, 0, 0)); m.box(0, .085, -.225, .12, .035, .025, "candle", r=0); m.box(0, .185, -.215, .19, .025, .05, "terra", r=0)
    m.lathe([(.222, .24), (.232, .25), (.224, .26)], "steel_dark", seg=14)
    m.tube([(-.235, .25, 0), (-.32, .2, -.08), (-.22, .15, -.22)], .009, "steel", seg=4)

    # ---- Góc bếp
    m = model("decor_cupboard")
    m.box(0, .63, .03, .6, 1.12, .34, "wood", r=0); m.box(0, 1.21, .02, .68, .05, .42, "wood_light", r=.014, seg=1)
    m.box(0, .06, .02, .64, .06, .38, "wood_dark", r=0); legs(m, .28, .15, .05, "wood_dark", .06)
    m.picture("cupboard", 0, .82, -.143, .58, .68)
    m.box(0, .455, -.145, .6, .03, .03, "wood_light", r=0)
    for s in (-1, 1):
        m.box(.145 * s, .27, -.145, .27, .31, .02, "wood_light", r=.008, seg=1); m.box(.145 * s, .27, -.157, .19, .22, .006, "wood", r=0)
        m.tube([(.03 * s, .31, -.158), (.03 * s, .3, -.175), (.03 * s, .24, -.175), (.03 * s, .23, -.158)], .007, "gold", seg=3)
    m.lathe([(0, 1.235), (.09, 1.235), (.12, 1.29), (.12, 1.34), (.09, 1.35), (0, 1.36)], "steel", .13, 0, 0, seg=10)
    for i in range(2): m.lathe([(.04, 0), (.085, .06), (.075, .06), (0, .02)], ("plate_blue", "white")[i], -.15, 1.235 + .03 * i, 0, seg=9)

    m = model("decor_rice_cooker")
    bench(m, 0, 0, .52, .46, .36, planks=3, bevel=False); rails(m, .21, .18, .14, "wood")
    m.lathe([(0, .36), (.15, .36), (.175, .385), (.19, .46), (.185, .58)], "white", seg=16)
    m.lathe([(.195, .575), (.2, .59), (.195, .605), (.15, .65), (.06, .675), (0, .675)], "steel", seg=16)
    m.lathe([(.022, .675), (.018, .7), (.045, .712), (.04, .73), (0, .735)], "ink", seg=8)
    for s in (-1, 1): m.box(.21 * s, .56, 0, .06, .03, .1, "ink", r=.01, seg=1)
    m.box(0, .45, -.187, .1, .12, .02, "steel_dark", r=.008, seg=1); m.box(0, .475, -.199, .05, .035, .006, "sign_red", r=0); m.box(0, .43, -.2, .04, .04, .012, "white", r=0)
    m.tube([(-.14, .39, .12), (-.27, .34, .14), (-.28, .1, .14), (-.26, .01, .05), (-.3, .01, -.08)], .011, "ink", seg=4)

    # ---- Đi học
    m = model("decor_school_desk")
    m.box(0, .56, -.09, .66, .04, .36, "wood_light", r=.01, seg=1); m.box(0, .47, -.08, .58, .13, .3, "wood", r=0); m.box(0, .47, .073, .5, .08, .008, "wood_dark", r=0)
    for sx in (-1, 1):
        for z in (-.22, .05): m.box(.27 * sx, .24, z, .045, .5, .045, "wood", r=0)
        m.box(.27 * sx, .1, -.085, .035, .04, .26, "wood_dark", r=0); m.box(.25 * sx, .14, .26, .04, .28, .13, "wood", r=0)
    m.box(0, .3, .26, .62, .04, .19, "wood_light", r=.01, seg=1); m.box(0, .14, .26, .48, .035, .03, "wood_dark", r=0)
    for s in (-1, 1): m.box(-.12 + .075 * s, .588, -.11, .15, .012, .2, "paper", r=0, rot=(0, 0, 5 * s))
    for i in range(4): m.box(-.045, .597 - .001 * i, -.05 - .035 * i, .11, .002, .005, "shutter_blue", r=0, rot=(0, 0, 5))
    m.lathe([(0, .58), (.035, .58), (.04, .67), (.034, .67), (0, .62)], "blue", .22, 0, -.1, seg=8)
    for i, c in enumerate(("yellow", "red", "leaf")): m.box(.205 + .015 * i, .69, -.1, .011, .13, .011, c, r=0, rot=(6 * i - 6, 0, 10 - 10 * i))
    m.box(.12, .592, -.2, .12, .022, .03, "sign_red", r=0)

    m = model("decor_globe")
    bench(m, 0, 0, .5, .5, .4); m.box(0, .33, 0, .42, .06, .42, "wood_dark", r=0)
    m.lathe([(0, .4), (.12, .4), (.12, .42), (.035, .455), (.02, .5), (.02, .53)], "wood_dark", seg=10)
    lean = 18
    n, k = 12, 7
    for i in range(k):  # The map around the ball, one ring at a time.
        a0, a1 = -math.pi / 2 + math.pi * i / k, -math.pi / 2 + math.pi * (i + 1) / k
        t = math.radians(lean)
        def on(c, t=t):
            return c.x * math.cos(t) + (c.y - .73) * math.sin(t), (c.y - .73) * math.cos(t) - c.x * math.sin(t), c.z
        half = (0, 180), (180, 360)
        for lo, hi in half:
            def place(c, lo=lo, hi=hi):
                x, y, z = on(c)
                r = math.hypot(x, z)
                a = math.degrees(math.atan2(x, z)) % 360 if r > .004 else (lo + hi) / 2
                if a > hi + 20: a -= 360
                if a < lo - 20: a += 360
                return max(0, min(1, (hi - a) / 360 + (.5 if lo == 0 else 0))), .5 + math.degrees(math.asin(max(-1, min(1, y / .185)))) / 180 * .98
            m.lathe([(.185 * math.cos(a0), .185 * math.sin(a0)), (.185 * math.cos(a1), .185 * math.sin(a1))], "white", 0, .73, 0, seg=n // 2, arc=(lo, hi), rot=(0, 0, -lean), crease=89, picture=("map", place))
    m.lathe([(.198, -.011), (.216, -.011), (.216, .011), (.198, .011)], "altar_gold", 0, .73, 0, seg=12, rot=(90, 0, 0), arc=(-10, 172), both=False)

    # ---- Tủ kem
    m = model("decor_ice_box")
    m.box(0, .33, 0, .62, .4, .42, "white", r=.035, seg=2); m.box(0, .56, 0, .65, .07, .45, "plastic", r=.02, seg=1)
    m.box(-.13, .605, 0, .26, .025, .32, "sign_red", r=.01, seg=1); m.box(.16, .605, 0, .24, .025, .32, "white", r=.01, seg=1)
    for i, (c, d) in enumerate((("pink", "white"), ("banana", "orange"))):
        x = -.13 + .2 * i
        m.box(x, .37, -.214, .09, .1, .012, c, r=0); m.box(x, .3, -.214, .09, .05, .012, d, r=0); m.box(x, .245, -.214, .022, .07, .01, "wood_light", r=0)
        m.lathe([(.045, 0), (0, 0)], c, x, .42, -.2195, seg=6, rot=(90, 0, 0), arc=(-90, 90), facing=(0, 0, -1))
    m.box(-.24, .5, -.22, .05, .09, .03, "steel", r=0)
    for s in (-1, 1): wheel(m, .29 * s, .11, .1, .11, 10, .05, s); wheel(m, .24 * s, .05, -.14, .05, 6, .035, s)
    m.tube([(.33, .52, .14), (.4, .72, .16), (.4, .76, .0), (.4, .72, -.14), (.33, .52, -.14)], .018, "steel_dark", seg=5)
    m.lathe([(0, .0), (.045, -.0), (.03, .05), (.012, .075), (0, .075)], "gold", .24, .36, -.24, seg=8); m.ball(.24, .355, -.24, .014, .014, .014, "gold_dark", seg=5, rings=3)

    m = model("decor_parasol")
    m.lathe([(0, .44), (.27, .44), (.27, .47), (0, .47)], "wood_light", seg=14)
    for s in (-1, 1): m.box(0, .22, .03 * s, .5, .035, .035, "wood", r=0, rot=(0, 25, 52 * s)); m.box(0, .22, .03 * s, .5, .035, .035, "wood", r=0, rot=(0, 115, 52 * s)) if s == 1 else None
    m.tube([(0, .1, 0), (0, 1.36, 0)], .018, "steel", seg=6)
    for i in range(8): m.lathe([(.4, 1.08), (.4, 1.13), (.28, 1.24), (.12, 1.315), (0, 1.33)], ("red", "white")[i % 2], seg=1, arc=(45 * i, 45 * i + 45), both=True)
    m.ball(0, 1.37, 0, .025, .035, .025, "steel", seg=6, rings=4)
    for x, z in ((-.13, -.1), (.14, -.06)): m.lathe([(0, .47), (.03, .47), (.038, .56), (.032, .56), (0, .54)], "glass_tea", x, 0, z, seg=8)
    m.tube([(.14, .54, -.06), (.165, .63, -.06)], .006, "red", seg=3)

    # ---- Giặt giũ
    m = model("decor_trash_bin")  # An old bucket of paint that got a second job: a black bag and a lid that never fits.
    m.lathe([(0, 0), (.185, 0), (.2, .02), (.228, .46), (.246, .47)], "white", seg=14)
    m.lathe([(.211, .1), (.223, .29)], "teal", seg=14, crease=80); m.lathe([(.224, .295), (.2255, .32)], "red", seg=14, crease=80)
    m.text("SƠN", 0, .195, -.226, .13, "white_plain", rot=(-4, 0, 0))
    for x, y, z, r, h in ((-.12, .47, -.206, .02, .12), (.13, .47, -.2, .018, .17)): m.box(x, y - h / 2, z, 2 * r, h, .012, "leaf_light", r=.005, seg=1, rot=(-3, 0, 0))
    m.lathe([(.25, .465), (.262, .43), (.268, .47), (.262, .515), (.225, .535), (.19, .48), (0, .42)], "ink", seg=14, crease=80)
    m.tube([(-.24, .47, 0), (-.262, .3, -.06), (-.2, .19, -.16)], .008, "steel", seg=4)
    m.ball(.07, .47, .03, .085, .07, .08, "straw", seg=7, rings=4); m.lathe([(0, 0), (.045, .004), (.058, .13), (.062, .135)], "jar", -.07, .46, -.03, seg=9, rot=(16, 0, 22))
    m.tube([(-.1, .56, -.02), (-.15, .69, .02)], .009, "pink", seg=4); m.box(.02, .5, .1, .12, .03, .1, "yellow", r=.01, seg=1, rot=(24, 20, 10))
    m.lathe([(0, .03), (.2, .025), (.235, .0), (.24, .012), (.2, .042), (0, .05)], "red", .16, .03, .24, seg=16, rot=(66, 34, 0)); m.box(.175, .055, .285, .1, .03, .03, "red", r=.01, seg=1, rot=(66, 34, 0))

    # ---- Canh tiệm
    m = model("decor_dog")  # A black dog of the alley, sitting, with one ear up and a collar with a bell.
    m.ball(0, .2, -.09, .15, .17, .19, "ink", seg=9, rings=5); m.ball(0, .33, .03, .125, .2, .125, "ink", seg=9, rings=5); m.ball(0, .33, .1, .07, .12, .07, "cream", seg=5, rings=2)
    for s in (-1, 1):
        m.tube([(.075 * s, .3, .1), (.075 * s, .04, .14)], [.045, .034], "ink", seg=6); m.ball(.075 * s, .025, .165, .045, .028, .06, "cream", seg=5, rings=2)
        m.ball(.135 * s, .1, -.05, .065, .1, .12, "ink", seg=6, rings=4); m.ball(.15 * s, .025, .05, .042, .026, .07, "cream", seg=5, rings=2)
        m.ball(.062 * s, .62, .182, .03, .034, .014, "white_plain", seg=7, rings=3); m.ball(.058 * s, .616, .195, .018, .023, .009, "ink", seg=6, rings=3); m.ball(.06 * s, .665, .165, .018, .014, .012, "wood", seg=5, rings=3)
    m.ball(0, .59, .06, .155, .14, .14, "ink", seg=10, rings=6); m.ball(0, .545, .185, .075, .055, .075, "cream", seg=8, rings=4); m.ball(0, .578, .25, .026, .02, .018, "ink", seg=5, rings=2)
    m.ball(.0, .497, .205, .026, .034, .014, "pink", seg=6, rings=4, rot=(20, 0, 0))
    m.ball(-.105, .725, .03, .045, .085, .022, "ink", seg=6, rings=3, rot=(0, 0, 14)); m.ball(.15, .68, .06, .05, .07, .024, "ink", seg=6, rings=3, rot=(30, 0, -62))
    m.lathe([(.104, .44), (.12, .455), (.104, .475)], "red", 0, 0, .035, seg=12); m.ball(0, .43, .175, .026, .026, .026, "gold", seg=6, rings=4)
    m.tube([(0, .1, -.26), (.05, .16, -.33), (.04, .28, -.35), (-.03, .33, -.31)], [.03, .03, .027, .012], "ink", seg=5)

    m = model("decor_mirror")  # The round mirror of a street corner, on an old pole in a paint bucket of cement.
    m.lathe([(0, 0), (.15, 0), (.17, .2), (.182, .205), (.165, .19), (0, .185)], "blue", seg=12, crease=80); m.lathe([(0, .19), (.155, .19)], "pave", seg=12)
    m.tube([(0, .18, 0), (0, 1.2, 0)], .022, "red", seg=7)
    for y in (.42, .7, .98): m.lathe([(.0235, y), (.0235, y + .12)], "white_plain", seg=7)
    m.tube([(0, 1.17, 0), (0, 1.2, .07)], .018, "steel", seg=5)
    m.lathe([(0, 0), (.27, .0), (.29, .02), (.285, .045), (.255, .05)], "orange", 0, 1.22, .06, seg=20, rot=(82, 0, 0), crease=80)
    m.lathe([(.255, .045), (.2, .075), (.12, .096), (0, .104)], "glass", 0, 1.22, .06, seg=18, rot=(82, 0, 0))
    m.ball(-.09, 1.3, .152, .07, .032, .008, "white_plain", seg=7, rings=3, rot=(-14, -10, 32)); m.lathe([(.29, -.03), (.31, .06), (.3, .07)], "orange_dark", 0, 1.22, .06, seg=10, rot=(82, 0, 0), arc=(110, 250), crease=80, both=True)

    m = model("decor_wind_chime")  # Bamboo and spoons on a bent branch: it rings when somebody comes in.
    m.lathe([(0, 0), (.13, 0), (.15, .13), (.16, .14), (.14, .13), (0, .125)], "pot_clay", seg=11, crease=80); m.lathe([(0, .13), (.135, .132)], "soil", seg=11)
    m.tube([(0, .12, -.05), (-.02, .55, -.06), (.02, .95, -.05), (0, 1.12, .02), (0, 1.13, .13)], [.026, .024, .021, .017, .012], "wood", seg=6)
    m.tube([(0, 1.13, .1), (0, 1.02, .1)], .005, "straw_dark", seg=3); m.lathe([(0, .02), (.115, .012), (.12, 0), (0, -.005)], "wood_light", 0, 1.01, .1, seg=12, crease=80)
    for i in range(6):
        a = math.radians(60 * i); x, z = .09 * math.sin(a), .1 + .09 * math.cos(a); y = .93 - .03 * (i % 3)
        m.tube([(x, 1.01, z), (x, y, z)], .004, "straw_dark", seg=3)
        if i % 2: m.tube([(x, y, z), (x, y - .24, z)], .02, "leaf_light", seg=6); m.lathe([(.021, y - .11), (.024, y - .1), (.021, y - .09)], "leaf", x, 0, z, seg=6)
        else: m.tube([(x, y, z), (x, y - .15, z)], .007, "steel", seg=4); m.ball(x, y - .19, z, .024, .045, .01, "steel", seg=7, rings=4)
    m.tube([(0, 1.0, .1), (0, .66, .1)], .004, "straw_dark", seg=3); m.ball(0, .8, .1, .032, .032, .032, "red", seg=7, rings=5); m.box(0, .6, .1, .1, .13, .01, "flag_red", r=.004, seg=1, rot=(0, 20, 0)); m.ball(0, .6, .107, .026, .03, .006, "gold", seg=5, rings=3)

    # A stack of shopping baskets by the door: design/gdd/baskets.md.
    m = model("decor_basket_stack")
    for i, (c, yaw) in enumerate((("red", 0), ("red", 3), ("red", -4), ("red", 2))): shop_basket(m, .1 * i, c, yaw, full=i == 3)

    # The sign with a code to pay by phone, and its loudspeaker: design/gdd/qr-pay.md.
    m = model("decor_qr_sign")
    m.lathe([(0, 0), (.25, 0), (.25, .025), (.225, .05), (0, .055)], "wood_dark", seg=16); m.lathe([(.034, .04), (.03, .56)], "wood", seg=8, crease=80)
    m.box(0, .55, -.02, .54, .04, .32, "wood_light", r=.012, seg=1)
    # The board leans back a little, so its face looks up at the camera.
    lean = math.radians(18)
    def at(u, v, out): return u, .58 + v * math.cos(lean) + out * math.sin(lean), .02 + v * math.sin(lean) - out * math.cos(lean)
    def flat(u, v, w, h, out, c): m.sheet([at(u + x * w / 2, v + y * h / 2, out) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], c, facing=(0, .3, -1))
    m.box(*at(0, .33, 0), .58, .7, .04, "blue", r=.025, seg=2, rot=(18, 0, 0))
    flat(0, .3, .51, .51, .022, "white_plain"); flat(0, .615, .4, .055, .022, "yellow")
    size = .46 / 13; place = lambda i, r: (size * (i - 6), .3 - size * (r - 6))
    for i, r in ((2, 2), (10, 2), (2, 10)):  # The three eyes of every code.
        for k, (n, c) in enumerate(((5, "ink"), (3, "white_plain"), (1.4, "ink"))): flat(*place(i, r), size * n, size * n, .024 + .0015 * k, c)
    CODE = ("     1 1     ", "     011     ", "     1 0     ", "      11     ", "     1 1     ", "      1      ", "1 11 11 1 11 ", " 1  1  11  11", "      1 11 1 ", "     11  1 11", "      1 11   ", "     1 1  1 1", "     11 1 11 ")
    for r, line in enumerate(CODE):
        i = 0
        while i < 13:
            j = i
            while j < 13 and line[j] == "1": j += 1
            if j > i: u, v = place((i + j - 1) / 2, r); flat(u, v, size * (j - i), size, .024, "ink")
            i = j + 1
    # The loudspeaker says how much came.
    m.box(-.17, .63, -.12, .16, .12, .1, "red", r=.02, seg=2); m.lathe([(0, 0), (.042, 0), (.046, .01), (0, .012)], "ink", -.17, .63, -.171, seg=10, rot=(-90, 0, 0)); m.ball(-.11, .672, -.171, .009, .009, .006, "leaf_light", seg=6, rings=3)
    m.lathe([(0, 0), (.045, 0), (.05, .06), (.04, .06), (.036, .02), (0, .02)], "rattan", .17, .572, -.12, seg=9)
    for i in range(3): m.ball(.17 + .02 * math.sin(i * 2.1), .632, -.12 + .02 * math.cos(i * 2.1), .02, .014, .014, ("flower", "leaf_light", "yellow")[i], seg=5, rings=3)

    m = model("decor_wash_basin")
    m.lathe([(0, .01), (.23, .01), (.31, .2), (.335, .205), (.335, .225), (.3, .22), (.27, .15), (0, .14)], "steel", seg=18)
    for x, z, c, r in ((-.1, .02, "white", .11), (-.14, -.1, "blue", .085), (.02, .1, "flower_light", .09)): m.ball(x, .175, z, r, .06, r * .85, c, seg=7, rings=4)
    for i in range(9):
        a = i * 2.4; r = .076 * math.sqrt(i)
        m.ball(r * math.sin(a) + .03, .185, r * math.cos(a) - .02, .04 + .01 * (i % 3), .032, .04, "white_plain", seg=5, rings=3)
    m.box(.12, .29, .08, .2, .4, .03, "wood_light", r=.012, seg=1, rot=(30, 18, 0))
    for i in range(6): m.box(.118 - .008 * i + .012, .2 + .045 * i, .005 + .026 * i, .15, .014, .018, "wood", r=0, rot=(30, 18, 0))
    m.box(-.24, .035, -.25, .1, .05, .065, "leaf_light", r=.015, seg=1)

    m = model("decor_clothes_rack")
    for s in (-1, 1):
        m.tube([(.33 * s, .04, 0), (.33 * s, 1.03, 0)], .016, "steel", seg=5); m.tube([(.33 * s, .04, -.22), (.33 * s, .06, 0), (.33 * s, .04, .22)], .016, "steel", seg=5)
        for z in (-.22, .22): m.ball(.33 * s, .025, z, .02, .025, .022, "ink", seg=5, rings=3)
    m.tube([(-.34, 1.04, 0), (.34, 1.04, 0)], .017, "steel", seg=6); m.tube([(-.33, .2, 0), (.33, .2, 0)], .011, "steel", seg=4)
    for i, (x, c, d) in enumerate(((-.2, "banana", None), (.0, "blue", None), (.2, "white", "canopy"))):
        shirt(m, x, .98, -.03 * (i % 2), .98, c, d); m.tube([(x - .06, .935, 0), (x, .98, 0), (x + .06, .935, 0)], .007, "wood", seg=3); m.tube([(x, .98, 0), (x, 1.05, .0)], .005, "ink", seg=3)

    # ---- Trà đá
    m = model("decor_tea_cooler")
    bench(m, 0, 0, .54, .5, .36, planks=3, bevel=False); rails(m, .22, .2, .14, "wood")
    m.lathe([(0, .36), (.155, .36), (.165, .38), (.175, .66)], "orange", seg=16); m.lathe([(.184, .655), (.184, .72), (.165, .735), (.16, .76), (0, .765)], "white", seg=16)
    m.lathe([(.1735, .5), (.1755, .57)], "white", seg=16)
    m.tube([(-.06, .76, 0), (-.05, .8, 0), (.05, .8, 0), (.06, .76, 0)], .012, "plastic", seg=4)
    m.box(0, .42, -.185, .05, .05, .05, "steel", r=0); m.tube([(0, .42, -.2), (0, .42, -.23), (0, .39, -.235)], .012, "steel", seg=5); m.box(0, .455, -.205, .014, .04, .014, "red", r=0)
    m.tube([(-.175, .62, 0), (-.25, .6, -.02), (-.235, .52, -.07)], .011, "white", seg=4)
    for x, z in ((-.19, -.17), (.19, -.16)): m.lathe([(0, .36), (.027, .36), (.034, .45), (.029, .45), (0, .435)], "glass_tea", x, 0, z, seg=7)

    m = model("decor_chess_table")
    m.box(0, .43, .02, .5, .05, .5, "wood", r=.012, seg=1); legs(m, .19, .19, .41, "wood_dark", .05)
    m.box(0, .4565, .02, .42, .004, .42, "chess", r=0)
    for i in range(6):
        for j in range(6):
            if (i + j) % 2: m.sheet([(-.18 + .06 * i, .459, -.16 + .06 * j), (-.18 + .06 * i, .459, -.1 + .06 * j), (-.12 + .06 * i, .459, -.1 + .06 * j), (-.12 + .06 * i, .459, -.16 + .06 * j)], "wood_dark", facing=(0, 1, 0))
    for i, (x, z) in enumerate(((-2, -2), (0, -2), (2, -1), (-1, 0), (1, 1), (-2, 2), (2, 2))): m.lathe([(.025, 0), (.025, .02), (0, .021)], "white" if i % 2 else "red", .06 * x + .03, .459, .02 + .06 * z + .03, seg=7)
    for s in (-1, 1):
        x, z = .2 * s, -.27
        m.lathe([(0, .22), (.1, .22), (.1, .25), (0, .25)], "wood_light", x, 0, z, seg=9)
        for i, u, v in ring(3, 30): m.tube([(x + .055 * u, .23, z + .055 * v), (x + .085 * u, .005, z + .085 * v)], .016, "wood", seg=4)

    # ---- Miệt vườn
    m = model("decor_water_jar")
    m.lathe([(0, 0), (.19, 0), (.29, .18), (.32, .36), (.295, .52), (.22, .63), (.24, .655), (.24, .68), (.2, .68)], "terra", seg=16)
    m.lathe([(.322, .33), (.325, .345), (.322, .37)], "old_brick", seg=16)
    m.lathe([(0, .68), (.255, .68), (.255, .715), (0, .715)], "wood_light", seg=14); m.box(0, .735, 0, .22, .035, .05, "wood", r=.01, seg=1)
    for x in (-.12, 0, .12): m.box(x, .7165, 0, .008, .004, .44, "wood_dark", r=0)
    m.tube([(.2, .73, -.16), (.3, .36, -.29)], .014, "wood_light", seg=5)
    m.lathe([(0, 0), (.055, .02), (.075, .075), (.065, .075), (0, .03)], "wood", .3, .24, -.29, seg=9, rot=(-14, 0, 0))

    m = model("decor_carry_pole")
    m.tube([(0, .62, -.66), (0, .7, -.3), (0, .71, .3), (0, .62, .66)], [.018, .024, .024, .018], "wood_light", seg=6)
    for s in (-1, 1):
        basket(m, 0, .01, .42 * s, .245, .17, seg=10)
        for i, x, z in ring(4, 45): m.tube([(.235 * x, .17, .42 * s + .235 * z), (0, .64, .47 * s)], .006, "rattan_dark", seg=3)
        for i, x, z in ring(4): fruit(m, .1 * x, .175, .42 * s + .1 * z, .07, (("leaf_light", "sign_red", "orange_dark", "banana"), ("orange", "orange", "dragon", "orange"))[s > 0][i], 6, 3)
        fruit(m, 0, .235, .42 * s, .064, "orange", 6, 3)
        for i in range(3): blade(m, (0, .27, .42 * s), 120 * i + 30, 50, .1, .025, "leaf", steps=1)

    # ---- Trung thu
    m = model("decor_star_lantern")
    for i in range(5): m.tube([(-.2, .07, -.14 + .07 * i), (.2, .07, -.14 + .07 * i)], .026, "straw", seg=5)
    for sx in (-1, 1):
        for sz in (-1, 1): m.tube([(.2 * sx, 0, .15 * sz), (.2 * sx, .13, .15 * sz)], .028, "straw_dark", seg=5)
    m.tube([(0, .08, 0), (0, .82, 0)], .018, "straw_dark", seg=5)
    tip = [(.31 * x * (1 if i % 2 == 0 else .4), 1.02 + .31 * y * (1 if i % 2 == 0 else .4)) for i, x, y in ring(10)]
    for i in range(10):
        a, b = tip[i], tip[(i + 1) % 10]
        for s in (-1, 1): m.sheet([(a[0], a[1], 0), (b[0], b[1], 0), (0, 1.02, .085 * s)], "silk" if i % 2 else "silk_light", facing=(0, 0, s))
        m.tube([(*a, 0), (*b, 0)], .009, "flag_gold", seg=3)
    for i in range(5):  # The sticks that cross inside every star lantern.
        a, b = tip[2 * i], tip[(2 * i + 4) % 10]
        for s in (-1, 1): m.tube([(a[0], a[1], .01 * s), ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, .055 * s), (b[0], b[1], .01 * s)], .006, "flag_gold", seg=3)
    for i in range(0, 10, 2): m.ball(*tip[i], 0, .02, .02, .02, "flag_gold", seg=5, rings=3)
    for i in (2, 4, 6, 8): m.lathe([(.006, 0), (.022, -.1), (0, -.1)], "silk" if i in (4, 6) else "flag_gold", tip[i][0], tip[i][1] - .015, 0, seg=5)

    # ---- Ra biển
    m = model("decor_coracle")
    m.lathe([(0, .02), (.4, .02), (.57, .14), (.64, .32), (.67, .33), (.67, .39), (.61, .39), (.55, .18), (.38, .08), (0, .07)], lambda c: "rattan_dark" if c.y > .32 else "rattan", seg=22)
    m.lathe([(.625, .235), (.638, .27)], "rattan_dark", seg=22)
    for i, x, z in ring(22, 8): m.box(.665 * x, .36, .665 * z, .014, .09, .014, "wood_dark", r=0) if i % 3 == 0 else None
    m.box(0, .28, .12, 1.1, .03, .15, "wood_light", r=0)
    m.tube([(-.32, .13, -.12), (.5, .62, .3)], .02, "wood_light", seg=5); m.ball(-.3, .14, -.11, .17, .022, .07, "wood_light", seg=8, rings=4, rot=(0, -27, 30)); m.tube([(.48, .64, .24), (.54, .62, .36)], .02, "wood_light", seg=5)
    m.ball(.12, .12, -.24, .15, .06, .12, "teal_soft", seg=8, rings=3)
    for i in range(3): m.ball(.06 + .08 * i, .185, -.24 - .03 * (i % 2), .06, .022, .025, "steel", seg=5, rings=3, rot=(0, 30 * i, 0))

    m = model("decor_swim_ring")
    n = 24
    m.lathe([(.215 + .105 * math.sin(2 * math.pi * k / 9), .105 - .1 * math.cos(2 * math.pi * k / 9)) for k in range(10)], lambda c: "orange" if int((math.atan2(c.x, c.z) + 9.4248) * 8 / 6.2832) % 2 else "yellow", seg=n, crease=80)
    m.tube([(.24, .1, -.24), (.33, .08, -.27), (.34, .06, -.16), (.31, .1, -.06)], .01, "rattan", seg=4); m.ball(.0, .215, .215, .02, .015, .02, "white", seg=5, rings=3)

    # ---- Karaoke
    m = model("decor_speaker")
    m.box(0, .5, 0, .46, .8, .36, "bike_dark", r=.03, seg=1)
    m.picture("speaker", 0, .5, -.1815, .41, .74)
    for sx in (-1, 1):
        for y in (.12, .88): m.box(.205 * sx, y, -.155, .07, .07, .07, "steel_dark", r=.012, seg=1)
    for i, c in enumerate(("candle", "banana", "leaf_light", "candle")): m.lathe([(.016, 0), (.012, .014), (0, .014)], c, -.09 + .06 * i, .575, -.183, seg=6, **FRONT)
    m.tube([(-.14, .88, .13), (-.14, 1.1, .14), (.14, 1.1, .14), (.14, .88, .13)], .014, "steel", seg=5); m.tube([(-.12, 1.1, .14), (.12, 1.1, .14)], .024, "ink", seg=5)
    m.tube([(-.1, .9, -.02), (-.08, .945, -.02), (.08, .945, -.02), (.1, .9, -.02)], .014, "ink", seg=4)
    for s in (-1, 1): wheel(m, .23 * s, .085, .12, .085, 9, .045, s); m.box(.17 * s, .05, -.12, .05, .1, .05, "ink", r=0)
    m.tube([(.04, .915, -.1), (.17, .93, -.13)], [.014, .021], "steel_dark", seg=6); m.ball(.195, .935, -.137, .034, .034, .034, "steel", seg=7, rings=5)

    m = model("decor_old_tv")
    m.box(0, .24, 0, .64, .34, .4, "wood", r=0); m.box(0, .425, 0, .68, .035, .44, "wood_light", r=.01, seg=1); legs(m, .27, .15, .07, "wood_dark", .05)
    for s in (-1, 1): m.box(.15 * s, .24, -.205, .28, .29, .014, "wood_light", r=.006, seg=1); m.box(.025 * s, .25, -.22, .012, .07, .014, "gold", r=0)
    m.box(0, .65, .0, .56, .42, .32, "wood", r=.02, seg=1); m.box(0, .64, .19, .4, .32, .1, "ink", r=0)
    m.box(-.065, .65, -.163, .39, .35, .015, "ink", r=.012, seg=1)
    m.ball(-.065, .65, -.166, .165, .145, .03, "screen", seg=12, rings=6, shape=lambda v: (max(-.8, min(.8, v.x)) * 1.22, max(-.8, min(.8, v.y)) * 1.22, v.z))
    m.box(.2, .65, -.163, .12, .35, .012, "plastic_dark", r=0)
    for y in (.755, .68): m.lathe([(.03, 0), (.025, .024), (0, .024)], "ink", .2, y, -.169, seg=9, **FRONT); m.box(.2, y, -.196, .008, .04, .006, "white", r=0)
    for i in range(5): m.box(.2, .605 - .02 * i, -.17, .075, .008, .004, "ink", r=0)
    m.ball(0, .865, .02, .06, .025, .05, "ink", seg=7, rings=4)
    for s in (-1, 1): m.tube([(.02 * s, .87, .02), (.2 * s, 1.13, .05)], .007, "steel", seg=3); m.ball(.2 * s, 1.135, .05, .013, .013, .013, "steel", seg=5, rings=3)

    # ---- Thú vui
    m = model("decor_fish_tank")
    m.box(0, .37, 0, .68, .04, .42, "wood", r=.01, seg=1); legs(m, .3, .17, .35, "wood_dark"); rails(m, .3, .17, .12, "wood_dark")
    m.box(0, .59, 0, .62, .39, .35, "aqua", r=0)
    m.picture("fish_tank", 0, .585, -.1765, .61, .37, crop=(.06, .02, .94, .9))
    for s in (-1, 1): m.picture("fish_tank", .3115 * s, .585, 0, .34, .37, rot=(0, -90 * s, 0), crop=(.06, .02, .5, .9) if s < 0 else (.5, .02, .94, .9))
    for y in (.4, .785):
        for s in (-1, 1): m.box(0, y, .176 * s, .64, .02, .012, "glass", r=0); m.box(.312 * s, y, 0, .012, .02, .35, "glass", r=0)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box(.312 * sx, .59, .176 * sz, .014, .39, .014, "glass", r=0)
    m.box(.12, .81, .06, .3, .035, .1, "ink", r=.01, seg=1)
    for x, z, c in ((-.13, -.06, "candle"), (.02, .06, "orange")): m.ball(x, .787, z, .05, .008, .022, c, seg=6, rings=2, rot=(0, 25, 0))

    m = model("decor_bird_cage")
    y = .36
    for i, x, z in ring(3, 60): m.tube([(.11 * x, y, .11 * z), (.17 * x, .15, .17 * z), (.2 * x, .005, .2 * z)], [.024, .02, .018], "wood", seg=5)
    m.lathe([(0, y - .02), (.19, y - .02), (.205, y + .02), (.19, y + .06), (0, y + .06)], "wood", seg=16); m.lathe([(.195, y + .06), (.205, y + .075), (.19, y + .085)], "gold_dark", seg=16)
    for i, x, z in ring(9): m.tube([(.185 * x, y + .06, .185 * z), (.185 * x, .82, .185 * z), (.13 * x, .95, .13 * z), (0, 1.01, 0)], .005, "rattan", seg=3)
    for h, r in ((.62, .186), (.82, .186)): m.lathe([(r + .003, h), (r + .005, h + .014)], "wood_light", seg=12)
    m.lathe([(.04, 1.0), (.03, 1.03), (0, 1.045)], "wood", seg=7); m.tube([(0, 1.03, 0), (0, 1.09, 0), (.04, 1.13, 0), (.01, 1.17, 0), (-.03, 1.15, 0)], .009, "gold_dark", seg=4)
    m.tube([(-.17, .6, 0), (.17, .6, 0)], .009, "wood_dark", seg=4)
    m.ball(0, .665, -.01, .048, .065, .045, "leaf_light", seg=7, rings=4, rot=(0, 0, 20)); m.ball(-.03, .74, -.015, .04, .04, .038, "sign_red", seg=7, rings=4); m.ball(-.072, .735, -.02, .018, .012, .012, "banana", seg=5, rings=3)
    m.ball(-.045, .75, -.05, .007, .007, .004, "ink", seg=4, rings=2); m.sheet([(.02, .66, -.01), (.045, .62, -.035), (.1, .53, -.01), (.05, .6, .02)], "blue", both=True)

    # ---- Miền Tây
    m = model("decor_sampan")
    line = [(-.68, .02, .36), (-.5, .15, .16), (-.2, .23, .05), (.2, .23, .05), (.5, .15, .16), (.68, .02, .36)]  # along, half width, keel
    for (z0, w0, k0), (z1, w1, k1) in zip(line, line[1:]):
        h0, h1 = .28 + .75 * max(0, abs(z0) - .35), .28 + .75 * max(0, abs(z1) - .35)
        for s in (-1, 1):
            for lo, hi, c in ((0, .5, "wood_dark"), (.5, 1, "wood")):
                p = lambda w, h, k, t: (w * s * (.6 + .4 * t), k + (h - k) * t)
                a, b, c1, d = p(w0, h0, k0, lo), p(w1, h1, k1, lo), p(w1, h1, k1, hi), p(w0, h0, k0, hi)
                m.sheet([(*a, z0), (*b, z1), (*c1, z1), (*d, z0)], c, both=True)
            m.tube([(w0 * s, h0, z0), (w1 * s, h1, z1)], .015, "wood_light", seg=4)
        m.sheet([(-w0 * .6, k0, z0), (-w1 * .6, k1, z1), (w1 * .6, k1, z1), (w0 * .6, k0, z0)], "wood_dark", both=True)
    for z in (-.42, .42): m.box(0, .27, z, .32, .025, .08, "wood_light", r=0)
    m.box(0, .13, 0, .36, .03, .62, "wood_light", r=0)
    for i, (x, z, c, r) in enumerate(((-.08, -.22, "leaf_light", .075), (.08, -.2, "orange_dark", .07), (-.07, -.06, "orange", .062), (.06, -.05, "sign_red", .058), (-.1, .08, "sign_red", .055), (0, -.13, "orange", .058), (.1, .07, "orange", .055))): fruit(m, x, .2 + (.07 if i == 5 else 0), z, r, c)
    m.ball(0, .235, .12, .062, .09, .062, "banana", seg=7, rings=5)
    for i in range(5): blade(m, (0, .31, .12), 72 * i, 65, .13, .022, "leaf", steps=1)
    bananas(m, .02, .17, .36, .95, 3)

    m = model("decor_banana_tree")
    pot(m, 0, 0, 0, 1.05, seg=12)
    for x, z, h, k in ((0, .02, .72, 7), (.07, -.05, .46, 4)):
        m.tube([(x, .24, z), (x, .24 + h * .4, z), (x * 1.1, .24 + h * .72, z)], [.05 * (h + .3), .038, .024], "leaf_light", seg=6)
        for i in range(k): blade(m, (x * 1.1, .22 + h * .7, z), 40 + i * 360 / k + 90 * h, 62 - 12 * (i % 2), .46 * (h + .28), .085 * (h + .3), ("leaf", "leaf_light", "leaf")[i % 3], droop=32, steps=4)
    m.tube([(0, .72, 0), (-.06, .74, -.1), (-.08, .56, -.14)], .011, "leaf_dark", seg=4)
    for j in range(2):
        for i, x, z in ring(6, 30 * j): m.ball(-.08 + .04 * x, .63 - .075 * j, -.14 + .04 * z, .017, .042, .017, "leaf_light" if j else "banana", seg=4, rings=3, rot=(18 * z, 0, -18 * x))
    m.ball(-.08, .5, -.14, .026, .045, .026, "plum_shirt", seg=5, rings=3)

    # ---- Đồ chơi
    m = model("decor_kiddie_ride")  # The blue elephant that rocks when you put in a coin.
    c = "shutter_blue"
    m.box(0, .08, .02, .48, .14, .66, "plate_blue", r=.03, seg=1); m.box(0, .155, .02, .38, .02, .54, "blue", r=0); m.lathe([(.07, .16), (.055, .2), (.07, .24), (.05, .29), (0, .29)], "ink", 0, 0, .04, seg=8)
    m.ball(0, .47, .08, .16, .15, .23, c, seg=9, rings=6); m.ball(0, .61, -.19, .135, .13, .13, c, seg=9, rings=6)
    m.tube([(0, .59, -.29), (0, .5, -.38), (0, .5, -.45), (0, .58, -.48)], [.05, .038, .03, .026], c, seg=6)
    for s in (-1, 1):
        m.ball(.16 * s, .63, -.14, .035, .125, .1, c, seg=7, rings=4, rot=(0, -20 * s, -14 * s)); m.ball(.178 * s, .625, -.155, .028, .09, .07, "flower_light", seg=6, rings=3, rot=(0, -20 * s, -14 * s))
        m.ball(.055 * s, .65, -.305, .024, .03, .014, "white", seg=6, rings=3); m.ball(.055 * s, .648, -.318, .012, .018, .008, "ink", seg=4, rings=2)
        for z, dz in ((-.08, -.07), (.2, .06)): m.tube([(.1 * s, .4, z), (.11 * s, .3, z + dz)], [.055, .045], c, seg=5)
    m.lathe([(.158, -.1), (.168, 0), (.158, .1)], "sign_red", 0, .478, .08, seg=8, rot=(90, 0, 0), arc=(90, 270), both=True); m.ball(0, .625, .08, .09, .025, .12, "sign_red", seg=7, rings=4)
    m.tube([(-.13, .74, -.08), (0, .73, -.09), (.13, .74, -.08)], .014, "banana", seg=5)
    m.box(.19, .27, -.14, .09, .22, .09, "steel", r=0); m.box(.19, .32, -.187, .05, .015, .006, "ink", r=0); m.box(.19, .25, -.187, .04, .04, .006, "banana", r=0)

    m = model("decor_claw_machine")
    m.box(0, .29, 0, .6, .5, .5, "sign_red", r=0); m.box(0, .47, -.256, .6, .07, .02, "banana", r=0)
    legs(m, .26, .21, .04, "ink", .06); m.box(-.14, .24, -.256, .2, .2, .012, "banana", r=0); m.box(-.14, .24, -.264, .15, .15, .006, "ink", r=0); m.box(.15, .27, -.256, .09, .14, .012, "steel", r=0); m.box(.15, .3, -.264, .008, .04, .004, "ink", r=0)
    m.box(0, .53, -.27, .56, .04, .13, "banana", r=.01, seg=1, rot=(-14, 0, 0)); m.tube([(-.1, .55, -.28), (-.1, .62, -.29)], .009, "ink", seg=4); m.ball(-.1, .635, -.29, .026, .026, .026, "red", seg=7, rings=5); m.lathe([(.024, 0), (.02, .014), (0, .014)], "candle", .1, .553, -.29, seg=8, rot=(-14, 0, 0))
    m.box(0, .87, 0, .56, .68, .46, "glass", r=0)
    m.picture("toys", 0, .87, -.2315, .54, .66)
    for s in (-1, 1): m.picture("toys", .2815 * s, .87, 0, .45, .66, rot=(0, -90 * s, 0), crop=(0, 0, .8, 1))
    for sx in (-1, 1):
        for sz in (-1, 1): m.box(.28 * sx, .87, .23 * sz, .04, .68, .04, "sign_red", r=0)
    m.box(0, 1.28, 0, .62, .16, .52, "sign_red", r=.025, seg=2); m.box(0, 1.28, -.262, .48, .09, .008, "lamp", r=0)
    for i in range(5): m.ball(-.18 + .09 * i, 1.28, -.268, .02, .02, .006, ("flower", "blue", "banana", "leaf_light", "flower")[i], seg=6, rings=2)


def litter(model):
    """What guests drop, each about a hand wide so a phone shows it, and the broom: design/gdd/litter.md. At most 170
    triangles for a piece. They lie on y = 0."""
    m = model("prop_litter_wrapper")  # A sweet was in it: two twisted ends.
    m.ball(0, .035, 0, .07, .034, .05, "pink", seg=7, rings=4)
    for s in (-1, 1):
        m.sheet([(.055 * s, .03, -.012), (.15 * s, .012, -.062), (.165 * s, .05, 0), (.055 * s, .045, .012)], "flower", both=True)
        m.sheet([(.055 * s, .045, .012), (.165 * s, .05, 0), (.145 * s, .01, .064), (.055 * s, .028, .014)], "flower_light", both=True)
    m.box(0, .068, 0, .05, .008, .05, "white_plain", r=0, rot=(0, 30, 0))

    m = model("prop_litter_cup")  # A cup of milk tea on its side, with the straw and the last pearls.
    m.lathe([(0, 0), (.05, .002), (.066, .17), (.074, .172), (.074, .184), (.04, .2), (0, .2)], lambda c: "glass_tea" if c.y < .07 and c.x > -.09 and c.z < .1 else "white", -.1, .07, 0, seg=9, rot=(0, 0, -84), crease=60)
    m.tube([(.08, .085, 0), (.2, .045, .03)], .011, "teal", seg=4)
    for x, z in ((.15, -.07), (.2, -.03), (.12, .09)): m.ball(x, .013, z, .015, .013, .015, "coffee", seg=5, rings=3)

    m = model("prop_litter_paper")  # The newspaper of a bread roll, crumpled, with its rubber band.
    def crumple(v): return (v.x * (1 + .22 * math.sin(9 * v.y + 5 * v.z)), v.y * (1 + .2 * math.sin(7 * v.x + 2)), v.z * (1 + .24 * math.sin(8 * v.x - 3 * v.y)))
    m.ball(0, .055, 0, .1, .056, .085, "paper", seg=8, rings=5, shape=crumple)
    for x, y, z, w in ((-.02, .1, -.045, .08), (.0, .09, -.062, .1), (.01, .078, -.076, .07)): m.box(x, y, z, w, .008, .012, "steel_dark", r=0, rot=(35, 0, 6))
    m.lathe([(.038, 0), (.044, .006), (.038, .012)], "red", .13, 0, .04, seg=9)

    # A broom of reed, as every house has one. The origin is where the right hand holds it.
    m = model("prop_broom")
    m.tube([(0, .2, 0), (0, -.3, 0)], [.018, .021], "bread", seg=6); m.ball(0, .205, 0, .022, .022, .022, "red", seg=6, rings=3)
    for y, c in ((-.32, "red"), (-.37, "blue"), (-.42, "red")): m.box(.018 * (-.29 - y), y, 0, .07 + .56 * (-.29 - y), .024, .058, c, r=0)
    m.sheet([(-.03, -.29, -.02), (.03, -.29, -.02), (.17, -.72, -.03), (-.13, -.74, -.03)], "straw", both=False, facing=(0, 0, -1))
    m.sheet([(-.03, -.29, .02), (.03, -.29, .02), (.17, -.72, .03), (-.13, -.74, .03)], "straw", both=False, facing=(0, 0, 1))
    m.sheet([(-.03, -.29, -.02), (-.03, -.29, .02), (-.13, -.74, .03), (-.13, -.74, -.03)], "straw_dark", facing=(-1, 0, 0)); m.sheet([(.03, -.29, -.02), (.03, -.29, .02), (.17, -.72, .03), (.17, -.72, -.03)], "straw_dark", facing=(1, 0, 0))
    for i in range(7):
        x = -.12 + .047 * i
        m.sheet([(x - .02, -.7, .0), (x + .022, -.7, .0), (x * 1.15 + .01, -.79 - .02 * (i % 2), .0)], ("straw", "straw_dark")[i % 2], both=True)
