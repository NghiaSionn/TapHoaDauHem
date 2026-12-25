"""blender -b --factory-startup -P blender_lion.py -- OUT MODE(shape|full). Builds the full lion head of 217,000 triangles from spec.json."""
import bpy, bmesh, json, math, os, sys
import numpy as np
from mathutils import Vector, Matrix, noise, kdtree
a = sys.argv[sys.argv.index("--") + 1:]; out, mode = a[0], a[1]; here = os.path.dirname(os.path.abspath(__file__))
spec = json.load(open(os.path.join(here, "spec.json"))); COL = spec["colours"]
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()
scene = bpy.context.scene
lin = lambda h: [((v / 12.92) if v <= .04045 else ((v + .055) / 1.055) ** 2.4) for v in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))]
V = lambda p: Vector((p[0], -p[1], p[2]))
ROUGH = dict(gold=(.28, 1), eye=(.12, 0), iris=(.12, 0), ink=(.1, 0), shine=(.1, 0), tooth=(.3, 0), red=(.42, 0), red_light=(.3, 0), pink=(.5, 0), tongue=(.3, 0), mouth=(.5, 0))
groups = {}

def start(group, col): return groups.setdefault((group, col), [])
def put(group, col, bm, shade=None):
    """shade: value for each vertex, 0 root of a lock and 1 tip."""
    bm.normal_update(); me = bpy.data.meshes.new(group); bm.to_mesh(me); n = len(me.vertices); bm.free()
    at = me.attributes.new("tip", "FLOAT", "POINT"); at.data.foreach_set("value", shade if shade is not None else [.55] * n)
    start(group, col).append(me)

def tube(pts, wide, thick=None, face=None, n=10, ridges=0, closed=False, smooth_tip=True):
    bm = bmesh.new(); pts = [V(p) for p in pts]; rings = []; shade = []; side = None; m = len(pts)
    for i, p in enumerate(pts):
        way = (pts[(i + 1) % m if closed else min(i + 1, m - 1)] - pts[(i - 1) % m if closed else max(i - 1, 0)]).normalized()
        if face is not None: up = V(face); side = way.cross(up).normalized()
        elif side is None: side = way.orthogonal().normalized()
        side = (side - way * side.dot(way)).normalized(); up = side.cross(way).normalized(); w = wide[i]; t = thick[i] if thick else w
        ring = []
        for k in range(n):
            q = 2 * math.pi * k / n; c, s = math.cos(q), math.sin(q)
            lift = 1 + (ridges * math.cos(q * 7 + i * .10) if ridges else 0)
            ring.append(bm.verts.new(p + side * (w * c * lift) + up * (t * s * lift)))
            shade.append(i / (m - 1))
        rings.append(ring)
    pairs = list(zip(rings, rings[1:])) + ([(rings[-1], rings[0])] if closed else [])
    for x, y in pairs:
        for k in range(n): bm.faces.new((x[k], x[(k + 1) % n], y[(k + 1) % n], y[k]))
    if not closed: bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return bm, shade

def frame(n):
    n = V(n).normalized(); x = Vector((0, 0, 1)).cross(n); x = x.normalized() if x.length > 1e-3 else Vector((1, 0, 0)); return Matrix((x, n.cross(x), n)).transposed()

for p in spec["parts"]:
    kind, col, group = p["kind"], p["col"], p.get("group", p["col"] + "_" + p["kind"])
    if kind == "ball":
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=48, v_segments=32, radius=1); f = p.get("fuzz", 0)
        for v in bm.verts:
            k = 1 + (f / p["r"][0]) * (noise.noise(v.co * 9) * 1.6 + noise.noise(v.co * 21)) if f else 1
            v.co = Vector((v.co.x * p["r"][0], v.co.y * p["r"][1], v.co.z * p["r"][2])) * k + V(p["c"])
        put(group, col, bm)
    elif kind == "lock":
        bm, shade = tube(p["pts"], p["wide"], p["thick"], p["face"], n=28 if not p.get("smooth") else 18, ridges=0 if p.get("smooth") else .17); put(group, col, bm, shade if not p.get("smooth") else None)
    elif kind == "tube":
        bm, shade = tube(p["pts"], p["r"], n=14); put(group, col, bm)
    elif kind == "ring":
        m = frame(p["n"]); ring = [V(p["c"]) + m @ Vector((p["R"] * math.cos(i * math.pi / 20), p["R"] * math.sin(i * math.pi / 20), 0)) for i in range(40)]
        bm, _ = tube([(q.x, -q.y, q.z) for q in ring], [p["r"]] * 40, closed=True); put(group, col, bm)
    elif kind == "disc":
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=16, radius=1); m = frame(p["n"])
        for v in bm.verts: v.co = m @ Vector((v.co.x * p["r"][0], v.co.y * p["r"][1], v.co.z * p["r"][2])) + V(p["c"])
        put(group, col, bm)
    elif kind == "lathe":
        bm = bmesh.new(); m = frame(p["axis"]); vs = [bm.verts.new((r, 0, z)) for r, z in p["profile"]]; es = [bm.edges.new(e) for e in zip(vs, vs[1:])]
        bmesh.ops.spin(bm, geom=vs + es, cent=(0, 0, 0), axis=(0, 0, 1), angle=2 * math.pi, steps=40, use_merge=True); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        for v in bm.verts: v.co = m @ v.co + V(p["o"])
        put(group, col, bm)
    else:
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); s = p["size"]
        if kind == "leg":
            t, e = V(p["top"]), V(p["end"])
            for v in bm.verts: k = .5 - v.co.z; w = 1 + .12 * k; v.co = t.lerp(e, k) + Vector((v.co.x * s[0] * w, v.co.y * s[1] * w, 0))
        else:
            turn = Matrix.Rotation(-p["tilt"][2], 3, "Z")
            for v in bm.verts: k = p["taper"] if v.co.z > 0 else 1; v.co = turn @ Vector((v.co.x * s[0] * k, v.co.y * s[1] * k, v.co.z * s[2])) + V(p["c"])
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=p["bevel"], segments=4, profile=.5, affect="EDGES")
        if col.startswith("wood"):
            bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > .05], cuts=10, use_grid_fill=True)
        put(group, col, bm)

def material(col):
    m = bpy.data.materials.get(col)
    if m: return m
    m = bpy.data.materials.new(col); b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); at = m.node_tree.nodes.new("ShaderNodeVertexColor"); at.layer_name = "Col"
    m.node_tree.links.new(at.outputs[0], b.inputs["Base Color"]); r, metal = ROUGH.get(col, (.62, 0)); b.inputs["Roughness"].default_value = r; b.inputs["Metallic"].default_value = metal
    if col in ("red", "red_light", "pink", "yellow", "white", "tongue"): b.inputs["Subsurface Weight"].default_value = .12; b.inputs["Subsurface Radius"].default_value = (.02, .008, .005)
    return m

FUSE = {"fur_white": .0030, "fur_white2": .0030, "fur_yellow": .0029, "fur_yellow2": .0030, "fur_yellow3": .0030, "head": .006, "ear": .006}
KEEP = {"fur_white": .22, "fur_white2": .20, "fur_yellow": .20, "fur_yellow2": .2, "fur_yellow3": .2, "head": .35, "ear": .3}
made = []
for (group, col), meshes in groups.items():
    bm = bmesh.new()
    for me in meshes: bm.from_mesh(me)
    me = bpy.data.meshes.new(group); bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new(group, me); scene.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob
    old = [(v.co.copy(), t.value) for v, t in zip(me.vertices, me.attributes["tip"].data)]
    if mode != "shape" and group in FUSE:
        # What a hand does with clay: melt the pieces together, then smooth the seams.
        r = ob.modifiers.new("Melt", "REMESH"); r.mode = "VOXEL"; r.voxel_size = FUSE[group]; r.use_smooth_shade = True
        s = ob.modifiers.new("Smooth", "SMOOTH"); s.factor = .5; s.iterations = 2 if group.startswith("fur") else 12
        if group in ("head", "ear"):
            t = bpy.data.textures.new("Clay", "CLOUDS"); t.noise_scale = .11; d = ob.modifiers.new("Clay", "DISPLACE"); d.texture = t; d.strength = .007; d.mid_level = .5
        d = ob.modifiers.new("Fewer", "DECIMATE"); d.ratio = KEEP[group]
        me2 = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get())); ob.modifiers.clear(); ob.data = me = me2
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    if group.startswith(("wood", "tooth")): 
        w = ob.modifiers.new("Even", "WEIGHTED_NORMAL"); w.keep_sharp = True
    # colours: base, roots darker, tips lighter, a little change from place to place
    tree = kdtree.KDTree(len(old)); [tree.insert(c, i) for i, (c, _) in enumerate(old)]; tree.balance(); base = lin(COL[col]); layer = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); px = []
    wood = col.startswith("wood"); fur = group.startswith("fur"); warm = lin("E07A1C") if col == "yellow" else lin("C9A878")
    for v in me.vertices:
        c = Vector(base); q = v.co
        if fur:
            t = sum(old[i][1] * w for _, i, w in [(0, i, 1 / (d + 1e-4)) for _, i, d in tree.find_n(q, 3)]) / sum(1 / (d + 1e-4) for _, i, d in tree.find_n(q, 3)); c = Vector(warm).lerp(c, min(1, .45 + t * .9)) if col == "yellow" else Vector(warm).lerp(c, min(1, .72 + t * .5))
        if wood:
            leg = q.z < .22; g = noise.noise(Vector((q.x * 9, q.y * 70, q.z * 6)) if not leg else Vector((q.x * 75, q.y * 75, q.z * 5))); c = c * (1 + .75 * g + .15 * noise.noise(q * 9))
        else: c = c * (1 + .10 * noise.noise(q * 14))
        px += [max(c[0], 0), max(c[1], 0), max(c[2], 0), 1]
    layer.data.foreach_set("color", px); me.materials.clear(); me.materials.append(material(col)); made.append(ob)

if mode != "shape":
    for ob in made:
        if ob.name.startswith("wood"):   # grooves of the grain
            for v in ob.data.vertices: q = v.co; v.co = q + v.normal * (.0022 * noise.noise(Vector((q.x * 9, q.y * 70, q.z * 6)) if q.z > .22 else Vector((q.x * 75, q.y * 75, q.z * 5))))
print("TRIS", sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in made))
for o in made: print("PART", o.name, sum(len(p.vertices) - 2 for p in o.data.polygons))
bpy.ops.wm.save_as_mainfile(filepath=out)
