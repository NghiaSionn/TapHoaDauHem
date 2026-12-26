"""Pictures over the heads of guests: an icon in a cream bubble. design/gdd/shop-stars.md
blender -b -P bubbles.py -- OUT icon.png name icon.png name ..."""
import os
import sys

import bpy
import numpy as np

SIZE = 160
EDGE, FACE = np.array((74, 48, 36)) / 255, np.array((255, 246, 226)) / 255


def load(path):
    image = bpy.data.images.load(path); image.colorspace_settings.name = "Non-Color"
    w, h = image.size; a = np.empty(w * h * 4, dtype=np.float32); image.pixels.foreach_get(a)
    return a.reshape(h, w, 4).astype(float)


def bubble():
    """Row 0 is at the bottom, as Blender has it."""
    n = SIZE * 3; a = (np.arange(n) + .5) / 3; x, y = np.meshgrid(a, a)
    def inside(grow):
        round_part = np.hypot(x - 80, y - 90) < 62 + grow
        tail = (y > 6 - grow * 1.6) & (y < 40) & (abs(x - 80) < (y - 6 + grow * 1.6) * .55)
        return round_part | tail
    out, face = inside(6), inside(0)
    colour = np.where(face[..., None], FACE, EDGE)
    whole = np.concatenate([colour * out[..., None], out[..., None]], 2)
    return whole.reshape(SIZE, 3, SIZE, 3, 4).mean((1, 3))


def shrink(a, size):
    """A box filter: the icons are at least as large as this."""
    h, w = a.shape[:2]; a = a.copy(); a[..., :3] *= a[..., 3:]
    big = a[((np.arange(size * 4) + .5) * h / (size * 4)).astype(int)][:, ((np.arange(size * 4) + .5) * w / (size * 4)).astype(int)]
    return big.reshape(size, 4, size, 4, 4).mean((1, 3))


def main():
    args = sys.argv[sys.argv.index("--") + 1:]; out = args[0]
    for path, name in zip(args[1::2], args[2::2]):
        picture = bubble(); icon = shrink(load(path), 96); top, left = 90 - 48, 80 - 48
        part = picture[top:top + 96, left:left + 96]; picture[top:top + 96, left:left + 96] = icon + part * (1 - icon[..., 3:])
        picture[..., :3] /= np.maximum(picture[..., 3:], 1e-4)
        image = bpy.data.images.new(name, SIZE, SIZE, alpha=True); image.colorspace_settings.name = "Non-Color"
        image.pixels.foreach_set(picture.clip(0, 1).astype(np.float32).ravel())
        image.filepath_raw = os.path.join(out, name + ".png"); image.file_format = "PNG"; image.save()


main()
