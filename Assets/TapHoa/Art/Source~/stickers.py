"""The picture of the world, clay_palette.png: the colours in its upper left quarter and small painted pictures in the rest
(labels, posters, screens). The pictures come from stickers/*.png; PLACES says where each one goes."""
import os
import numpy as np
import clay_kit

HERE = os.path.dirname(os.path.abspath(__file__))
# name: (left, top, width, height) in pixels. The upper left 512 x 512 belong to the colours.
PLACES = {
    "noodle": (4, 520, 150, 180), "snack": (162, 520, 150, 180), "soda": (320, 520, 164, 180), "fish_sauce": (492, 520, 160, 180),
    "detergent": (660, 520, 160, 180), "tea": (828, 520, 160, 180), "notebook": (4, 712, 134, 148), "flowers": (146, 712, 148, 148),
    "peanut": (302, 712, 134, 148), "mooncake": (444, 712, 148, 148), "radio": (600, 712, 232, 148),
    "hen": (520, 4, 150, 166), "calendar": (678, 4, 122, 166), "altar": (808, 4, 150, 166),
    "toys": (520, 182, 150, 170), "fish_tank": (678, 182, 166, 170), "computer": (852, 182, 168, 150),
    "check": (840, 712, 176, 148), "sweets": (4, 868, 168, 152), "cupboard": (180, 868, 150, 152), "speaker": (338, 868, 138, 152),
    "keys": (484, 868, 180, 118), "map": (672, 868, 200, 152), "squid": (880, 868, 140, 152)}
MARGIN = 4  # A picture goes on for a little outside its place, so smaller copies stay clean.


def load(path):
    """Rows from the top, 0 to 1, red green blue."""
    import bpy
    image = bpy.data.images.load(path, check_existing=False)
    w, h = image.size
    data = np.empty(w * h * 4, np.float32); image.pixels.foreach_get(data); bpy.data.images.remove(image)
    return data.reshape(h, w, 4)[::-1, :, :3].astype(float)


def resize(a, w, h):
    """Each new pixel is the mean of what it covers."""
    def one(a, n):
        m = a.shape[0]
        edge = np.arange(n + 1) * m / n
        total = np.concatenate([np.zeros((1,) + a.shape[1:]), np.cumsum(a, 0)])
        low = np.floor(edge).astype(int).clip(0, m); part = (edge - low)[:, None, None]
        at = total[low] + part * (total[np.minimum(low + 1, m)] - total[low])
        return (at[1:] - at[:-1]) * n / m
    return one(one(a, h).swapaxes(0, 1), w).swapaxes(0, 1)


def write(path, changed=None):
    size = clay_kit.ATLAS
    out = np.ones((size, size, 4)); out[..., :3] = .5
    out[:size // 2, :size // 2] = clay_kit.palette(32, changed)
    for name, (x, y, w, h) in PLACES.items():
        a = resize(load(os.path.join(HERE, "stickers", name + ".png")), w, h).clip(0, 1)
        a = np.pad(a, ((MARGIN, MARGIN), (MARGIN, MARGIN), (0, 0)), "edge")
        x0, y0 = max(0, x - MARGIN), max(0, y - MARGIN)
        x1, y1 = min(size, x + w + MARGIN), min(size, y + h + MARGIN)
        out[y0:y1, x0:x1, :3] = a[y0 - y + MARGIN:y1 - y + MARGIN, x0 - x + MARGIN:x1 - x + MARGIN]
    clay_kit.write_picture(path, out)


for name, (x, y, w, h) in PLACES.items(): clay_kit.PICTURES[name] = (x, y, x + w, y + h)
