"""The measurements of the lion head. 1 px of the reference picture (1275 wide) = 0.0025 m.
Coordinates: x to the right of the viewer, f towards the viewer, z up. Written to spec.json."""
import json, math, os, random
random.seed(7)
C = (0, 0, .578); R = (.287, .278, .272)      # the head ball, from both panels
P = []
def add(kind, col, **k): P.append(dict(kind=kind, col=col, **k))
def sub(a, b): return [a[i] - b[i] for i in range(3)]
def plus(a, b, s=1): return [a[i] + b[i] * s for i in range(3)]
def unit(a):
    l = math.sqrt(sum(v * v for v in a)) or 1; return [v / l for v in a]
def on_head(x, z, lift=0, back=False):
    q = 1 - ((x - C[0]) / R[0]) ** 2 - ((z - C[2]) / R[2]) ** 2
    f = math.sqrt(max(q, 0)) * R[1] * (-1 if back else 1); p = [x, f, z]; return plus(p, normal(p), lift)
def side_head(f, z, s, lift=0):
    q = 1 - (f / R[1]) ** 2 - ((z - C[2]) / R[2]) ** 2; p = [s * math.sqrt(max(q, 0)) * R[0], f, z]; return plus(p, normal(p), lift)
def normal(p): return unit([(p[i] - C[i]) / R[i] ** 2 for i in range(3)])
def spline(pts, t):
    n = len(pts) - 1; u = min(max(t, 0), 1) * n; i = min(int(u), n - 1); u -= i
    a, b, c, d = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, n)]
    return [.5 * (2 * b[k] + (c[k] - a[k]) * u + (2 * a[k] - 5 * b[k] + 4 * c[k] - d[k]) * u * u + (3 * b[k] - a[k] - 3 * c[k] + d[k]) * u ** 3) for k in range(len(b))]
def lock(col, pts, wide, thick, face, group=None):
    """A lock of fur: starts round, is widest at a third, ends in a point."""
    line = [spline(pts, i / 8) for i in range(9)]
    shape = [.62, .85, .98, 1, .94, .8, .6, .34, .04]
    add("lock", col, pts=line, wide=[wide * s for s in shape], thick=[thick * s for s in shape], face=face, group=group or col)
j = lambda v: random.uniform(-v, v)

# ---- stool
for i in range(4): add("box", "wood", c=[0, -.194 + .1295 * i, .285], size=[.628 + j(.008), .125, .118], bevel=.022, tilt=[0, 0, 0], taper=1)
for sx in (-1, 1):
    for sf in (-1, 1): add("leg", "wood", top=[sx * .212, sf * .165, .25], end=[sx * .247, sf * .193, 0], size=[.088, .082], bevel=.02)
    add("box", "wood_dark", c=[sx * .222, 0, .185], size=[.045, .30, .06], bevel=.012, tilt=[0, 0, 0], taper=1)
for sf in (-1, 1): add("box", "wood_dark", c=[0, sf * .17, .19], size=[.40, .045, .062], bevel=.012, tilt=[0, 0, 0], taper=1)

# ---- masses
add("ball", "red", c=list(C), r=list(R), group="head")
add("ball", "red", c=[0, .225, .515], r=[.205, .125, .075], group="head")
add("ball", "red", c=[0, .245, .615], r=[.075, .075, .085], group="head")
add("ball", "red", c=[0, .165, .355], r=[.195, .125, .042], group="head")
add("ball", "red", c=[0, -.045, .49], r=[.262, .232, .168], group="head")
add("ball", "mouth", c=[0, .175, .425], r=[.198, .125, .082])
add("ball", "tongue", c=[0, .222, .392], r=[.105, .075, .026])

# ---- lips and teeth
lip = [[-.205, .185, .425], [-.165, .262, .385], [-.09, .318, .352], [0, .338, .342], [.09, .318, .352], [.165, .262, .385], [.205, .185, .425]]
add("tube", "red_light", pts=[spline(lip, i / 24) for i in range(25)], r=[.017] * 25)
for i in range(9):
    t = .14 + .72 * i / 8; p = spline(lip, t); q = spline(lip, t + .02); d = unit(sub(q, p)); n = [-d[1], d[0], 0]
    add("box", "tooth", c=[p[0] * .93, p[1] - .020, p[2] + .032], size=[.049, .024, .042], bevel=.008, tilt=[0, 0, math.atan2(d[1], d[0])], taper=.9)

# ---- eyes
for s in (-1, 1):
    c = [s * .168, .160, .645]; d = unit([s * .22, .97, -.03]); r = .079
    add("ball", "eye", c=c, r=[r] * 3); up = [0, 0, 1]
    add("ring", "ink", c=plus(c, d, .030), n=d, R=.0745, r=.0085)
    add("disc", "iris", c=plus(c, d, .0655), n=d, r=[.047, .047, .0165]); add("disc", "ink", c=plus(c, d, .0735), n=d, r=[.028, .028, .0115])
    add("disc", "shine", c=plus(plus(plus(c, d, .0835), [s * -.0, 0, 1], .017), [.014, 0, 0]), n=d, r=[.0105, .0105, .004])
    # yellow fur round the eye, lower half
    side = unit([d[1], -d[0], 0])
    for ring, (rad, high, n) in enumerate(((.098, .022, 12), (.086, .016, 11))):
        for k in range(n):
            a = math.radians(-200 + 215 * k / (n - 1)) if s > 0 else math.radians(20 - 215 * k / (n - 1))
            e = [side[i] * math.cos(a) + up[i] * math.sin(a) for i in range(3)]; t = [(-side[i] * math.sin(a) + up[i] * math.cos(a)) * s for i in range(3)]
            root = plus(plus(c, d, (.012, .030)[ring]), e, rad - .012); flare = (.022 if e[0] * s > .1 else .008) * (1 if ring == 0 else .5)
            g = [plus(root, t, -.035), plus(plus(root, e, .010), t, .012), plus(plus(root, e, .010 + flare + abs(j(.012))), t, .062)]
            g = [[q[0], max(q[1], on_head(q[0], q[2], .012)[1] if abs(q[0]) < .275 else -9), q[2]] for q in g]
            lock("yellow", g, .027, .021, plus(d, e, .35), "fur_yellow")
    # the brow: up from the nose, over the eye, out to the temple
    brow = [[s * .060, .285, .600], [s * .078, .272, .665], [s * .108, .245, .728], [s * .168, .205, .772], [s * .232, .125, .770], [s * .272, .045, .735]]
    for row, (up2, n, w, long) in enumerate(((.018, 8, .040, .60), (-.012, 7, .036, .56), (.040, 6, .030, .50))):
        for k in range(n):
            a = -.02 + (.62 if row < 2 else .5) * k / (n - 1) + (.10 if row == 2 else 0); g = [spline(brow, a + long * u) for u in (0, .33, .66, 1)]
            g = [plus(q, normal(q), .004 + .006 * (row != 1)) for q in g]; fan = [0, .15, .5, 1]
            far = .7 + .6 * random.random(); g = [[q[0] + s * .016 * fan[m], q[1], q[2] + up2 * (.35 + .65 * min(1, 1.6 * m / 3)) + (.030, -.026, .034)[row] * fan[m] * far] for m, q in enumerate(g)]
            lock("yellow", g, w, .027, normal(g[1]), "fur_yellow")

# ---- nose
add("ball", "green", c=[0, .331, .602], r=[.063] * 3, fuzz=.0045)
for s in (-1, 1): add("ball", "green", c=[s * .077, .296, .577], r=[.037, .037, .034], fuzz=.0025); add("ball", "green_dark", c=[s * .083, .327, .574], r=[.014, .009, .015])

# ---- moustache, beard and cheeks
for s in (-1, 1):
    m = [[s * .0, .345, .513], [s * .08, .350, .527], [s * .165, .308, .503], [s * .245, .215, .470], [s * .300, .10, .474]]
    add("tube", "white", pts=[spline(m, i / 12 * .9) for i in range(13)], r=[.026, .029, .031, .033, .033, .033, .032, .030, .028, .025, .021, .016, .010], group="fur_white")
    for row, (dz, df, n, fall, long, w) in enumerate(((-.022, .012, 11, .046, .105, .027), (.006, .026, 10, .030, .100, .028), (.024, .010, 9, .004, .095, .024))):
        for k in range(n):
            a = (.02 + .80 * k / (n - 1)) * (.97 if row else 1); q = spline(m, a); t = unit(sub(spline(m, min(1, a + .12)), spline(m, max(0, a - .05)))); L = long * (.85 + .3 * random.random())
            q = plus(q, [0, df, dz]); f = unit([s * a * .9, 1 - a * .75, (-.45, .1, .6)[row]])
            g = [plus(q, t, -.02), plus(plus(q, t, L * .42), [0, .006, -fall * .25]), plus(plus(q, t, L), [s * .004, -.006, -fall + j(.006)])]
            lock("white", g, w * (1 - .25 * a), .020, f, "fur_white")
b = [[-.215, .165, .398], [-.175, .245, .358], [-.095, .307, .325], [0, .328, .315], [.095, .307, .325], [.175, .245, .358], [.215, .165, .398]]
add("tube", "white", pts=[spline(b, i / 24) for i in range(25)], r=[.012 + .014 * math.sin(math.pi * i / 24) for i in range(25)], group="fur_white")
for row, n in enumerate((15, 14)):
    for k in range(n):
        a = (k + .5 * row) / 14; a = min(a, 1); p = spline(b, a); o = unit([p[0] * 1.2, p[1] - .06, 0]); L = (.074, .050)[row] + .026 * math.sin(math.pi * a) + j(.013); lean = j(.012) + p[0] * .10
        lock("white", [plus(plus(p, o, -.004 + .012 * row), [0, 0, .006]), plus(plus(p, o, .014 + .010 * row), [lean * .4, 0, -L * .5]), plus(plus(p, o, .004 + .006 * row), [lean, 0, -L])], (.027, .024)[row], .018, o, "fur_white")
for k in range(11):
    a = .16 + .68 * k / 10; p = plus(spline(b, a), [0, -.022, -.012]); o = unit([p[0], p[1] - .06, 0]); L = .058 + .062 * math.sin(math.pi * k / 10) ** 1.5 + j(.014)
    lock("yellow", [p, plus(plus(p, o, .012), [0, 0, -L * .5]), plus(p, [-p[0] * .06, .004, -L])], .024, .018, o, "fur_yellow2")
for s in (-1, 1):
    arc = [(-.085, .590), (-.100, .53), (-.085, .465), (-.040, .405), (.030, .365), (.110, .345)]
    for k in range(11):
        a = k / 10; f, z = spline(arc, a); r = side_head(f, z, s, -.004); ang = math.radians(152 + 86 * a)   # which way it points, seen from the side
        go = [s * .62, math.cos(ang) * .9, math.sin(ang) * .9]; L = .108 + .022 * math.sin(math.pi * a) + j(.020); go = plus(go, [0, j(.12), j(.12)])
        lock("white", [r, plus(plus(r, go, L * .5), [s * .012, 0, 0]), plus(plus(r, go, L), [s * .004, 0, .010])], .027, .018, [s, 0, .1], "fur_white2")
        if k < 10:
            f1, z1 = spline(arc, a + .05); r1 = side_head(f1, z1, s, .006); lock("white", [r1, plus(plus(r1, go, L * .4), [s * .016, 0, 0]), plus(plus(r1, go, L * .84), [s * .012, 0, .006])], .024, .016, [s, 0, .1], "fur_white2")
        f2, z2 = f + .042, z + .016; r2 = side_head(f2, z2, s, .006)
        lock("yellow", [r2, plus(plus(r2, go, L * .42), [s * .012, 0, 0]), plus(plus(r2, go, L * .84), [s * .008, 0, .004])], .026, .018, [s, 0, .1], "fur_yellow3")

# ---- horn, badge, ears
ax = unit([0, .045, .13]); o = [0, .100, .826]
add("lathe", "gold", o=o, axis=ax, profile=[[0, -.02], [.066, -.02], [.075, -.008], [.077, .004], [.071, .015], [.060, .019], [.056, .026], [.052, .045], [.044, .075], [.034, .102], [.024, .124], [.013, .136], [0, .140]])
n = normal(on_head(0, .738)); q = on_head(0, .738)
add("lathe", "gold", o=q, axis=n, profile=[[0, -.012], [.040, -.012], [.045, 0], [.043, .010], [.035, .013], [.030, .008], [.028, .010], [.022, .022], [.012, .028], [0, .030]])
for s in (-1, 1):
    ear = [[s * .160, -.095, .745], [s * .215, -.128, .815], [s * .250, -.160, .868], [s * .266, -.186, .905]]
    line = [spline(ear, i / 8) for i in range(9)]; face = unit([s * .42, .9, .05])
    add("lock", "red", pts=line, wide=[.086, .092, .092, .087, .077, .064, .048, .030, .010], thick=[.05, .05, .046, .042, .037, .031, .025, .018, .007], face=face, group="ear", smooth=1)
    pink = [plus(plus(p, face, .036 - .0028 * i), [0, 0, -.004]) for i, p in enumerate(line)]
    add("lock", "pink", pts=pink, wide=[.040, .056, .060, .057, .049, .039, .027, .014, .003], thick=[.026, .028, .027, .025, .022, .018, .013, .008, .002], face=face, group="ear_in", smooth=1)

# ---- gold swirls, laid on the head
def swirl(place, size, turns, flip, tail, r):
    pts = []
    for i in range(27):
        a = i / 26 * turns * 2 * math.pi; q = size * (.16 + .84 * (i / 26)) ; pts.append((flip * q * math.cos(a), q * math.sin(a)))
    x, y = pts[-1]; pts += [(x + flip * tail * u, y + tail * .55 * math.sin(math.pi * u)) for u in (.25, .5, .75, 1)]
    add("tube", "gold", pts=[place(a, b) for a, b in pts], r=[r * (.75 + .25 * min(1, i / 8)) * (1 if i < len(pts) - 5 else (len(pts) - i) / 5.5) for i in range(len(pts))])
for s in (-1, 1):
    swirl(lambda a, b: on_head(s * (.078 + a), .786 + b, .004), .024, 1.35, 1, .035, .0065)
    swirl(lambda a, b: side_head(.030 + a, .535 + b, s, .004), .038, 1.35, 1, .060, .0095)
    swirl(lambda a, b: side_head(.165 + a * .7, .520 + b, s, .006), .020, 1.2, 1, .030, .006)
COL = dict(red="C8281E", red_light="D93A2B", yellow="F2B534", white="F5EFE2", green="1F8F4C", green_dark="0E5A2E", gold="D9A23A", wood="9A6236", wood_dark="7A4B28", mouth="6E1210", tongue="B4281F", tooth="F7F0DF", eye="FBF7EE", ink="1C1412", iris="7A3A1C", shine="FFFFFF", pink="E8A79A")
json.dump(dict(parts=P, colours=COL), open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "spec.json"), "w"))
print(len(P), "parts")
