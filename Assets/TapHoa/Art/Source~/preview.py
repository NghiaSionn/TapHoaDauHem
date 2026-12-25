"""Pictures of the clay models. Run: blender -b --factory-startup -P preview.py -- FOLDER VIEW..."""
import bpy, json, math, sys, os
from mathutils import Vector
folder, *views = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
image = bpy.data.images.load(os.path.join(folder, "clay_palette.png")); image.alpha_mode = "CHANNEL_PACKED"  # The alpha holds the glow.
mat = bpy.data.materials.new("clay"); mat.use_nodes = True
nodes, links = mat.node_tree.nodes, mat.node_tree.links
tex = nodes.new("ShaderNodeTexImage"); tex.image = image; tex.interpolation = "Closest"
bsdf = nodes["Principled BSDF"]; bsdf.inputs["Roughness"].default_value = .9; bsdf.inputs["Specular IOR Level"].default_value = .1
links.new(tex.outputs[0], bsdf.inputs["Base Color"])
meshes = {}
for d in [d for f in ("clay_models.json", "clay_icon_models.json") for d in json.load(open(os.path.join(folder, f)))["meshes"]]:
    v, n, t, uv = d["v"], d["n"], d["t"], d["uv"]
    me = bpy.data.meshes.new(d["name"])
    me.from_pydata([(v[i], v[i + 2], v[i + 1]) for i in range(0, len(v), 3)], [], [(t[i], t[i + 2], t[i + 1]) for i in range(0, len(t), 3)])
    layer = me.uv_layers.new()
    for loop in me.loops: layer.data[loop.index].uv = uv[2 * loop.vertex_index:2 * loop.vertex_index + 2]
    me.normals_split_custom_set_from_vertices([(n[i], n[i + 2], n[i + 1]) for i in range(0, len(n), 3)])
    me.materials.append(mat); meshes[d["name"]] = me


def put(name, x=0, y=0, z=0, turn=0):
    o = bpy.data.objects.new(name, meshes[name]); o.location = (x, z, y); o.rotation_euler = (0, 0, -math.radians(turn))
    bpy.context.collection.objects.link(o)


def person(x, z, turn=0, kind=None):
    t = math.radians(turn)
    def p(name, px, py, pz=0): put(name, x + px * math.cos(t) + pz * math.sin(t), py, z - px * math.sin(t) + pz * math.cos(t), turn)
    if kind is None:
        p("char_shopkeeper", 0, 0); p("char_shopkeeper_arm_left", -.235, .64); p("char_shopkeeper_arm_right", .235, .64)
    else:
        p("char_customer", 0, 0); p("char_customer_head_%d" % kind, 0, .92)
        p("char_customer_arm_left", -.2, .82); p("char_customer_arm_right", .2, .82)


def regular(x, z, turn, name):
    t = math.radians(turn)
    def p(part, px, py, pz=0): put("char_regular_" + name + part, x + px * math.cos(t) + pz * math.sin(t), py, z - px * math.sin(t) + pz * math.cos(t), turn)
    p("", 0, 0); p("_head", 0, .92); p("_arm_left", -.2, .82); p("_arm_right", .2, .82)
    if name == "be_ti": p("_windmill", 0, 1.61, -.01)


sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 3.2; sun.data.color = (1, .87, .7); sun.data.angle = .05
sun.rotation_euler = Vector((-.55, .5, -.75)).to_track_quat("-Z", "Y").to_euler(); bpy.context.collection.objects.link(sun)
world = bpy.data.worlds.new("w"); bpy.context.scene.world = world; world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (.72, .78, .92, 1); world.node_tree.nodes["Background"].inputs[1].default_value = .75
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); bpy.context.collection.objects.link(cam)
scene = bpy.context.scene; scene.camera = cam; scene.render.engine = "BLENDER_EEVEE"; scene.eevee.taa_render_samples = 12
scene.view_settings.view_transform = "Standard"


def shot(name, at, to, fov, w=1280, h=720):
    cam.location = (at[0], at[2], at[1]); d = Vector((to[0] - at[0], to[2] - at[2], to[1] - at[1])); cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    cam.data.angle = math.radians(fov); scene.render.resolution_x, scene.render.resolution_y = w, h
    scene.render.filepath = os.path.join(folder, name + ".png"); bpy.ops.render.render(write_still=True)


if "passers" in views:
    put("env_ground"); put("prop_bike_home", 7.75, 0, 1.62)
    for i, name in enumerate(("flowers", "crates", "cyclo")): put("passer_" + name, -2.6 + 2.5 * i, 0, -6.9, 90 if i != 1 else -90)
    shot("passers", (0, 5, -13.5), (0, .5, -6.2), 46)
    shot("passers_front", (4.2, 2.6, -12.4), (0, .7, -6.7), 46)

if "people" in views:
    # Seen by a camera at -z looking to +z: x to the right, so a person looks at us with turn 180.
    for i, turn in enumerate((180, 90, 0)): person(-1.8 + .8 * i, 0, turn)
    for i in range(3): person(.7 + .75 * i, 0, 180 - 25 * (i == 1), i)
    put("char_courier", -3.1, 0, 0, 140)
    for i, g in enumerate(("noodle", "soda", "snack", "candy", "coffee", "fish_sauce", "melon_seed")): put("good_" + g, -1.8 + .32 * i, .1, -1.1, 180)
    put("prop_cat", 1.6, 0, -1.0, 180)
    shot("people", (-.4, 1.9, -5.2), (-.4, .72, 0), 58)
if "regulars" in views:
    for i, name in enumerate(("co_ba", "chu_tu", "ong_sau", "be_ti")):
        regular(-1.5 + i, 0, 170, name); regular(-1.5 + i, 1.3, 15, name)
    shot("regulars", (0, 3.0, -3.9), (0, .75, .4), 52)
FUNNY = (("chicken", 0, 1.36, 0, 0), ("stilts", 0, 0, 0, .65), ("balloons", 0, .72, -.2, 0), ("pillow", 0, .9, -.4, 0),
         ("wardrobe", 0, 0, -.45, 0), ("umbrella", 0, 0, -.27, 0), ("bush", 0, 1.05, 0, 0), ("lion", 0, .96, 0, 0))
if "funny" in views:
    for i, (name, px, py, pz, rise) in enumerate(FUNNY):
        for z, turn in ((0, 170), (2.6, 25)):
            x, t = -4.2 + 1.2 * i, math.radians(turn)
            before = len(bpy.data.objects); person(x, z, turn, i % 3)
            for o in list(bpy.data.objects)[:]:
                if o.name.startswith("char_customer") and abs(o.location.x - x) < .5 and abs(o.location.y - z) < .5: o.location.z += rise
            put("prop_fun_" + name, x + pz * math.sin(t), py + rise, z + pz * math.cos(t), turn)
    shot("funny", (0, 4.2, -7.6), (0, .95, .9), 62, 1920, 1080)
if "decor" in views:
    names = [n for n in meshes if n.startswith("decor_")]
    for i, n in enumerate(names): put(n, -3.2 + 1.25 * (i % 6), 0, -.2 + (1.5 if i < 6 else 0), 25)
    shot("decor", (0, 2.9, -5.0), (0, .35, .55), 60)
if "more" in views:  # What more_items.py makes, in the order it makes it.
    names = [n for n in meshes if n.startswith("decor_")][11:]
    for i, n in enumerate(names): put(n, -4.4 + 1.1 * (i % 9), 0, 2.6 - 1.45 * (i // 9), 20 if n != "decor_carry_pole" else 60)
    shot("more", (0, 4.6, -5.6), (0, .3, .9), 60, 1920, 1080)
    for i, n in enumerate([n for n in meshes if n.startswith("good_")][7:]): put(n, 9 + .3 * (i % 7), 0, .4 * (i // 7), 15)
    shot("more_goods", (9.9, .75, -1.5), (9.9, .12, .2), 50, 1600, 800)
if "shop" in views:
    for n in ("env_room", "env_ground", "env_houses", "env_street_props", "prop_corner"): put(n)
    put("prop_counter", -1.2, 0, -2.6); put("prop_register", -2.0, .9, -1.62); put("prop_scanner", -1.2, .925, -1.55); put("prop_computer", -2.6, 0, -2.6)
    m2 = bpy.data.materials.new("f"); m2.use_nodes = True; t2 = m2.node_tree.nodes.new("ShaderNodeTexImage")
    t2.image = bpy.data.images.load(os.path.join(folder, "clay_floor.png")); m2.node_tree.links.new(t2.outputs[0], m2.node_tree.nodes["Principled BSDF"].inputs[0])
    meshes["env_floor"].materials[0] = m2; put("env_floor")
    for x, small, g in ((-2.4, 0, "noodle"), (-.65, 0, "soda"), (1.1, 0, "snack"), (2.9, 1, "candy")):
        z = 2.13 if small else 2.87
        put("prop_shelf_small" if small else "prop_shelf_wide", x, 0, z)
        for row in (.21, .68):
            for c in range(4 if small else 6): put("good_" + g, x - (.3 if small else .47) + .19 * c, row, z - .22, 180)
    person(0, .6, 40); person(1.6, .5, 200, 0); person(-2, .4, 150, 1); person(.6, -.6, 180, 2); put("char_courier", 5.9, 0, -.85, -90); put("prop_cat", 2.4, .02, -4.3, 180)
    shot("shop", (-.2, 6.6, -8.0), (.3, 0, .1), 60)
if "wing" in views:
    for name in ("env_room_2", "env_floor_2", "env_houses_2", "env_ground", "env_street_props", "prop_corner"): put(name)
    for x in (-7.0, -5.5, -2.4, -.65, 1.1): put("prop_shelf_wide", x, 0, 2.875)
    put("prop_counter", -1.2, 0, -2.6); put("prop_computer", -2.6, 0, -2.6)
    shot("wing", (-6.5, 5.6, -8.2), (-6.3, .5, .2), 40)
    shot("wing_near", (-5.6, 3.0, -3.0), (-6.4, 1.1, 2.6), 60)
