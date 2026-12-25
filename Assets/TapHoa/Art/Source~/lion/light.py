"""Makes the light lion head of the game: one mesh, one printed picture, one icon.
Run: python spec.py; blender -b --factory-startup -P blender_lion.py -- full.blend full; blender -b full.blend -P light.py -- OUT
Then Unity: menu TapHoa, Nhap model dat set, folder OUT."""
import bpy, json, math, os, sys
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
out = sys.argv[sys.argv.index("--") + 1]; os.makedirs(out, exist_ok=True); here = os.path.dirname(os.path.abspath(__file__)); s = bpy.context.scene
HEAD, SIZE, SHIFT, BOLD = 1370, 512, .055, .95        # triangles of the head, pixels, metres to the back, how strong the relief is
OUTWARDS = .003                                     # metres
SEAT = .343                                          # top of the stool, metres
high = [o for o in bpy.data.objects if o.type == "MESH"]; wood = [o for o in high if o.name.startswith("wood")]; head = [o for o in high if o not in wood]


def only(*objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[-1]


def final(o):
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me; return sum(len(p.vertices) - 2 for p in me.polygons)


def shell(objs, name, voxel):
    """Only the skin that can be seen, with the colour of the piece that lies on top there."""
    points, faces, owner = [], [], []
    for o in objs:
        base = len(points); points += [v.co.copy() for v in o.data.vertices]; col = o.data.color_attributes["Col"].data
        for p in o.data.polygons: faces.append([base + v for v in p.vertices]); owner.append([col[v].color[:3] for v in p.vertices])
    tree = BVHTree.FromPolygons(points, faces); copies = []
    for o in objs: c = o.copy(); c.data = o.data.copy(); s.collection.objects.link(c); copies.append(c)
    only(*copies); bpy.ops.object.join(); o = bpy.context.object; o.name = name; m = o.modifiers.new("Melt", "REMESH"); m.mode = "VOXEL"; m.voxel_size = voxel; m.use_smooth_shade = True; final(o)
    layer = o.data.color_attributes.get("Col") or o.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    if layer.domain != "POINT" or len(layer.data) != len(o.data.vertices): o.data.color_attributes.remove(layer); layer = o.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    paint = []
    for v in o.data.vertices:
        at, _, k, _ = tree.find_nearest(v.co); near = min(range(len(faces[k])), key=lambda i: (points[faces[k][i]] - at).length_squared); paint += [*owner[k][near], 1]
    layer.data.foreach_set("color", paint); o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons)); return o


skin = shell(head, "Skin", .0042)

# ---- the light head: the same skin with few triangles, without what the stool hides
low = skin.copy(); low.data = skin.data.copy(); low.name = "Low"; s.collection.objects.link(low)
m = low.modifiers.new("Even", "SMOOTH"); m.factor = .5; m.iterations = 4; d = low.modifiers.new("Fewer", "DECIMATE"); d.use_symmetry = True; d.symmetry_axis = "X"; d.ratio = HEAD / sum(len(p.vertices) - 2 for p in low.data.polygons); final(low)
import bmesh
bm = bmesh.new(); bm.from_mesh(low.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(v.co.z < SEAT - .004 and v.co.y > -.24 for v in f.verts)], context="FACES"); bm.to_mesh(low.data); bm.free()

# ---- the light stool, from the measurements
spec = json.load(open(os.path.join(here, "spec.json"))); bm = bmesh.new()


def block(top, end, a, b, bevel=0):
    """A box between two rectangles: middle, half sizes."""
    r = bmesh.ops.create_cube(bm, size=2)["verts"]
    for v in r: c, h = (top, a) if v.co.z > 0 else (end, b); v.co = Vector((c[0] + v.co.x * h[0], c[1] + v.co.y * h[1], c[2]))
    if bevel: bmesh.ops.bevel(bm, geom=list({e for v in r for e in v.link_edges}), offset=bevel, segments=1, affect="EDGES")


block((0, 0, .344), (0, 0, .226), (.314, .259), (.314, .259), .02)
for p in spec["parts"]:
    if p["kind"] == "leg": t, e, z = p["top"], p["end"], p["size"]; block((t[0], -t[1], .24), (e[0], -e[1], 0), (z[0] / 2, z[1] / 2), (z[0] * .56, z[1] * .56))
    elif p["col"] == "wood_dark": c, z = p["c"], p["size"]; block((c[0], -c[1], c[2] + z[2] / 2), (c[0], -c[1], c[2] - z[2] / 2), (z[0] / 2, z[1] / 2), (z[0] / 2, z[1] / 2))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("Stool"); bm.to_mesh(me); bm.free(); stool = bpy.data.objects.new("Stool", me); s.collection.objects.link(stool)
for o, angle in ((low, 1.25), (stool, .6)):
    for c in list(o.data.color_attributes): o.data.color_attributes.remove(c)
    only(o); bpy.ops.object.shade_smooth_by_angle(angle=angle); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=1.5, island_margin=.004); bpy.ops.object.mode_set(mode="OBJECT")
only(stool, low); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode="OBJECT")
for u in stool.data.uv_layers.active.data: u.uv = u.uv * .55      # the face needs the room more than the stool
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.pack_islands(margin=.005); bpy.ops.object.mode_set(mode="OBJECT")

# ---- print the colour, the soft shade in the folds and the relief of the fur on the light mesh
s.render.engine = "CYCLES"; s.cycles.samples = 48; pr = bpy.context.preferences.addons["cycles"].preferences
try: pr.compute_device_type = "OPTIX"; pr.get_devices(); [setattr(x, "use", x.type == "OPTIX") for x in pr.devices]; s.cycles.device = "GPU"
except TypeError: pass
w = s.world or bpy.data.worlds.new("w"); s.world = w; w.light_settings.distance = .10


def glow(name, relief):
    m = bpy.data.materials.new(name); t = m.node_tree; t.nodes.clear(); e = t.nodes.new("ShaderNodeEmission"); o = t.nodes.new("ShaderNodeOutputMaterial"); t.links.new(e.outputs[0], o.inputs[0])
    if relief:
        g = t.nodes.new("ShaderNodeNewGeometry"); d = t.nodes.new("ShaderNodeVectorMath"); d.operation = "DOT_PRODUCT"; d.inputs[1].default_value = Vector((-.35, -.5, .8)).normalized(); a = t.nodes.new("ShaderNodeMath"); a.operation = "ADD"; a.inputs[1].default_value = 1
        t.links.new(g.outputs["Normal"], d.inputs[0]); t.links.new(d.outputs["Value"], a.inputs[0]); t.links.new(a.outputs[0], e.inputs[0])
    else: v = t.nodes.new("ShaderNodeVertexColor"); v.layer_name = "Col"; t.links.new(v.outputs[0], e.inputs[0])
    return m


def spots():
    """Shows where a point is, a little outside the surface so that a thin brow finds its own side. Two metres are added, so that nothing is below zero."""
    m = bpy.data.materials.new("spot"); t = m.node_tree; t.nodes.clear(); e = t.nodes.new("ShaderNodeEmission"); o = t.nodes.new("ShaderNodeOutputMaterial"); g = t.nodes.new("ShaderNodeNewGeometry"); a = t.nodes.new("ShaderNodeVectorMath"); a.inputs[1].default_value = (2, 2, 2)
    out = t.nodes.new("ShaderNodeVectorMath"); out.operation = "MULTIPLY_ADD"; out.inputs[1].default_value = (OUTWARDS,) * 3; t.links.new(g.outputs["Normal"], out.inputs[0]); t.links.new(g.outputs["Position"], out.inputs[2])
    t.links.new(out.outputs[0], a.inputs[0]); t.links.new(a.outputs[0], e.inputs[0]); t.links.new(e.outputs[0], o.inputs[0]); return m


def dress(objs, m):
    for o in objs: o.data.materials.clear(); o.data.materials.append(m)


paint, relief, spot, dark = glow("paint", False), glow("relief", True), spots(), bpy.data.materials.new("dark"); dark.node_tree.nodes.clear(); pictures = {}
for o in high: o.hide_render = True
for name in ("paint", "shade", "relief", "own", "place"):
    im = bpy.data.images.new(name, SIZE, SIZE, float_buffer=True); im.colorspace_settings.name = "Non-Color"; pictures[name] = im
    for target, source in ((low, [skin]), (stool, wood)):
        for o in (*wood, skin): o.hide_render = not (name == "shade" or o in source)
        for o in (low, stool): o.hide_render = o is not target
        mine = relief.copy() if name == "own" else (spot if target is low else dark).copy() if name == "place" else bpy.data.materials.new("target"); dress([target], mine); node = mine.node_tree.nodes.new("ShaderNodeTexImage"); node.image = im; mine.node_tree.nodes.active = node
        dress([skin, *wood], relief if name == "relief" else paint); s.render.bake.use_clear = target is low
        if name in ("own", "place"): only(target); bpy.ops.object.bake(type="EMIT", margin=6, use_clear=target is low)
        else: only(*source, target); bpy.ops.object.bake(type="AO" if name == "shade" else "EMIT", use_selected_to_active=True, cage_extrusion=.03, max_ray_distance=.10, margin=6, use_clear=target is low)


def px(name): x = np.empty(SIZE * SIZE * 4, np.float32); pictures[name].pixels.foreach_get(x); return x.reshape(-1, 4)[:, :3]


# A ray goes past the thin ends of the fur and prints what lies behind, so the head takes the nearest point of the skin instead.
place, color, rough = px("place").reshape(-1, 3), px("paint").copy(), px("relief").copy(); tree = BVHTree.FromObject(skin, bpy.context.evaluated_depsgraph_get()); col = skin.data.color_attributes["Col"].data; sun = Vector((-.35, -.5, .8)).normalized()
for k in np.nonzero(np.abs(place).sum(1) > 0)[0]:
    at, _, f, _ = tree.find_nearest(Vector(place[k] - 2))
    ids = skin.data.polygons[f].vertices; ws = [1 / ((skin.data.vertices[i].co - at).length_squared + 1e-9) for i in ids]; total = sum(ws)
    color[k] = [sum(w * col[i].color[a] for w, i in zip(ws, ids)) / total for a in range(3)]; rough[k] = 1 + sum(w * skin.data.vertices[i].normal.dot(sun) for w, i in zip(ws, ids)) / total
c = np.clip(color, 0, 1) * (.55 + .45 * np.clip(px("shade"), 0, 1)) * np.clip(1 + BOLD * (rough - px("own")), .62, 1.45); c = np.clip(c, 0, 1); c = np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
im = bpy.data.images.new("out", SIZE, SIZE); im.pixels.foreach_set(np.concatenate([c, np.ones((len(c), 1))], 1).astype(np.float32).ravel()); im.filepath_raw = out + "/paint_lion_head.png"; im.file_format = "PNG"; im.save()

# ---- to Unity: x stays, up is y, the face looks to -z
v, n, uv, t, seen = [], [], [], [], {}
for o in (low, stool):
    me = o.data; me.calc_loop_triangles(); normal = me.corner_normals; place = me.uv_layers.active.data
    for tri in me.loop_triangles:
        ids = []
        for k in tri.loops:
            p, q, u = me.vertices[me.loops[k].vertex_index].co, normal[k].vector, place[k].uv; key = tuple(round(x, 4) for x in (*p, *q, *u))
            if key not in seen: seen[key] = len(v) // 3; v += [round(x, 5) for x in (p.x, p.z, p.y + SHIFT)]; n += [round(x, 4) for x in (q.x, q.z, q.y)]; uv += [round(x, 5) for x in u]
            ids.append(seen[key])
        if len(set(ids)) == 3: t += [ids[0], ids[2], ids[1]]
json.dump({"meshes": [{"name": "decor_lion_head", "v": v, "n": n, "uv": uv, "t": t}]}, open(out + "/clay_models.json", "w")); print("LION", len(t) // 3, "triangles", len(v) // 3, "points")
