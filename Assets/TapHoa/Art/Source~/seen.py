"""Things that never move, and a camera that never turns: what nobody can ever see is left out, and one light mesh throws
the shadows of all of it. docs/architecture ADR-0007 has the budget of 100 thousand triangles.

The numbers of the camera and the sun are those of CameraTuning.asset and Lighting.asset. Change them there, and run
models.py again."""
import math
import bmesh, bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

# Where a model stands in Shop.unity. Models that code moves are not here.
FIXED = {"env_houses": (0, 0, 0), "env_houses_2": (0, 0, 0), "env_street_props": (0, 0, 0), "env_ground": (0, 0, 0),
         "env_front": (0, 0, 0), "env_front_2": (0, 0, 0), "env_sides": (0, 0, 0), "env_sides_2": (0, 0, 0),
         "env_room": (0, 0, 0), "env_room_2": (0, 0, 0), "prop_corner": (0, 0, 0), "prop_counter": (-1.2, 0, -2.6),
         "prop_computer": (-2.6, 0, -2.6), "gift_machine": (3.875, 0, -3.88)}
SHADES = {"env_shade": ("env_houses", "env_street_props", "env_room", "prop_corner", "prop_counter", "prop_computer", "gift_machine"),
          "env_shade_2": ("env_houses_2", "env_street_props", "env_room_2", "prop_corner", "prop_counter", "prop_computer", "gift_machine")}
PASSERS = ("passer_flowers", "passer_crates", "passer_cyclo")  # They move, so each has a shadow mesh of its own.
MAPS = ((-4.375, 7.625, -5.375, 2.875), (-8.875, 7.625, -5.375, 2.875))
PITCH, HEIGHT, BACK, TAN, WIDE = 50, 6.6, 5.4, math.tan(math.radians(30)), 16 / 9
DECOR_PITCH, MARGIN = 64, .04
SUNS = ((54, -50), (46, -58), (52, -50))
MOST_SHADE = 3400  # Triangles of the mesh for the shadows.
SPARE = .5  # Metres around a triangle that may still be on the screen.
SMALL = .35  # A piece smaller than this throws no shadow.


def fit(world, pitch, tan, aspect, covered):
    """CameraMath.Fit."""
    near, far = math.atan((-1 + 2 * covered + 2 * MARGIN) * tan), math.atan((1 - 2 * MARGIN) * tan)
    down, up = math.radians(pitch) - near, math.radians(pitch) - far
    high = max((world[3] - world[2]) / (1 / math.tan(up) - 1 / math.tan(down)),
               (world[1] - world[0]) / 2 * math.sin(down) / ((1 - 2 * MARGIN) * tan * aspect * math.cos(near)))
    return Vector(((world[0] + world[1]) / 2, high, world[2] - high / math.tan(down))), pitch


def views():
    out = []
    for aspect in (1.2, 4 / 3, WIDE, 2.4):
        tan = TAN if aspect >= WIDE else TAN * WIDE / aspect
        for world in MAPS:
            plays = [(Vector((world[0] + (world[1] - world[0]) * i / 8, HEIGHT, world[2] + (world[3] - world[2]) * k / 4 - BACK)), PITCH)
                     for i in range(9) for k in range(5)]
            wide = [fit(world, pitch, tan, aspect, covered) for pitch, covered in ((DECOR_PITCH, .2), (DECOR_PITCH, .4), (PITCH, 0))]
            between = [(p.lerp(q, t), a + (b - a) * t) for p, a in plays[::4] for q, b in wide for t in (.33, .66)]
            for at, pitch in plays + wide + between:
                a = math.radians(pitch)
                out.append((at, Vector((0, -math.sin(a), math.cos(a))), Vector((0, math.cos(a), math.sin(a))), tan * aspect, tan))
    return out


VIEWS = views()
EYES = [at for at, *_ in VIEWS[::37]]


def on_a_screen(parts):
    """For each triangle whether it looks to some camera that has it in its picture."""
    p = np.array([[tuple(q) for q in part[1:4]] for part in parts]); normal = np.array([tuple(part[4]) for part in parts])
    mid = p.mean(1); size = np.linalg.norm(p - mid[:, None], axis=2).max(1) + SPARE
    out = np.zeros(len(parts), bool)
    for at, ahead, up, wide, high in VIEWS:
        to = mid - np.array(at); far = to @ np.array(ahead)
        out |= (((to * normal).sum(1) <= .001) & (far + size > .1) & (abs(to[:, 0]) - far * wide < size * math.hypot(1, wide))
                & (abs(to @ np.array(up)) - far * high < size * math.hypot(1, high)))
    return out


def corners(m, at):
    points = [Vector((m.v[i] + at[0], m.v[i + 1] + at[1], m.v[i + 2] + at[2])) for i in range(0, len(m.v), 3)]
    for k in range(0, len(m.t), 3):
        a, b, c = (points[i] for i in m.t[k:k + 3])
        yield k, a, b, c, (b - a).cross(c - a).normalized()


def is_covered(tree, points, normal):
    """Whether other parts of the same model are before it, from everywhere. A large triangle always counts as free."""
    if max((points[i] - points[i - 1]).length for i in range(3)) > .6: return False
    mid = sum(points, Vector()) / 3
    spots = [mid] + [p.lerp(mid, .15) for p in points] + [((points[i] + points[i - 1]) / 2).lerp(mid, .1) for i in range(3)]
    for at in EYES:
        for spot in spots:
            start = spot + normal * .003
            way = at - start
            if normal.dot(way) > 0 and tree.ray_cast(start, way.normalized(), way.length)[0] is None: return False
    return True


def shown(m):
    """The triangles that somebody can see one day."""
    if m.name not in FIXED: return m.t
    parts = list(corners(m, FIXED[m.name]))
    tree = BVHTree.FromPolygons([p for part in parts for p in part[1:4]], [(i, i + 1, i + 2) for i in range(0, 3 * len(parts), 3)])
    return [i for (k, a, b, c, normal), free in zip(parts, on_a_screen(parts)) if free and not is_covered(tree, (a, b, c), normal)
            for i in m.t[k:k + 3]]


def lighter(bm, share):
    """The same shape with fewer triangles."""
    mesh = bpy.data.meshes.new("shade"); bm.to_mesh(mesh); bm.free()
    thing = bpy.data.objects.new("shade", mesh); bpy.context.collection.objects.link(thing)
    change = thing.modifiers.new("less", "DECIMATE"); change.ratio = min(1, share)
    out = bmesh.new(); out.from_mesh(thing.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh())
    bmesh.ops.triangulate(out, faces=out.faces); bpy.data.objects.remove(thing)
    return out


def shades(models, make):
    """One mesh for the shadows of everything that stands still. Only what looks to the sun, without the small things."""
    suns = [Vector((-math.sin(math.radians(y)) * math.cos(math.radians(p)), math.sin(math.radians(p)), -math.cos(math.radians(y)) * math.cos(math.radians(p)))) for p, y in SUNS]
    by = {m.name: m for m in models}
    for name, parts in SHADES.items():
        bm = bmesh.new()
        for part in parts:
            m, at = by[part], FIXED[part]
            box = {}
            for k, a, b, c, _ in corners(m, at):
                low, high = box.setdefault(m.q[k // 3], ([9e9] * 3, [-9e9] * 3))
                for p in (a, b, c):
                    for i in range(3): low[i], high[i] = min(low[i], p[i]), max(high[i], p[i])
            for k, a, b, c, normal in corners(m, at):
                low, high = box[m.q[k // 3]]
                if math.dist(low, high) < SMALL or all(normal.dot(s) <= 0 for s in suns): continue
                bm.faces.new([bm.verts.new(p) for p in (a, b, c)])
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.002)
        bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(8), verts=bm.verts, edges=bm.edges)
        bmesh.ops.triangulate(bm, faces=bm.faces)
        bm = lighter(bm, MOST_SHADE / len(bm.faces))
        write(make(name), bm)
    for name in PASSERS:
        bm = bmesh.new()
        for _, a, b, c, normal in corners(by[name], (0, 0, 0)): bm.faces.new([bm.verts.new(p) for p in (a, b, c)])
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.002)
        write(make(name + "_shade"), lighter(bm, 600 / len(bm.faces)))


def write(out, bm):
    bm.normal_update()
    for f in bm.faces:
        for v in f.verts:
            out.t.append(len(out.v) // 3); out.v += [round(x, 3) for x in v.co]; out.n += [round(x, 3) for x in f.normal]; out.uv += [0, 0]
    bm.free()
