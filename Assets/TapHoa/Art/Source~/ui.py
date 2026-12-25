"""Pictures of the interface: cards, pills, buttons and the coin, in the warm brown line of the concept.
Run: blender -b --factory-startup -P ui.py -- OLD_FOLDER OUT
OLD_FOLDER has UI/ and Rings/ as they were at commit c7fa43e, with the cold ink line."""
import os, sys
import bpy
import numpy as np
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clay_kit import png

old, out = sys.argv[-2:]
os.makedirs(out, exist_ok=True)
LINE = (0x4A, 0x30, 0x24)
INK = (0x2E, 0x2A, 0x36)


def rgb(c): return np.array(c, dtype=float) / 255


def inside(size, radius, inset=0.):
    """How much of each pixel is in a square with round corners."""
    half = size / 2
    p = np.abs(np.arange(size) + .5 - half)
    x, y = np.meshgrid(p, p)
    r = max(radius - inset, 0)
    qx, qy = x - (half - inset - r), y - (half - inset - r)
    d = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r
    return np.clip(.5 - d, 0, 1)


def write(name, colour, alpha):
    data = np.concatenate([colour, alpha[..., None]], 2)
    data = (data.clip(0, 1) * 255).round().astype("uint8")
    png(os.path.join(out, name + ".png"), len(data), b"".join(b"\0" + r.tobytes() for r in data), alpha=True)


def plate(name, size, radius, line, fill, edge=LINE, low=None, low_height=0, margin=0):
    """A flat plate with a line around it. `low` is a darker lip along the bottom, which makes a button look thick."""
    outer, inner = inside(size, radius, margin), inside(size, radius, margin + line)
    body = np.ones((size, size, 3)) * rgb(fill)
    if low:
        lip = 1 - np.roll(inner, -low_height, 0)
        lip[-low_height:] = 1
        body = body * (1 - lip[..., None]) + rgb(low) * lip[..., None]
    colour = body * inner[..., None] + rgb(edge) * (1 - inner[..., None])
    if margin:  # The free edge holds a soft shadow under the button.
        shadow = np.roll(outer, 10, 0) * .3
        write(name, colour, outer + shadow * (1 - outer))
    else:
        write(name, colour, outer)


WHITE, CREAM = (255, 255, 255), (0xFF, 0xF4, 0xE0)
plate("ui_card", 160, 56, 10, WHITE)
plate("ui_cell", 160, 56, 7, (0xFF, 0xF6, 0xE6), (0xD9, 0xB4, 0x84))
plate("ui_price", 88, 44, 6, (0xFF, 0xFB, 0xF2), (0xD9, 0xB4, 0x84))
plate("ui_pill", 176, 88, 11, WHITE)
plate("ui_badge", 88, 44, 9, WHITE)
plate("ui_dot", 88, 44, 9, (0xF2, 0x8C, 0x38))
plate("ui_bar", 32, 16, 5, WHITE)
plate("ui_round_cream", 288, 144, 12, CREAM, low=(0xEC, 0xCF, 0xA2), low_height=14, margin=16)
plate("ui_round_green", 288, 144, 12, (0x7F, 0xC7, 0x6B), low=(0x58, 0xA0, 0x4C), low_height=14, margin=16)

# What a guest says. The tail covers a piece of the lower line of the bubble.
plate("ui_bubble", 128, 48, 7, CREAM)
t = 64
ty, tx = np.mgrid[0:t, 0:t] + .5
def wedge(half, tip): return np.clip((tip - ty) * half / tip - np.abs(tx - t / 2) + .5, 0, 1)
fill, whole = wedge(24, 50), wedge(31, 62)
tail = np.ones((t, t, 3)) * rgb(CREAM) * fill[..., None] + rgb(LINE) * (1 - fill[..., None])
write("ui_bubble_tail", tail, whole)

# The coin: a rim, a face that is sunk in it, and a hole of light.
big = 512
rim, face, sunk = (inside(big, 256, i) for i in (28, 74, 88))
y, x = np.mgrid[0:big, 0:big] / big - .5
c = np.ones((big, big, 3)) * rgb((0xFF, 0xC9, 0x3C)) - (y * .28)[..., None]
c = c * (1 - face[..., None]) + rgb((0xD9, 0x8A, 0x1E)) * face[..., None]
c = c * (1 - sunk[..., None]) + (rgb((0xFF, 0xB5, 0x2B)) - (y * .2)[..., None]) * sunk[..., None]
bar = np.clip((.045 - np.hypot(x, np.maximum(np.abs(y) - .1, 0))) * big, 0, 1)
c = c * (1 - bar[..., None]) + rgb((0xFF, 0xE9, 0xA6)) * bar[..., None]
shine = np.clip((.018 - np.abs(np.hypot(x, y) - .4)) * big, 0, 1) * np.clip((-(x + y) - .42) * 12, 0, 1)
c = c + shine[..., None] * .5
edge = inside(big, 256, 28)
outer = inside(big, 256, 2)
c = c * edge[..., None] + rgb(LINE) * (1 - edge[..., None])
small = lambda a: a.reshape(128, 4, 128, 4, -1).mean((1, 3))
write("icon_coin", small(c), small(outer)[..., 0])

# The buttons of the photos. Four samples to a pixel, like the coin.
gy, gx = (np.mgrid[0:big, 0:big] + .5) / 4
def stroke(ax, ay, bx, by, half):
    t = np.clip(((gx - ax) * (bx - ax) + (gy - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2), 0, 1)
    return np.hypot(gx - ax - t * (bx - ax), gy - ay - t * (by - ay)) <= half
def dot(x, y, r): return np.hypot(gx - x, gy - y) <= r
def ink(name, shape): write(name, np.ones((128, 128, 3)) * rgb(LINE), small(shape.astype(float))[..., 0])
ink("icon_older", stroke(78, 28, 44, 64, 11) | stroke(44, 64, 78, 100, 11))
ink("icon_newer", stroke(50, 28, 84, 64, 11) | stroke(84, 64, 50, 100, 11))
ink("icon_share", stroke(36, 64, 88, 34, 6) | stroke(36, 64, 88, 94, 6) | dot(34, 64, 17) | dot(90, 32, 17) | dot(90, 96, 17))

# The settings.
angle, far = np.arctan2(gy - 64, gx - 64), np.hypot(gx - 64, gy - 64)
teeth = far <= 39 + 13 * (np.cos(angle * 8) > .1)
ink("icon_gear", teeth & (far > 17))
arcs = np.zeros_like(teeth)
for r in (34, 53): arcs |= (np.abs(far - r) <= 5) & (np.abs(np.sin(angle)) < .72)
ink("icon_motion", arcs | dot(64, 64, 15))

# The stick: a palm-leaf hat seen from above, on a plate that points four ways. 256 pixels, four samples to a pixel.
wide = 1024
wy, wx = (np.mgrid[0:wide, 0:wide] + .5) / 4 - 128
away, turn = np.hypot(wx, wy), np.arctan2(wy, wx)
fine = lambda a: a.reshape(256, 4, 256, 4, -1).mean((1, 3))
def soft(edge): return np.clip(edge * 4 + .5, 0, 1)
STRAW, STRAW_DARK, STRAW_LIGHT = rgb((0xF0, 0xCF, 0x8A)), rgb((0xC9, 0x9A, 0x55)), rgb((0xFF, 0xEB, 0xBE))
hat = soft(110 - away)
c = np.ones((wide, wide, 3)) * STRAW
# The light comes from the upper left, as on every button; the leaves run from the tip to the edge.
lit = -(wx + wy) / np.maximum(away, 1) / 1.4142
c = c + (STRAW_LIGHT - STRAW) * np.clip(lit, 0, 1)[..., None] * .8 + (STRAW_DARK - STRAW) * np.clip(-lit, 0, 1)[..., None] * .55
leaves = np.clip(np.cos(turn * 36) - .72, 0, 1) * soft(away - 14)
c = c + (STRAW_DARK - c) * leaves[..., None] * .8
for r in (28, 48, 68, 87): c = c + (STRAW_DARK - c) * soft(1.7 - np.abs(away - r))[..., None] * .75
c = c + (rgb(LINE) - c) * soft(away - 101)[..., None]
c = c + (STRAW_LIGHT - c) * soft(7 - np.hypot(wx + 1, wy + 1))[..., None]
fallen = soft(110 - np.hypot(wx - 7, wy - 11)) * .32
write("joystick_knob", fine(c * hat[..., None] + rgb(LINE) * (1 - hat[..., None])), fine(hat + fallen * (1 - hat))[..., 0])

rim = soft(4 - np.abs(away - 121))
points = np.zeros((wide, wide))
for u, v in ((wx, wy), (-wx, wy), (wy, wx), (-wy, wx)):  # A small arrow head at each side, tip outwards.
    points = np.maximum(points, soft(np.minimum(u - 98, (112 - u) * 1.1 - np.abs(v))))
mark = np.maximum(rim, points)
body = soft(125 - away)
c = np.ones((wide, wide, 3)) * rgb(CREAM) * (1 - mark[..., None]) + rgb(LINE) * mark[..., None]
write("joystick_base", fine(c), fine(body * (.42 + .43 * mark))[..., 0])

# The cells under a dragged piece, for the folder Greybox. The game paints them green or red, so grey is a darker green
# or red. The strokes tell "not here" without the colour.
fx, fy = (np.mgrid[0:512, 0:512][::-1] + .5) / 8
rim = np.clip((4.5 - np.minimum(np.minimum(fx, 64 - fx), np.minimum(fy, 64 - fy))) * 8, 0, 1)
stroke_at = np.clip((3.2 - np.abs((fx + fy) % 16 - 8)) * 5.6, 0, 1)
for name, dark in (("cell_plain", rim * .5), ("cell_striped", np.maximum(rim, stroke_at) * .72)):
    shade = (1 - dark).reshape(64, 8, 64, 8).mean((1, 3))
    write(name, np.repeat(shade[..., None], 3, 2), np.ones((64, 64)))

# A switch is 52 dp wide in a square picture. The tick tells on from off without the colour.
def switch(name, fill, knob, tick):
    pill = stroke(36, 64, 92, 64, 34), stroke(36, 64, 92, 64, 28)
    ball = dot(knob, 64, 25), dot(knob, 64, 19)
    c = np.ones((big, big, 3)) * rgb(LINE)
    for shape, paint in ((pill[1], fill), (ball[0], LINE), (ball[1], CREAM)): c[shape] = rgb(paint)
    if tick: c[stroke(knob - 9, 65, knob - 2, 72, 3.2) | stroke(knob - 2, 72, knob + 10, 56, 3.2)] = rgb((0x3E, 0x7F, 0x36))
    write(name, small(c), small(pill[0].astype(float))[..., 0])
switch("ui_switch_on", (0x7F, 0xC7, 0x6B), 89, True)
switch("ui_switch_off", (0xB8, 0xAE, 0xA4), 39, False)

# The light behind a toy from the gift machine. White, so the game gives it the colour of the rarity.
beam = np.clip(np.cos(turn * 14) * 3 + .5, 0, 1) * np.clip((126 - away) / 80, 0, 1) * .8
glow = np.maximum(beam, np.clip((104 - away) / 60, 0, 1) * .9)
write("ui_rays", np.ones((256, 256, 3)), fine(glow)[..., 0])

# The other small pictures keep their shape. Only their line turns from cold ink to warm brown.
for folder, names in ((old + "/UI", ["icon_" + n for n in ("bike box cart cells_four cells_one cells_two close guide_arrow lock music new_dot "
        "no_shelf off rotate sound stow tick tray_full").split()]), (old + "/Rings", None)):
    for name in names or [f[:-4] for f in os.listdir(folder) if f.endswith(".png")]:
        image = bpy.data.images.load(os.path.join(folder, name + ".png"))
        w, h = image.size
        if w != h: print("SKIP", name, w, h); continue
        px = np.empty(w * h * 4, dtype=np.float32); image.pixels.foreach_get(px)
        px = px.reshape(h, w, 4)[::-1].astype(float)
        grey = px[..., :3].max(2) - px[..., :3].min(2) < .12
        t = np.clip((.6 - px[..., :3].max(2)) / (.6 - .22), 0, 1) * np.where(grey, 1, .6)
        write(name, px[..., :3] + (rgb(LINE) - rgb(INK)) * t[..., None], px[..., 3])
