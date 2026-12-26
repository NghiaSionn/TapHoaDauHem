"""Icons of the goods and decor, taken from the clay models, with an ink line around them like the rest of the interface.
Run: blender -b --factory-startup -P icons.py -- FOLDER OUT [NAME...]  (no names: all of them)"""
import bpy, math, os, sys
import numpy as np
sys.dont_write_bytecode = True
folder, out, *only = sys.argv[sys.argv.index("--") + 1:]
sys.argv = [sys.argv[0], "--", folder]
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from preview import cam, meshes, scene, sun
from clay_kit import png
from mathutils import Matrix, Vector

SIZE, BIG, LINE = 256, 512, 15
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = BIG
scene.eevee.taa_render_samples = 16
cam.data.type = "ORTHO"
sun.rotation_euler = Vector((.5, .75, -.7)).to_track_quat("-Z", "Y").to_euler()
sun.data.color, sun.data.energy = (1, .95, .88), 3.0
scene.world.node_tree.nodes["Background"].inputs[1].default_value = .95
os.makedirs(out, exist_ok=True)
TURN = {"bicycle": 62, "deck_chair": 48, "rug": 0, "plastic_table": 30, "stand_fan": 22, "carry_pole": 62, "sampan": 52, "coracle": 0, "face_happy": 0, "face_soso": 0, "face_sad": 0, "cross": 0,
        **{n: 196 for n in ("man", "teo", "nam", "bay", "tam", "hai", "chin")}}
# (shift to the side, lean in degrees, wider) of each copy, from back to front. An icon over a shelf must be at least
# 32 of its 40 dp wide (design/gdd/shelves.md), and one can or one bag is too narrow for that.
COPIES = {"good_noodle": [(.052, -9, 1), (-.045, 7, 1)], "good_soda": [(.07, -8, 1), (-.052, 6, 1)],
          "good_snack": [(.058, -9, 1), (-.05, 7, 1)], "good_candy": [(0, 0, 1.4)],
          "good_coffee": [(.078, -7, 1.1), (-.07, 5, 1.1)], "good_fish_sauce": [(.082, -8, 1.12), (-.072, 6, 1.12)],
          "good_bread": [(.05, -8, 1.1), (-.05, 6, 1.1)], "good_notebook": [(0, 0, 1.15)], "good_ice_cream": [(0, 0, 1.3)],
          "good_detergent": [(.052, -9, 1), (-.045, 7, 1)], "good_tea": [(.06, -7, 1.05), (-.055, 5, 1.05)],
          "good_rice": [(.055, -8, 1.05), (-.05, 6, 1.05)], "good_dried_squid": [(0, 0, 1.38)],
          "good_mango": [(0, 0, 1.45)], "good_greens": [(0, 0, 1.2)], "good_canned_fish": [(0, 0, 1.4)], "good_phone_card": [(0, 0, 1.15)],
          "good_peanut": [(.06, -9, 1), (-.055, 7, 1)], "good_sandal": [(0, 0, 1.34)], "good_top": [(.065, -9, 1), (-.055, 7, 1)]}
away = Vector((0, -1, .42)).normalized()
ink = np.array([74, 48, 36]) / 255
path = os.path.join(out, "raw.png")


def drawing():
    """The render as it is now, with the line around it. The colours are already multiplied by the alpha."""
    scene.render.filepath = path; bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(path, check_existing=False)
    px = np.empty(BIG * BIG * 4, dtype=np.float32); image.pixels.foreach_get(px); bpy.data.images.remove(image)
    px = px.reshape(BIG, BIG, 4)[::-1]
    solid = px[..., 3]
    grown = solid.copy()
    for dy in range(-LINE, LINE + 1):
        for dx in range(-LINE, LINE + 1):
            if dx * dx + dy * dy > LINE * LINE or (dx * dx + dy * dy < (LINE - 1.6) ** 2 and (dx % 5 or dy % 5)): continue
            grown = np.maximum(grown, np.roll(solid, (dy, dx), (0, 1)))
    colour = px[..., :3] * solid[..., None] + ink * (1 - solid[..., None])
    return np.concatenate([colour * grown[..., None], grown[..., None]], 2)


for name, mesh in meshes.items():
    if only and name not in only: continue
    if not name.startswith(("icon_good_", "icon_shop_", "icon_gift_", "icon_help_", "decor_")): continue
    name = name.replace("icon_", "")
    back = Vector((0, -1, 1.6)).normalized() if name == "decor_rug" else away
    cam.rotation_euler = (-back).to_track_quat("-Z", "Y").to_euler()
    turn = cam.rotation_euler.to_matrix()
    items = []
    for side, lean, wide in COPIES.get(name, [(0, 0, 1)]):
        item = bpy.data.objects.new(name, mesh)
        spin = Matrix.Rotation(math.radians(TURN.get(name.split("_", 1)[1], 20)), 4, "Z")
        item.matrix_world = Matrix.Translation((side, 0, 0)) @ Matrix.Rotation(math.radians(-lean), 4, "Y") @ Matrix.Diagonal((wide, wide, 1, 1)) @ spin
        bpy.context.collection.objects.link(item); items.append(item)
    bpy.context.view_layer.update()
    points = [turn.transposed() @ (item.matrix_world @ v.co) for item in items for v in mesh.vertices]
    low = [min(p[i] for p in points) for i in (0, 1)]; high = [max(p[i] for p in points) for i in (0, 1)]
    cam.location = turn @ Vector(((low[0] + high[0]) / 2, (low[1] + high[1]) / 2, 0)) + back * 10
    cam.data.ortho_scale = max(high[0] - low[0], high[1] - low[1]) * BIG / (BIG - 2 * LINE - 26)
    full = np.zeros((BIG, BIG, 4))
    for item in items:
        for other in items: other.hide_render = other is not item
        over = drawing()
        full = over + full * (1 - over[..., 3:])
    small = full.reshape(SIZE, 2, SIZE, 2, 4).mean((1, 3))
    small[..., :3] /= np.maximum(small[..., 3:], 1e-4)
    data = (small.clip(0, 1) * 255).round().astype("uint8")
    png(os.path.join(out, "icon_" + name + ".png"), SIZE, b"".join(b"\0" + row.tobytes() for row in data), alpha=True)
    print("WIDE", name, round(float((data[..., 3] > 127).any(0).mean()) * 40, 1))
    for item in items: bpy.data.objects.remove(item)
os.remove(path)
