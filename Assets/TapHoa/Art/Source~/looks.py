"""Floors and wall paints that the player buys: design/gdd/shop-look.md. A floor is a picture that repeats every metre. A
paint is the palette with other colours for the wall. Each one also has a round picture for its button."""
import os

import numpy as np

import stickers
from clay_kit import png, write_picture

# Upper wall, its ledges, the painted lower part, the line between them.
WALLS = {
    "moss": None,
    "blue": ((222, 231, 233), (196, 208, 212), (70, 122, 164), (48, 92, 130)),
    "hoian": ((246, 210, 126), (226, 184, 98), (184, 106, 52), (146, 80, 38)),
    "pink": ((250, 226, 214), (232, 200, 188), (214, 122, 126), (176, 90, 98)),
    "jade": ((234, 242, 226), (208, 222, 200), (52, 156, 146), (34, 118, 112)),
}
NAMES = ("cream", "cream_dark", "moss", "moss_dark")


def grid(size):
    n = size * 3
    a = (np.arange(n) + .5) / n
    return np.meshgrid(a, a)


def small(base, size): return base.reshape(size, 3, size, 3, 3).mean((1, 3)).clip(0, 255)


def noise(size, cells, seed):
    """Soft spots that repeat."""
    rows = np.random.default_rng(seed).random((cells, cells))
    a = (np.arange(size) + .5) / size * cells - .5
    i = np.floor(a).astype(int); f = a - i; f = f * f * (3 - 2 * f)
    def across(r): return rows[r % cells][:, i % cells] * (1 - f) + rows[r % cells][:, (i + 1) % cells] * f
    return across(i) * (1 - f)[:, None] + across(i + 1) * f[:, None]


def blue_tiles(size):
    """Encaustic cement tiles again, with a pointed star and a ring in the blue of the old houses in Hue."""
    x, y = grid(size); x, y = x * 2, y * 2
    u, v = x % 1 - .5, y % 1 - .5
    base = np.broadcast_to(np.array((224, 226, 216.)), u.shape + (3,)).copy()
    r = np.hypot(u, v); t = np.arctan2(v, u); cu, cv = .5 - abs(u), .5 - abs(v); c = np.hypot(cu, cv); ct = np.arctan2(cv, cu)
    def lay(mask, colour, k=1.0): base[mask] = base[mask] * (1 - k) + np.array(colour, float) * k
    lay((abs(u) + abs(v)) > .5, (120, 158, 184))
    lay(abs(abs(u) + abs(v) - .5) < .022, (58, 96, 136))
    lay(r < .16 + .13 * abs(np.cos(2 * t)) ** 1.6, (62, 106, 152))
    lay(r < .13, (224, 226, 216)); lay(r < .07, (206, 150, 72))
    lay(c < .1 + .12 * abs(np.cos(2 * ct)), (232, 230, 218)); lay(c < .07, (62, 106, 152))
    base = base * .72 + np.array((196, 200, 196.)) * .28
    lay(np.minimum(cu, cv) < .009, (92, 104, 116), .45)
    return small(base, size)


def clay_tiles(size):
    """Red clay tiles, three for a metre, each a little different, with pale mortar."""
    x, y = grid(size); x, y = x * 3, y * 3
    i, j = np.floor(x).astype(int), np.floor(y).astype(int)
    tone = np.random.default_rng(4).random((3, 3))[j, i][..., None]
    base = np.array((188, 100, 68.)) * (1 - tone) + np.array((210, 126, 86.)) * tone
    base = base + (noise(x.shape[0], 14, 2)[..., None] - .5) * 18
    e = np.minimum(np.minimum(x % 1, 1 - x % 1), np.minimum(y % 1, 1 - y % 1))[..., None]
    base = np.where(e < .09, base * .95, base)
    return small(np.where(e < .026, np.array((206, 176, 146.)), base), size)


def terrazzo(size):
    """Ground stone: small chips of marble in pale cement, with a brass strip each metre."""
    x, y = grid(size); rng = np.random.default_rng(11); n = x.shape[0]
    base = np.broadcast_to(np.array((214, 208, 194.)), x.shape + (3,)).copy() + (noise(n, 9, 5)[..., None] - .5) * 8
    chips = ((176, 160, 142), (238, 234, 224), (150, 142, 132), (196, 142, 110), (128, 146, 138))
    for k in range(430):
        cx, cy, a, long, wide = rng.random(), rng.random(), rng.random() * 3.14, .008 + .016 * rng.random(), .006 + .008 * rng.random()
        for ox in (-1, 0, 1):
            for oy in (-1, 0, 1):
                px, py = cx + ox, cy + oy
                if not (-.04 < px < 1.04 and -.04 < py < 1.04): continue
                x0, x1, y0, y1 = [int(np.clip(q, 0, 1) * n) for q in (px - .04, px + .04, py - .04, py + .04)]
                dx, dy = x[y0:y1, x0:x1] - px, y[y0:y1, x0:x1] - py
                p, q = dx * np.cos(a) + dy * np.sin(a), dy * np.cos(a) - dx * np.sin(a)
                base[y0:y1, x0:x1][abs(p) / long + (abs(q) / wide) ** 1.5 < 1] = chips[k % 5]
    e = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y))[..., None]
    return small(np.where(e < .008, np.array((186, 152, 92.)), base), size)


def wood(size):
    """Boards of old wood along the shop, five for a metre."""
    x, y = grid(size); n = x.shape[0]; b = np.floor(y * 5).astype(int); rng = np.random.default_rng(8)
    tone, start = rng.random(5)[b], np.array((.1, .62, .34, .85, .48))[b]
    base = np.array((168, 116, 74.)) * (1 - tone[..., None]) + np.array((194, 142, 94.)) * tone[..., None]
    wave = noise(n, 6, 3) * .5
    grain = np.sin(2 * np.pi * (y * 5 % 1 * 5 + wave * 3 + np.sin(2 * np.pi * (x + start)) * .35 + b * .3))
    base = base * (1 + .05 * grain[..., None])
    side, end = y * 5 % 1, abs((x - start + .5) % 1 - .5)
    gap = (np.minimum(side, 1 - side) < .03) | (end < .004)
    return small(np.where(gap[..., None], base * .62, base), size)


FLOORS = {"blue": blue_tiles, "clay": clay_tiles, "stone": terrazzo, "wood": wood}


def button(path, picture):
    """A round picture with the dark edge of the other icons."""
    size = 128; a = (np.arange(size * 3) + .5) / 3 - 64; x, y = np.meshgrid(a, a); r = np.hypot(x, y)
    i = (np.arange(size * 3) / (size * 3) * len(picture)).astype(int); big = picture[i][:, i] / 255
    colour = np.where((r < 53)[..., None], big, np.array((74, 48, 36)) / 255); alpha = (r < 60).astype(float)[..., None]
    out = np.concatenate([colour * alpha, alpha], 2).reshape(size, 3, size, 3, 4).mean((1, 3))
    out[..., :3] /= np.maximum(out[..., 3:], 1e-4)
    write_picture(path, out)


def write(out, first_floor):
    """first_floor: the picture of the floor that every shop has, numbers from 0 to 255."""
    def save(name, picture): png(os.path.join(out, name), len(picture), b"".join(b"\0" + row.tobytes() for row in picture.round().astype("uint8")))
    button(os.path.join(out, "icon_floor_red.png"), first_floor[:256, :256])
    for name, make in FLOORS.items():
        picture = make(512); save("clay_floor_%s.png" % name, picture)
        button(os.path.join(out, "icon_floor_%s.png" % name), picture[:320, :320])
    for name, colours in WALLS.items():
        if colours: stickers.write(os.path.join(out, "clay_palette_wall_%s.png" % name), {n: "%02X%02X%02X" % c for n, c in zip(NAMES, colours)})
        up, _, low, line = colours or ((235, 221, 190), None, (111, 154, 128), (85, 122, 100))
        show = np.empty((128, 128, 3)); show[:66] = up; show[66:72] = line; show[72:] = low
        button(os.path.join(out, "icon_wall_%s.png" % name), show)
