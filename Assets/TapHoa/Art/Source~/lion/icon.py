"""The icon of the lion head with the ink line of the interface, from the full model.
Run: blender -b full.blend -P icon.py -- OUT   (after light.py)"""
import bpy, math, os, sys
import numpy as np
from mathutils import Vector
out = sys.argv[sys.argv.index("--") + 1]; s = bpy.context.scene; BIG, SIZE, LINE = 512, 256, 15; ink = np.array([74, 48, 36]) / 255
s.render.engine = "BLENDER_EEVEE"; s.render.film_transparent = True; s.render.resolution_x = s.render.resolution_y = BIG; s.view_settings.view_transform = "Standard"; s.eevee.taa_render_samples = 32
w = s.world or bpy.data.worlds.new("w"); s.world = w; b = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); b.inputs[0].default_value = (1, .97, .93, 1); b.inputs[1].default_value = .62
l = bpy.data.lights.new("sun", "SUN"); l.energy = 2.5; l.color = (1, .95, .88); l.angle = .2; o = bpy.data.objects.new("sun", l); o.rotation_euler = Vector((.5, .75, -.7)).to_track_quat("-Z", "Y").to_euler(); s.collection.objects.link(o)
c = bpy.data.cameras.new("cam"); c.type = "ORTHO"; cam = bpy.data.objects.new("cam", c); s.collection.objects.link(cam); s.camera = cam
model = [o for o in bpy.data.objects if o.type == "MESH"]


def shot(yaw, up, wide, path):
    away = Vector((math.sin(yaw), -math.cos(yaw), up)).normalized(); cam.rotation_euler = (-away).to_track_quat("-Z", "Y").to_euler(); cam.location = Vector((0, -.04, .47)) + away * 5; c.ortho_scale = wide; s.render.filepath = path; bpy.ops.render.render(write_still=True)
    i = bpy.data.images.load(path, check_existing=False); x = np.empty(BIG * BIG * 4, np.float32); i.pixels.foreach_get(x); return x.reshape(BIG, BIG, 4)


p = shot(-.42, .42, 1.22, out + "/raw.png"); solid = p[..., 3]; grown = solid.copy()
for dy in range(-LINE, LINE + 1):
    for dx in range(-LINE, LINE + 1):
        if dx * dx + dy * dy <= LINE * LINE: grown = np.maximum(grown, np.roll(solid, (dy, dx), (0, 1)))
q = np.concatenate([(p[..., :3] * solid[..., None] + ink * (1 - solid[..., None])) * grown[..., None], grown[..., None]], 2).reshape(SIZE, 2, SIZE, 2, 4).mean((1, 3)); q[..., :3] /= np.maximum(q[..., 3:], 1e-4)
i = bpy.data.images.new("icon", SIZE, SIZE, alpha=True); i.alpha_mode = "STRAIGHT"; i.pixels.foreach_set(q.astype(np.float32).ravel()); i.filepath_raw = out + "/icon_decor_lion_head.png"; i.file_format = "PNG"; i.save()
os.remove(out + "/raw.png")
