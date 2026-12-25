"""What lies on the clay: the grain of wood, stains of plaster, strokes of a brush and rows of roof tiles (clay_detail.png,
one kind in each channel, it repeats), and the soft shade in corners, kept in the points of the models. The labels of
goods and other small pictures share clay_palette.png with the colours."""
import hashlib, json, math, os
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

# Which kind of paint a colour has, and how strong: wood, plaster, brush, roof tiles.
WOOD, PLASTER, BRUSH, TILES = range(4)
KINDS = {}
for kind, much, names in (
        (WOOD, 1, "wood wood_light wood_dark"), (WOOD, .75, "rattan rattan_dark straw straw_dark altar"), (WOOD, .35, "carton carton_light"),
        (PLASTER, 1, "cream cream_dark moss moss_dark house_a house_b house_c house_d terra brick pot_clay old_brick"),
        (PLASTER, .8, "pave road road_dark road_light alley steel tile_red tile_cream tile_rose kerb soil"),
        (PLASTER, .5, "steel_dark shutter_blue shutter_line green_shutter tank tank_dark tin tin_rust pot_white"),
        (BRUSH, 1, "leaf leaf_dark leaf_light bush bush_light bush_dark leaf_deep"), (BRUSH, .8, "bread sack canopy silk silk_light cat orange banana"),
        (BRUSH, .5, "plastic plastic_dark till red blue yellow teal bike cub cub_light bike_red plastic_red pink"),
        (TILES, 1, "roof_a roof_b")):
    for n in names.split(): KINDS[n] = (kind, much)
# How many times the picture repeats in one metre: across, along.
SCALE = {WOOD: (1.1, .55), PLASTER: (.36, .36), BRUSH: (.9, .9), TILES: (1 / 2.4, 1 / 2.88)}


def noise(size, seed, across, along, soft=1.0):
    """Clouds that repeat. across and along: how many of them fit in the picture each way."""
    rng = np.random.default_rng(seed)
    f = np.fft.fft2(rng.normal(size=(size, size)))
    k = np.fft.fftfreq(size) * size
    kx, ky = np.meshgrid(k, k)
    r = np.sqrt((kx / across) ** 2 + (ky / along) ** 2)
    out = np.fft.ifft2(f * np.exp(-(r ** 2) / 2 * soft)).real
    return (out - out.mean()) / out.std()


def write_detail(path, size=1024):
    from clay_kit import png
    a = (np.arange(size) + .5) / size
    x, y = np.meshgrid(a, a)
    # Wood: long lines that sway, a few of them deep, and the tone of the plank.
    sway = noise(size, 1, 3, 1.4) * .016 + noise(size, 2, 7, 2.5) * .004
    line = .5 + .5 * np.cos(2 * np.pi * 13 * (x + sway))
    thin = .5 + .5 * np.cos(2 * np.pi * 47 * (x + sway * .9))
    wood = .5 - .115 * line ** 7 - .035 * thin ** 4 + .05 * noise(size, 3, 9, 1.2) + .02 * noise(size, 4, 160, 5)
    for u, v in ((.21, .3), (.68, .74), (.47, .06)):  # Knots.
        dx, dy = (x - u + .5) % 1 - .5, ((y - v + .5) % 1 - .5) * .42
        d = np.hypot(dx, dy)
        wood -= .15 * np.exp(-(d / .013) ** 2) + .08 * np.exp(-((d - .026) / .006) ** 2)
    # Plaster: big soft stains with a harder edge, strokes of the trowel, grains, and thin cracks.
    big = noise(size, 11, 4, 4) + .45 * noise(size, 12, 11, 11) + .2 * noise(size, 13, 30, 30)
    stain = 1 / (1 + np.exp(-(big - 1.0) * 5))
    pale = 1 / (1 + np.exp(-(-big - 1.1) * 5))
    plaster = .5 - .1 * stain + .05 * pale + .025 * big + .014 * noise(size, 14, 26, 90) + .012 * noise(size, 15, 220, 220)
    crack = abs(noise(size, 16, 5, 5) + .3 * noise(size, 17, 22, 22))
    plaster -= .13 * np.exp(-(crack / .022) ** 2) * (noise(size, 18, 3, 3) > .75)
    # Brush: short strokes that lean.
    t = np.roll(noise(size, 21, 60, 7), 0) * .5 + noise(size, 22, 26, 4) * .8
    yy, xx = np.meshgrid(np.arange(size), np.arange(size), indexing="ij")
    brush = .5 + .05 * t[yy, (xx + yy) % size] + .035 * noise(size, 23, 6, 6)
    # Roof: eight by eight tiles in a picture, each row lies over the next one. Down the roof is towards y = 1.
    u, v = x * 8, y * 8
    row, part = np.floor(v), v % 1
    tone = np.random.default_rng(31).normal(size=(8, 8))[(row % 8).astype(int), np.floor(u).astype(int) % 8]
    bow = part + .16 * (np.cos(2 * np.pi * u) * .5 - .5)  # The free edge of a tile is round.
    tiles = .5 + .055 * tone + .035 * noise(size, 32, 22, 22) + .02 * noise(size, 33, 90, 90)
    tiles += .1 * np.exp(-((bow - .88) / .05) ** 2) - .3 * np.exp(-((bow - .985) / .035) ** 2) - .16 * np.exp(-((part - .02) / .07) ** 2)
    tiles -= .08 * np.exp(-((abs(u % 1 - .5) - .5) / .07) ** 2)
    out = np.stack([wood, plaster, brush, tiles], -1).clip(0, 1)
    png(path, size, b"".join(b"\0" + r.tobytes() for r in (out * 255).round().astype("uint8")), alpha=True)


def directions(count):
    """Even over the half ball around +z, more of them near the middle."""
    out = []
    for i in range(count):
        r, a = math.sqrt((i + .5) / count), i * 2.399963
        out.append((r * math.cos(a), r * math.sin(a), math.sqrt(max(0, 1 - r * r))))
    return out


RAYS = directions(28)


def shade(m, cache, near=()):
    """How much light reaches each point of a model: 1 all, 0 none. A point of a very large flat piece stays bright, for
    its shade would lie over the whole piece."""
    v, n, t = m.v, m.n, m.t
    ys = v[1::3]
    ground = m.ground if m.ground is not None else -.06 < min(ys) < .12
    reach = m.reach or min(.75, max(.08, .5 * max(max(v[i::3]) - min(v[i::3]) for i in range(3))))
    # Blender may give the points of one model in another order each time, so the key does not depend on it.
    same = sorted({(round(a, 3), round(b, 3), round(c, 3)) for o in (m, *near) for a, b, c in zip(o.v[::3], o.v[1::3], o.v[2::3])})
    ghosts = set(m.ghosts)
    key = hashlib.md5(json.dumps([same, len(t), ground, reach, len(RAYS)] + ([len(ghosts)] if ghosts else [])).encode()).hexdigest()
    done = cache.setdefault(key, {})
    points = [Vector(v[i:i + 3]) for i in range(0, len(v), 3)]
    faces = [t[i:i + 3] for i in range(0, len(t), 3)]
    around, walls = list(points), [f for i, f in enumerate(faces) if i not in ghosts]
    for o in near:
        walls += [[i + len(around) for i in o.t[k:k + 3]] for k in range(0, len(o.t), 3)]
        around += [Vector(o.v[i:i + 3]) for i in range(0, len(o.v), 3)]
    tree = BVHTree.FromPolygons(around, walls)
    longest = [0.0] * len(points)
    for f in faces:
        k = max((points[f[i]] - points[f[i - 1]]).length for i in range(3))
        for i in f: longest[i] = max(longest[i], k)
    out = []
    for i, p in enumerate(points):
        normal = Vector(n[3 * i:3 * i + 3]).normalized()
        k = "%.3f %.3f %.3f %.1f %.1f %.1f" % (*p, *(c + 0.0 for c in normal))
        if k not in done:
            side = normal.orthogonal().normalized(); up = normal.cross(side)
            at, dark = p + normal * .004, 0.0
            for a, b, c in RAYS:
                way = side * a + up * b + normal * c
                hit = tree.ray_cast(at, way, reach)[3]
                if ground and way.y < -1e-4:
                    d = max(0, at.y) / -way.y
                    if d < reach and (hit is None or d < hit): hit = d
                if hit is not None: dark += 1 - (hit / reach) ** 2
            done[k] = round(1 - dark / len(RAYS), 3)
        big = min(1, max(0, (longest[i] - .8) / .9))
        out.append(round(done[k] * (1 - big) + big, 3))
    return out
