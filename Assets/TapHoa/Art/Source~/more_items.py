"""The goods and the decor of the thirteen packs of version 1.0. Fronts look to -z, origins are on the floor.
models.py calls goods(model), goods(model, fine=True) for the pictures, and decor(model)."""
import math


def ring(count, start=0):
    for i in range(count):
        a = math.radians(start + 360 * i / count)
        yield i, math.sin(a), math.cos(a)


def goods(model, fine=False):
    new = (lambda name: model("icon_" + name)) if fine else model
    s = (lambda n: n * 3) if fine else (lambda n: n)
    soft = dict(r=.012, seg=3 if fine else 1)
    plain = dict(r=.006, seg=2) if fine else dict(r=0)

    m = new("good_bread")
    for x, z, a in ((-.035, .02, 7), (.036, -.012, -6)):
        m.ball(x, .15, z, .045, .135, .04, "bread", seg=s(6), rings=s(4), rot=(0, 0, a))
        for y in (.19, .225) if fine else (.2,): m.box(x - .003, y, z - .036, .05, .009, .012, "cream", rot=(0, 0, a + 24), **plain)
    m.lathe([(.05, 0), (.085, .13)], "paper", seg=s(8), sz=.75, both=True)
    m.box(0, .07, -.055, .06, .045, .008, "red", rot=(-14, 0, 0), **plain)

    m = new("good_egg")
    m.lathe([(0, 0), (.065, 0), (.088, .075), (.09, .085), (.078, .075), (0, .06)], "rattan", seg=s(9))
    for i, x, z in ring(4 if fine else 3, 40): m.ball(.041 * x, .1, .041 * z, .034, .043, .034, "glass" if i % 2 else "white", seg=s(5), rings=s(3))
    m.ball(0, .145, 0, .034, .043, .034, "white", seg=s(5), rings=s(3))

    m = new("good_notebook")
    for x, z, a, c in ((.012, .022, -7, "teal_soft"), (-.004, -.014, 4, "funny_dark")):
        m.box(x, .125, z, .165, .23, .026, c, rot=(0, 0, a), **plain)
        m.box(x + .006, .126, z, .164, .212, .016, "white", r=0, rot=(0, 0, a))
        m.box(x, .16, z - .015, .11, .07, .006, "white", r=0, rot=(0, 0, a))
        for y in (.172, .15) if fine else (.16,): m.box(x, y, z - .0185, .085, .007, .002, "steel", r=0, rot=(0, 0, a))

    m = new("good_ice_cream")
    for x, z, c, d, a in ((-.036, .015, "teal_soft", "white", 6), (.038, -.012, "pink", "coffee", -5)):
        m.box(x, .035, z, .02, .09, .012, "wood_light", r=0, rot=(0, 0, a))
        m.box(x, .155, z, .072, .19, .036, c, r=.018 if fine else 0, seg=3, rot=(0, 0, a))
        m.box(x + (.006 if x < 0 else .004), .215, z, .08, .08, .044, d, r=.018, seg=3 if fine else 1, rot=(0, 0, a))

    m = new("good_detergent")
    m.box(0, .13, 0, .175, .23, .08, "navy", r=.026, seg=4 if fine else 1)
    m.box(0, .25, 0, .165, .025, .018, "plate_blue", **plain)
    m.ball(0, .13, -.038, .066, .066, .012, "white", seg=s(8), rings=s(2))
    for i, x, y in ring(3): m.ball(.026 * x, .13 + .026 * y, -.05, .025, .025, .008, ("plate_blue", "yellow", "red")[i], seg=s(5), rings=s(2))

    m = new("good_tea")
    m.box(0, .095, 0, .14, .19, .11, "leaf_dark", **soft)
    m.box(0, .205, 0, .148, .034, .118, "gold", **soft)
    m.box(0, .09, -.056, .1, .11, .006, "cream", r=0)
    for x, y, a in ((-.016, .1, 35), (.018, .104, -35), (0, .075, 0)): m.ball(x, y, -.061, .012, .026, .004, "leaf", seg=s(4), rings=s(2), rot=(0, 0, a))

    m = new("good_rice")
    m.ball(0, .105, 0, .092, .11, .065, "sack", seg=s(7), rings=s(4), shape=lambda v: (v.x, max(v.y, -.86), v.z))
    m.lathe([(.05, .195), (.028, .213), (.05, .25)], "sack", seg=s(6), sz=.7, both=True)
    m.lathe([(.032, .205), (.034, .213), (.032, .221)], "red", seg=s(6), sz=.75)
    m.ball(0, .105, -.058, .046, .046, .012, "leaf", seg=s(6), rings=s(2))
    m.ball(0, .105, -.068, .012, .03, .005, "yellow", seg=s(4), rings=s(2), rot=(0, 0, 20))

    m = new("good_mooncake")
    m.box(0, .035, 0, .18, .07, .16, "silk", **plain)
    m.box(0, .036, -.081, .1, .035, .004, "gold", r=0)
    m.lathe([(0, .07), (.066, .07), (.074, .085), (.074, .12), (.062, .135), (0, .133)], "orange_dark", seg=s(8), crease=60)
    for i, x, z in ring(6): m.ball(.036 * x, .134, .036 * z, .018, .008, .018, "bread", seg=s(4), rings=s(2))
    m.ball(0, .136, 0, .016, .01, .016, "gold", seg=s(5), rings=s(2))

    m = new("good_dried_squid")
    for x, z, a in ((.03, .016, -10), (-.026, -.012, 8)):
        m.ball(x, .16, z, .052, .085, .013, "squid", seg=s(6), rings=s(4), rot=(0, 0, a))
        m.sheet([(x - .07, .215, z), (x, .275, z - .004), (x + .07, .215, z), (x, .19, z - .012)], "squid", both=True)
        for i in range(4): m.tube([(x - .024 + .016 * i, .09, z), (x - .036 + .024 * i, .012, z - .006)], [.008, .004], "squid_dark", seg=s(3))
    m.box(0, .245, -.02, .06, .022, .03, "red", **plain)

    m = new("good_peanut")
    m.lathe([(0, 0), (.03, 0), (.08, .16), (.074, .165)], "paper", seg=s(8))
    m.lathe([(.047, .045), (.063, .096)], "red", seg=s(8), sz=1.02, sx=1.02)
    m.ball(0, .155, 0, .07, .035, .07, "peanut", seg=s(7), rings=s(3))
    for i, x, z in ring(4, 15): m.ball(.034 * x, .19 + .006 * (i % 2), .034 * z, .03, .016, .016, "peanut" if i % 2 else "bread", seg=s(4), rings=s(3), rot=(0, i * 50, 20))

    m = new("good_sandal")
    for x, z, a in ((.046, .02, -6), (-.044, -.016, 6)):
        m.ball(x, .13, z, .046, .13, .02, "sandal", seg=s(7), rings=s(3), rot=(0, 0, a), shape=lambda v: (v.x * (1.05 + .12 * v.y), v.y, v.z))
        m.tube([(x - .04, .15, z - .012), (x - .016, .19, z - .046), (x + .016, .19, z - .046), (x + .04, .15, z - .012)], .016, "orange_dark", seg=s(3)) if fine else m.box(x, .17, z - .024, .09, .035, .03, "orange_dark", r=0, rot=(0, 0, a))
        for y in (.05, .085): m.box(x, y, z - .02, .036, .009, .006, "straw_dark", r=0, rot=(0, 0, a))

    m = new("good_scarf")
    for i in range(3): m.box(0, .034 + .06 * i, 0, .18 - .006 * i, .054, .15, "white", r=.02 if fine else 0, seg=3)
    for x in (-.055, 0, .055): m.box(x, .094, -.0005, .02, .178, .154, "ink", r=0)
    for y in (.034, .154): m.box(0, y, -.001, .182, .015, .153, "ink", r=0)

    m = new("good_top")
    m.lathe([(0, 0), (.008, .004), (.014, .03), (.075, .12), (.08, .15), (.06, .175), (.02, .185), (.016, .235), (0, .24)],
            lambda c: "steel" if c.y < .028 else ("leaf_light" if c.y < .09 else ("yellow" if c.y < .12 else ("red" if c.y < .16 else "wood_light"))), seg=s(8), crease=60)
    m.tube([(.018, .2, 0), (.06, .215, -.05), (.085, .12, -.07), (.09, .008, -.04)], .005, "white", seg=s(3))


def legs(m, w, d, h, colour, thick=.035, lean=1.08):
    for sx in (-1, 1):
        for sz in (-1, 1): m.tube([(w * sx, h, d * sz), (w * lean * sx, .005, d * lean * sz)], thick, colour, seg=4)


def decor(model):
    # ---- Ăn sáng
    m = model("decor_bread_cart")
    m.box(0, .3, 0, .62, .5, .46, "sign_red", r=.02, seg=1)
    m.box(0, .32, -.235, .5, .26, .015, "banana", r=0)
    m.ball(0, .32, -.245, .17, .06, .02, "bread", seg=8, rings=3)
    m.box(0, .57, 0, .68, .04, .52, "steel", r=0)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box(.3 * sx, .8, .21 * sz, .025, .44, .025, "steel", r=0)
    m.box(0, .8, .205, .58, .42, .012, "glass", r=0)
    for i in range(5): m.box(-.28 + .14 * i, 1.05, 0, .14, .05, .56, "white" if i % 2 else "red", r=0)
    for i in range(5): m.ball(-.2 + .1 * i, .63, -.02 + .04 * (i % 2), .042, .042, .13, "bread", seg=5, rings=3)
    for s in (-1, 1): m.lathe([(.07, -.02), (.07, .02), (0, .02)], "tyre", .28 * s, .07, 0, seg=7, rot=(0, 0, 90))

    m = model("decor_coal_stove")
    m.lathe([(0, 0), (.17, 0), (.21, .1), (.2, .3), (.23, .33), (.19, .33), (.16, .27), (0, .27)],
            lambda c: "candle" if c.y > .25 and math.hypot(c.x, c.z) < .15 else "terra", seg=10)
    m.box(0, .11, -.2, .14, .09, .03, "ink", r=0); m.box(0, .1, -.212, .1, .04, .02, "candle", r=0)
    for i, x, z in ring(3): m.box(.18 * x, .35, .18 * z, .05, .05, .05, "terra", r=0)
    m.lathe([(0, .37), (.17, .37), (.2, .42), (.2, .58), (.215, .59), (.12, .64), (.03, .655), (0, .655)], "steel", seg=12)
    m.ball(0, .675, 0, .03, .025, .03, "ink", seg=5, rings=3)
    for s in (-1, 1): m.tube([(.2 * s, .52, -.05), (.26 * s, .53, 0), (.2 * s, .52, .05)], .014, "steel_dark", seg=4)

    # ---- Góc bếp
    m = model("decor_cupboard")
    for sx in (-1, 1):
        for sz in (-1, 1): m.box(.29 * sx, .58, .19 * sz, .045, 1.16, .045, "wood", r=0)
    for y in (.2, .62, 1.16): m.box(0, y, 0, .64, .035, .44, "wood_light", r=0)
    m.box(0, .4, 0, .56, .38, .37, "wood_dark", r=0)
    for s in (-1, 1):
        m.box(.14 * s, .41, -.19, .25, .34, .02, "green_shutter", r=.01, seg=1); m.ball(.035 * s, .41, -.21, .014, .014, .014, "gold", seg=4, rings=2)
    m.box(0, .89, .18, .56, .5, .015, "wood", r=0)
    for i in range(3): m.lathe([(.035, .64), (.085, .72), (.075, .72), (0, .67)], ("white", "plate_blue", "white")[i], -.18 + .18 * i, 0, 0, seg=8)
    m.lathe([(0, 1.18), (.1, 1.18), (.12, 1.28), (.08, 1.31), (0, 1.32)], "steel", .12, 0, 0, seg=8)
    for i in range(3): m.lathe([(.1, 0), (.1, .012), (0, .012)], ("white", "teal_soft", "white")[i], -.17 + .02 * i, .75 + .09 * i, .15 - .03 * i, seg=8, rot=(80, 0, 0))

    m = model("decor_rice_cooker")
    m.box(0, .4, 0, .5, .035, .42, "wood_light", r=.012, seg=1); legs(m, .19, .15, .39, "wood")
    m.lathe([(0, .42), (.15, .42), (.17, .45), (.175, .62), (.165, .64)], "white", seg=12)
    m.lathe([(.18, .635), (.18, .655), (.12, .7), (0, .715)], "red", seg=12)
    m.ball(0, .73, 0, .04, .022, .025, "ink", seg=6, rings=3)
    m.box(0, .5, -.172, .08, .08, .02, "plastic", r=0); m.ball(0, .49, -.185, .014, .014, .008, "candle", seg=5, rings=2)
    for i, x, y in ring(5): m.ball(-.1 + .018 * x, .56 + .018 * y, -.142, .013, .013, .008, "pink", seg=4, rings=2)
    for s in (-1, 1): m.box(.185 * s, .6, 0, .035, .03, .1, "ink", r=0)

    # ---- Đi học
    m = model("decor_school_desk")
    m.box(0, .56, -.08, .62, .035, .34, "wood_light", r=.012, seg=1, rot=(-7, 0, 0)); m.box(0, .5, -.05, .56, .08, .28, "wood", r=0)
    for s in (-1, 1): m.box(.27 * s, .25, -.06, .04, .5, .26, "wood_dark", r=0)
    m.box(0, .31, .25, .56, .035, .18, "wood_light", r=.012, seg=1)
    for s in (-1, 1): m.box(.23 * s, .15, .25, .04, .3, .15, "wood_dark", r=0)
    m.box(-.1, .588, -.1, .2, .014, .15, "white", r=0, rot=(-7, 8, 0)); m.box(-.1, .597, -.1, .008, .006, .15, "red", r=0, rot=(-7, 8, 0))
    m.lathe([(.035, .58), (.04, .67), (0, .64)], "blue", .2, 0, -.04, seg=7)
    for i, c in enumerate(("yellow", "red", "leaf")): m.box(.185 + .015 * i, .69, -.04, .01, .1, .01, c, r=0, rot=(6 * i - 6, 0, 8 - 9 * i))

    m = model("decor_globe")
    m.box(0, .42, 0, .46, .035, .46, "wood", r=.012, seg=1); legs(m, .17, .17, .41, "wood_dark")
    m.lathe([(0, .44), (.12, .44), (.1, .47), (.02, .49), (.018, .56)], "gold_dark", seg=9)
    m.ball(0, .75, 0, .175, .175, .175, "blue", seg=11, rings=7)
    for x, y, z, a, b in ((-.07, .82, -.14, .06, .04), (.06, .73, -.155, .045, .07), (.14, .82, -.06, .04, .05), (-.15, .7, -.05, .035, .06), (0, .9, -.07, .06, .03), (0, .63, -.12, .05, .025)):
        m.ball(x, y, z, a, b, a, "leaf", seg=5, rings=3)
    m.lathe([(.185, -.012), (.205, -.012), (.205, .012), (.185, .012)], "gold", 0, .75, 0, seg=14, rot=(90, 0, 20), arc=(-10, 190))

    # ---- Tủ kem
    m = model("decor_ice_box")
    m.box(0, .33, 0, .62, .42, .44, "white", r=.03, seg=1)
    m.box(0, .57, 0, .66, .08, .48, "plate_blue", r=.025, seg=1); m.box(.12, .62, 0, .24, .025, .3, "steel", r=0)
    for i, (c, d) in enumerate((("pink", "red"), ("banana", "orange"), ("teal_soft", "teal"))):
        x = -.17 + .17 * i
        m.box(x, .37, -.226, .09, .17, .02, c, r=.03 if i == 1 else .009, seg=1); m.box(x, .42, -.232, .092, .07, .02, d, r=0); m.box(x, .255, -.226, .022, .07, .012, "wood_light", r=0)
    for sx in (-1, 1):
        for sz in (-1, 1): m.lathe([(.06, -.02), (.06, .02), (0, .02)], "tyre", .25 * sx, .06, .16 * sz, seg=6, rot=(0, 0, 90))
    m.ball(-.2, .65, .05, .035, .05, .035, "gold", seg=6, rings=3)

    m = model("decor_parasol")
    m.lathe([(0, 0), (.17, 0), (.18, .05), (.05, .09), (0, .09)], "steel_dark", seg=9)
    m.tube([(0, .05, 0), (0, 1.34, 0)], .02, "white", seg=6)
    for i in range(8): m.lathe([(.4, 1.12), (.41, 1.16), (.25, 1.29), (0, 1.36)], ("red", "yellow")[i % 2], seg=2, arc=(45 * i, 45 * i + 45), both=True)
    m.ball(0, 1.38, 0, .025, .03, .025, "white", seg=5, rings=3)
    m.box(0, .42, 0, .4, .025, .4, "plastic_red", r=.01, seg=1)
    m.lathe([(.03, .433), (.038, .53), (0, .52)], "glass_tea", .1, 0, -.08, seg=7)

    # ---- Giặt giũ
    m = model("decor_wash_basin")
    m.lathe([(0, .01), (.22, .01), (.3, .2), (.32, .21), (.29, .2), (.26, .14), (0, .14)], "steel", seg=12)
    for x, z, c, r in ((-.1, .03, "pink", .1), (.08, .09, "banana", .09), (.05, -.09, "blue", .085)): m.ball(x, .17, z, r, .06, r * .9, c, seg=6, rings=3)
    for i, x, z in ring(7, 10): m.ball(.21 * x, .18, .21 * z, .035 + .008 * (i % 3), .03, .035, "white_plain", seg=5, rings=3)
    m.box(.12, .3, .1, .2, .42, .03, "wood_light", r=0, rot=(28, 20, 0))
    for i in range(5): m.box(.12 - .012 * i + .02, .2 + .055 * i, .02 + .03 * i, .17, .014, .02, "wood", r=0, rot=(28, 20, 0))
    m.box(-.24, .045, -.24, .1, .05, .065, "leaf_light", r=.015, seg=1)

    m = model("decor_clothes_rack")
    for s in (-1, 1):
        m.tube([(.31 * s, .01, -.22), (.31 * s, 1.0, 0)], .014, "steel", seg=4); m.tube([(.31 * s, .01, .22), (.31 * s, 1.0, 0)], .014, "steel", seg=4)
    m.tube([(-.35, 1.0, 0), (.35, 1.0, 0)], .016, "steel", seg=5)
    for x, c, d in ((-.2, "white", "blue"), (.03, "flower", "flower_light"), (.23, "banana", "red")):
        m.box(x, .77, 0, .16, .34, .035, c, r=.012, seg=1)
        for s in (-1, 1): m.box(x + .09 * s, .87, 0, .08, .11, .03, c, r=0, rot=(0, 0, 38 * s))
        m.box(x, .74, -.002, .165, .035, .04, d, r=0); m.tube([(x - .06, .945, 0), (x, .99, 0), (x + .06, .945, 0)], .007, "wood", seg=3)

    # ---- Trà đá
    m = model("decor_tea_cooler")
    m.box(0, .34, 0, .44, .035, .42, "plastic_red", r=.012, seg=1); legs(m, .17, .16, .33, "plastic_red")
    m.lathe([(0, .36), (.15, .36), (.165, .38), (.165, .68), (.15, .7)], "orange", seg=12)
    m.lathe([(.172, .68), (.172, .74), (.13, .77), (0, .77)], "white", seg=12)
    m.lathe([(.167, .47), (.167, .57)], "white", seg=12)
    m.box(0, .42, -.18, .035, .035, .06, "red", r=0); m.tube([(-.08, .76, 0), (-.05, .82, 0), (.05, .82, 0), (.08, .76, 0)], .012, "steel_dark", seg=4)
    for x in (-.15, .16): m.lathe([(.024, .36), (.03, .45), (0, .435)], "glass_tea", x, 0, -.14, seg=6)

    m = model("decor_chess_table")
    m.box(0, .44, 0, .52, .04, .52, "wood_light", r=.012, seg=1); legs(m, .2, .2, .43, "wood")
    m.box(0, .466, 0, .42, .012, .42, "chess", r=0)
    for i in range(6): m.box(-.175 + .07 * i, .4735, 0, .006, .003, .38, "brick", r=0); m.box(0, .4735, -.175 + .07 * i, .38, .003, .006, "brick", r=0)
    for i, (x, z) in enumerate(((-2, -2), (0, -2), (2, -1), (-1, 0), (1, 1), (-2, 2), (2, 2))):
        m.lathe([(.025, 0), (.025, .022), (0, .023)], "white" if i % 2 else "red", .07 * x + .035, .474, .07 * z + .035, seg=7)

    # ---- Miệt vườn
    m = model("decor_water_jar")
    m.lathe([(0, 0), (.18, 0), (.3, .22), (.32, .4), (.27, .6), (.19, .68), (.22, .72), (.2, .73), (0, .7)], "brick", seg=14)
    m.lathe([(.323, .36), (.323, .42)], "terra", seg=14)
    m.lathe([(.235, .73), (.235, .765), (0, .77)], "wood_light", seg=12); m.box(0, .785, 0, .3, .03, .05, "wood", r=0)
    m.lathe([(0, .8), (.06, .8), (.07, .87), (.06, .87), (0, .82)], "wood_dark", .08, 0, -.05, seg=8); m.tube([(.1, .86, -.1), (.17, .9, -.3)], .012, "wood_light", seg=4)

    m = model("decor_carry_pole")
    m.tube([(0, .62, -.62), (0, .7, 0), (0, .62, .62)], [.016, .024, .016], "wood_light", seg=5)
    for s in (-1, 1):
        m.lathe([(0, .02), (.16, .02), (.25, .15), (.26, .17), (.2, .13), (0, .12)], "rattan", 0, 0, .43 * s, seg=10)
        for i, x, z in ring(3, 30): m.tube([(.24 * x, .16, .43 * s + .24 * z), (0, .63, .52 * s)], .006, "rattan_dark", seg=3)
        for i, x, z in ring(4): m.ball(.1 * x, .2, .43 * s + .1 * z, .068, .06, .068, ("dragon", "orange")[s > 0], seg=5, rings=3)
        m.ball(0, .26, .43 * s, .062, .058, .062, ("dragon", "leaf_light")[s > 0], seg=6, rings=3)
    m.lathe([(.2, .73), (.09, .82), (0, .87)], "straw", 0, 0, 0, seg=10, both=True)

    # ---- Trung thu
    m = model("decor_star_lantern")
    m.lathe([(0, 0), (.15, 0), (.16, .03), (.03, .06), (0, .06)], "wood_dark", seg=9); m.tube([(0, .04, 0), (0, .8, 0)], .017, "wood_light", seg=5)
    tip = [(.3 * x * (1 if i % 2 == 0 else .4), 1.02 + .3 * y * (1 if i % 2 == 0 else .4)) for i, x, y in ring(10)]
    for i in range(10):
        a, b = tip[i], tip[(i + 1) % 10]
        for s in (-1, 1): m.sheet([(a[0], a[1], 0), (b[0], b[1], 0), (0, 1.02, .085 * s)], "silk" if i % 2 else "silk_light", facing=(0, 0, s))
    m.lathe([(.29, -.01), (.31, -.01), (.31, .01), (.29, .01), (.29, -.01)], "banana", 0, 1.02, 0, seg=18, rot=(90, 0, 0))
    m.ball(0, 1.02, -.08, .04, .04, .02, "banana", seg=7, rings=3)
    for i in range(0, 10, 2): m.box(tip[i][0], tip[i][1], 0, .05, .05, .03, ("flower", "leaf_light", "blue", "orange", "teal")[i // 2], r=0, rot=(0, 0, 45))

    m = model("decor_lion_head")
    m.box(0, .3, 0, .46, .035, .42, "wood", r=.012, seg=1); legs(m, .17, .15, .29, "wood_dark")
    m.ball(0, .56, .03, .27, .25, .23, "lion", seg=9, rings=5); m.ball(0, .43, -.14, .2, .08, .12, "white", seg=8, rings=4)
    m.box(0, .42, -.235, .22, .035, .05, "ink", r=0); m.ball(0, .52, -.23, .06, .045, .04, "leaf", seg=6, rings=3)
    for s in (-1, 1):
        m.ball(.11 * s, .63, -.17, .072, .072, .05, "white", seg=7, rings=3); m.ball(.11 * s, .63, -.215, .03, .034, .02, "ink", seg=6, rings=3)
        m.ball(.11 * s, .725, -.16, .09, .026, .05, "banana", seg=6, rings=3, rot=(0, 0, 14 * s)); m.ball(.25 * s, .72, .02, .04, .1, .07, "banana", seg=6, rings=3, rot=(0, 0, -30 * s))
    m.lathe([(.05, 0), (0, .15)], "gold", 0, .78, -.06, seg=6)
    for i, x, z in ring(5, -90): m.ball(.24 * x, .36, .05 + .2 * abs(z), .055, .06, .055, "white", seg=4, rings=2)

    # ---- Ra biển
    m = model("decor_coracle")
    m.lathe([(0, .02), (.42, .02), (.6, .18), (.65, .36), (.68, .38), (.68, .42), (.63, .42), (.57, .2), (.4, .08), (0, .07)],
            lambda c: "rattan_dark" if c.y > .355 else "rattan", seg=18)
    m.lathe([(.63, .27), (.652, .3)], "wood_dark", seg=18)
    m.box(0, .3, .1, 1.1, .035, .16, "wood_light", r=0)
    m.tube([(-.35, .32, -.2), (.45, .6, .3)], .018, "wood", seg=5); m.ball(.53, .63, .35, .1, .02, .06, "wood_light", seg=7, rings=3, rot=(0, -32, 19))
    m.ball(-.2, .15, -.2, .15, .07, .13, "teal_soft", seg=8, rings=3)
    for i in range(3): m.ball(-.28 + .1 * i, .23, -.18 - .04 * (i % 2), .06, .022, .025, "steel", seg=5, rings=2, rot=(0, 30 * i, 0))

    m = model("decor_swim_ring")
    m.lathe([(.16, .02), (.25, 0), (.3, .07), (.25, .14), (.16, .12), (.14, .07), (.16, .02)], lambda c: "red" if int((math.atan2(c.x, c.z) + 9.0) * 6 / 6.2832) % 2 else "white", seg=12, crease=80)
    m.lathe([(.15, .16), (.24, .14), (.29, .21), (.24, .28), (.15, .26), (.13, .21), (.15, .16)], "yellow", seg=12, crease=80)
    m.ball(0, .37, -.24, .08, .12, .075, "yellow", seg=7, rings=4); m.ball(0, .49, -.25, .1, .095, .1, "yellow", seg=8, rings=5)
    m.ball(0, .47, -.355, .055, .02, .05, "orange", seg=6, rings=3)
    for s in (-1, 1): m.ball(.05 * s, .52, -.33, .015, .02, .012, "ink", seg=5, rings=3)
    m.ball(0, .3, .27, .06, .06, .05, "yellow", seg=6, rings=3)

    # ---- Karaoke
    m = model("decor_speaker")
    m.box(0, .48, 0, .42, .84, .34, "ink", r=.035, seg=1)
    for y, r, c in ((.32, .155, "aqua"), (.64, .11, "flower")):
        m.lathe([(r, 0), (r, .02), (r - .02, .022), (r - .03, .005), (.05, -.005), (0, .02)], lambda p: c if math.hypot(p.x, p.y - y) > r - .03 else "steel_dark", 0, y, -.172, seg=14, rot=(-90, 0, 0))
    for i in range(5): m.box(-.12 + .06 * i, .81, -.173, .035, .02 + .012 * (i % 3), .01, ("candle", "banana", "leaf_light")[i % 3], r=0)
    m.tube([(-.13, .88, .12), (-.13, 1.08, .14), (.13, 1.08, .14), (.13, .88, .12)], .014, "steel", seg=4)
    for s in (-1, 1): m.lathe([(.06, -.02), (.06, .02), (0, .02)], "tyre", .19 * s, .06, .1, seg=7, rot=(0, 0, 90))
    m.tube([(.02, .915, -.06), (.13, .94, -.1)], [.016, .02], "steel_dark", seg=5); m.ball(.15, .945, -.107, .032, .032, .032, "steel", seg=6, rings=4)

    m = model("decor_old_tv")
    m.box(0, .22, 0, .64, .4, .42, "wood", r=.015, seg=1)
    for s in (-1, 1): m.box(.15 * s, .22, -.213, .27, .32, .015, "wood_light", r=0); m.ball(.035 * s, .22, -.225, .014, .014, .01, "gold", seg=4, rings=2)
    m.box(0, .64, .02, .54, .42, .36, "wood_dark", r=.03, seg=1); m.box(-.055, .645, -.165, .37, .33, .03, "ink", r=.02, seg=1)
    m.ball(-.055, .645, -.17, .165, .14, .03, "tube", seg=8, rings=4, shape=lambda v: (max(-.8, min(.8, v.x)) * 1.2, max(-.8, min(.8, v.y)) * 1.2, v.z))
    for i, y in enumerate((.74, .66)): m.lathe([(.026, 0), (.022, .02), (0, .02)], "gold", .2, y, -.165, seg=7, rot=(-90, 0, 0))
    for i in range(3): m.box(.2, .58 - .025 * i, -.166, .07, .01, .01, "cream", r=0)
    for s in (-1, 1): m.tube([(.03 * s, .85, .04), (.2 * s, 1.12, .07)], .007, "steel", seg=3)
    m.ball(.0, .86, .04, .05, .025, .04, "ink", seg=6, rings=3)

    # ---- Thú vui
    m = model("decor_fish_tank")
    m.box(0, .4, 0, .66, .035, .4, "wood", r=.012, seg=1); legs(m, .27, .15, .39, "wood_dark"); m.box(0, .12, 0, .56, .03, .3, "wood", r=0)
    m.box(0, .61, .0, .6, .34, .32, "aqua", r=0); m.box(0, .46, -.002, .604, .05, .322, "straw", r=0)
    for y in (.43, .79): m.box(0, y, 0, .62, .022, .34, "steel_dark", r=0)
    for sx in (-1, 1): m.box(.303 * sx, .61, -.16, .015, .36, .015, "steel_dark", r=0)
    for x, y, c, s in ((-.15, .68, "candle", 1), (.05, .6, "orange", -1), (.18, .7, "banana", 1)):
        m.ball(x, y, -.168, .05, .03, .012, c, seg=7, rings=3); m.sheet([(x - .04 * s, y, -.17), (x - .09 * s, y + .03, -.17), (x - .09 * s, y - .03, -.17)], c, both=True); m.ball(x + .028 * s, y + .006, -.18, .006, .006, .004, "ink", seg=4, rings=2)
    for x in (-.24, -.04, .25):
        for k in (-1, 1): m.ball(x + .015 * k, .54, -.166, .012, .06, .008, "leaf", seg=4, rings=3, rot=(0, 0, -14 * k))

    m = model("decor_bird_cage")
    m.lathe([(0, 0), (.16, 0), (.17, .03), (.03, .06), (0, .06)], "wood_dark", 0, 0, .1, seg=9); m.tube([(0, .04, .1), (0, 1.25, .1), (0, 1.33, .04), (0, 1.27, -.02)], .015, "wood_dark", seg=5)
    m.lathe([(0, .74), (.16, .74), (.17, .76), (.17, .79), (0, .79)], "wood_light", 0, 0, -.02, seg=12)
    for i, x, z in ring(9): m.tube([(.16 * x, .78, -.02 + .16 * z), (.16 * x, 1.05, -.02 + .16 * z), (.1 * x, 1.17, -.02 + .1 * z), (0, 1.22, -.02)], .005, "rattan_dark", seg=3)
    for y in (.92, 1.05): m.lathe([(.158, y), (.168, y + .008), (.158, y + .016)], "wood", 0, 0, -.02, seg=12)
    m.tube([(-.15, .87, -.02), (.15, .87, -.02)], .008, "wood", seg=3)
    m.ball(.02, .92, -.02, .05, .045, .04, "leaf_light", seg=7, rings=4); m.ball(-.03, .96, -.03, .032, .032, .032, "leaf_light", seg=6, rings=4); m.ball(-.066, .957, -.034, .016, .01, .01, "orange", seg=4, rings=2)
    m.sheet([(.05, .92, -.02), (.12, .88, -.04), (.12, .885, 0)], "leaf", both=True)

    # ---- Miền Tây
    m = model("decor_sampan")
    line = [(-.68, .02, .3), (-.5, .15, .16), (-.2, .23, .06), (.2, .23, .06), (.5, .15, .16), (.68, .02, .3)]  # along, half width, keel
    for (z0, w0, k0), (z1, w1, k1) in zip(line, line[1:]):
        h0, h1 = .3 + .5 * max(0, abs(z0) - .4), .3 + .5 * max(0, abs(z1) - .4)
        for s in (-1, 1):
            m.sheet([(w0 * s, h0, z0), (w1 * s, h1, z1), (w1 * s * .6, k1, z1), (w0 * s * .6, k0, z0)], "wood", both=True)
            m.tube([(w0 * s, h0, z0), (w1 * s, h1, z1)], .014, "wood_light", seg=4)
        m.sheet([(-w0 * .6, k0, z0), (-w1 * .6, k1, z1), (w1 * .6, k1, z1), (w0 * .6, k0, z0)], "wood_dark", both=True)
    for z in (-.3, .3): m.box(0, .27, z, .4, .025, .09, "wood_light", r=0)
    for i, (x, z, c) in enumerate(((-.07, 0, "leaf"), (.07, .04, "leaf"), (0, -.12, "leaf_dark"), (.02, .15, "banana"), (-.08, .16, "orange"), (.09, -.12, "dragon"))): m.ball(x, .18, z, .085, .075, .085, c, seg=7, rings=4)
    m.tube([(.12, .3, -.45), (.2, .36, .45)], .014, "wood_light", seg=4); m.ball(.21, .37, .52, .035, .012, .1, "wood_light", seg=6, rings=3)

    m = model("decor_banana_tree")
    m.ball(0, .03, 0, .24, .06, .22, "soil", seg=9, rings=3)
    for x, z, h in ((0, .04, .85), (.14, -.06, .5), (-.13, -.03, .6)):
        m.tube([(x, .02, z), (x * 1.1, h * .6, z), (x * 1.15, h, z)], [.055 * (h + .25), .042, .026], "leaf_light", seg=6)
        for i, a, b in ring(5 if h > .7 else 4, 90 * h):
            r = .3 * h + .06
            p = [(x * 1.15, h - .03, z), (x * 1.15 + r * .55 * a, h + .2, z + r * .55 * b), (x * 1.15 + r * 1.15 * a, h + .1, z + r * 1.15 * b)]
            w = .075
            for q, t in zip(p, p[1:]):
                e0, e1 = (.02, w) if q is p[0] else (w, .012)
                m.sheet([(q[0] - e0 * b, q[1], q[2] + e0 * a), (t[0] - e1 * b, t[1], t[2] + e1 * a), (t[0] + e1 * b, t[1], t[2] - e1 * a), (q[0] + e0 * b, q[1], q[2] - e0 * a)], ("leaf", "leaf_light")[i % 2], both=True)
    m.tube([(0, .8, 0), (0, .82, -.13), (0, .6, -.17)], .012, "leaf_dark", seg=4)
    for i, x, z in ring(7): m.ball(.045 * x, .68 - .05 * (i % 2), -.17 + .045 * z, .018, .045, .018, "banana", seg=5, rings=3, rot=(18 * z, 0, -18 * x))
    m.ball(0, .56, -.17, .03, .05, .03, "plum_shirt", seg=5, rings=3)

    # ---- Đồ chơi
    m = model("decor_kiddie_ride")
    m.box(0, .08, 0, .5, .16, .64, "plate_blue", r=.03, seg=1); m.box(0, .09, -.325, .3, .07, .012, "banana", r=0)
    m.lathe([(.08, .16), (.05, .2), (.05, .3), (0, .3)], "steel_dark", seg=8)
    m.ball(0, .47, .03, .17, .16, .25, "flower_light", seg=9, rings=4); m.ball(0, .62, -.22, .14, .14, .14, "flower_light", seg=8, rings=4)
    m.tube([(0, .6, -.34), (0, .47, -.4), (0, .43, -.35)], [.045, .035, .028], "flower_light", seg=6)
    for s in (-1, 1):
        m.ball(.15 * s, .64, -.17, .035, .11, .09, "flower", seg=7, rings=3, rot=(0, 0, -12 * s)); m.ball(.06 * s, .66, -.34, .02, .026, .014, "ink", seg=5, rings=3)
        for z in (-.09, .16): m.ball(.11 * s, .33, z, .05, .075, .05, "flower_light", seg=6, rings=3)
    m.ball(0, .61, .07, .12, .04, .13, "red", seg=7, rings=3); m.tube([(-.14, .77, -.12), (0, .75, -.13), (.14, .77, -.12)], .014, "banana", seg=4)
    m.box(.19, .28, .25, .1, .26, .09, "red", r=0); m.box(.19, .34, .2, .05, .02, .012, "ink", r=0)

    m = model("decor_claw_machine")
    m.box(0, .26, 0, .58, .5, .5, "flower", r=0); m.box(0, .3, -.255, .24, .2, .014, "ink", r=0)
    m.box(0, .545, -.27, .56, .04, .12, "banana", r=0, rot=(-16, 0, 0)); m.tube([(-.12, .56, -.28), (-.12, .63, -.29)], .008, "steel", seg=4); m.ball(-.12, .64, -.29, .022, .022, .022, "red", seg=5, rings=3); m.ball(.1, .57, -.29, .026, .014, .02, "candle", seg=6, rings=3)
    for sx in (-1, 1):
        for sz in (-1, 1): m.box(.27 * sx, .85, .23 * sz, .03, .66, .03, "white", r=0)
    m.box(0, .85, .23, .53, .64, .012, "teal_soft", r=0); m.box(0, .53, .02, .52, .03, .42, "white", r=0)
    m.box(0, 1.24, 0, .6, .15, .52, "funny_dark", r=.02, seg=1); m.box(0, 1.24, -.264, .44, .085, .012, "lamp", r=0)
    for i, (x, z, c) in enumerate(((-.17, -.08, "banana"), (0, -.1, "pink"), (.17, -.07, "leaf_light"), (-.09, .07, "blue"), (.1, .08, "orange"))):
        m.ball(x, .61, z, .08, .075, .075, c, seg=5, rings=3)
        if z < 0:
            for s in (-1, 1): m.ball(x + .045 * s, .69, z, .026, .03, .02, c, seg=4, rings=2); m.ball(x + .026 * s, .625, z - .074, .01, .013, .006, "ink", seg=4, rings=2)
    m.tube([(.05, 1.17, 0), (.05, .96, 0)], .008, "steel_dark", seg=4)
    for i, x, z in ring(3): m.tube([(.05, .96, 0), (.05 + .06 * x, .9, .06 * z), (.05 + .03 * x, .84, .03 * z)], .009, "steel_dark", seg=3)
