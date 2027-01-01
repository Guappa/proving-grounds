"""Paints TheatreTrim.png (strips that repeat sideways, placed by TheatreTrim.json), TheatreCarpet.png and TheatreMat.png: python tools/theatre_textures.py"""
import json

import numpy as np
from PIL import Image

from hall_textures import TEXTURES, repeating_noise, surface

# Two metres of loop pile, a loop every 8 mm.
CARPET_SIZE, LOOP = 2048, 8
# A quarter of a question mat from its middle outward: the mesh mirrors it.
MAT_SIZE, MAT_HALF, MAT_CORNER, YARN = 1024, 0.8, 0.09, 8
MAT_BORDER, MAT_RING, MAT_RING_WIDE = 0.055, 0.36, 0.03

OAK = (218, 185, 152)
OAK_SHADE = (72, 50, 32)
WALNUT = (84, 58, 42)
PLASTER = (234, 226, 213)
CEILING = (182, 162, 138)
SAGE = (118, 141, 114)
SOFT_BLACK = (52, 48, 45)
CARPET = (128, 117, 106)
MAT = (106, 114, 100)
MAT_BINDING = (62, 67, 58)
MAT_LIGHT = (168, 170, 152)


def grain(width, height, colour, seed, contrast, upright):
    """Long soft streaks along the wood, finer ones over them."""
    random = np.random.default_rng(seed)
    long_side, short_side = (height, width) if upright else (width, height)
    picture = np.zeros((short_side, long_side), dtype="float32")
    for cell, share in ((48, 0.9), (14, 0.7), (4, 0.6)):
        streaks = repeating_noise(long_side // 8, short_side, cell, random, True)
        picture += np.repeat(streaks, 8, axis=1)[:, :long_side] * share
    shade = picture.T if upright else picture
    return np.array(colour, dtype="float32") + shade[..., None] * contrast * np.array((1.0, 0.9, 0.75))


def slats(width, height, metre):
    picture = grain(width, height, OAK, 21, 34, True)
    step = width // 32
    gap = round(step * 0.36)
    random = np.random.default_rng(22)
    for slat in range(32):
        left = slat * step
        picture[:, left:left + step - gap] += random.uniform(-9, 9)
        picture[:, left:left + 2] += 14
        picture[:, left + step - gap - 3:left + step - gap] -= 26
        depth = np.linspace(0.75, 1.25, gap)[None, :, None]
        picture[:, left + step - gap:left + step] = np.array(OAK_SHADE, dtype="float32") * depth
    picture[:3] = picture[-3:] = OAK_SHADE
    return picture


def panel(colour, seed, contrast, joints):
    def paint(width, height, metre):
        picture = grain(width, height, colour, seed, contrast, True)
        step = width // joints
        random = np.random.default_rng(seed + 1)
        for board in range(joints):
            picture[:, board * step:(board + 1) * step] += random.uniform(-7, 7)
            picture[:, board * step:board * step + 3] *= 0.55
        return picture
    return paint


def along(colour, seed, contrast):
    return lambda width, height, metre: grain(width, height, colour, seed, contrast, False)


def cloth(width, height, metre):
    picture = surface(width, height, SAGE, 31, 14, 8)
    rows, columns = np.mgrid[0:height, 0:width]
    return picture + (((rows // 2 + columns // 2) % 2) * 9.0 - 4.5)[..., None]


def plain(colour, seed):
    return lambda width, height, metre: surface(width, height, colour, seed, 2, 3)


PAINTERS = {
    "slats": slats, "oakPanel": panel(OAK, 23, 30, 4), "walnutPanel": panel(WALNUT, 25, 26, 4), "oak": along(OAK, 27, 30), "walnut": along(WALNUT, 28, 22),
    "plaster": plain(PLASTER, 29), "ceiling": plain(CEILING, 30), "sage": cloth, "black": plain(SOFT_BLACK, 32),
}


def trim():
    layout = json.loads((TEXTURES / "TheatreTrim.json").read_text(encoding="utf-8"))
    size, padding = layout["size"], layout["padding"]
    sheet = np.zeros((size, size, 3), dtype="float32")
    for strip in layout["strips"]:
        inner = PAINTERS[strip["name"]](size, strip["height"] - 2 * padding, size / layout["metres"])
        sheet[strip["y"]:strip["y"] + strip["height"]] = np.pad(inner, ((padding, padding), (0, 0), (0, 0)), mode="edge")
    Image.fromarray(np.clip(sheet, 0, 255).astype("uint8")).save(TEXTURES / "TheatreTrim.png", optimize=True)


def carpet():
    random = np.random.default_rng(33)
    count = CARPET_SIZE // LOOP
    rows, columns = np.mgrid[0:CARPET_SIZE, 0:CARPET_SIZE]
    row = rows // LOOP
    shifted = (columns + (row % 2) * (LOOP // 2)) % CARPET_SIZE
    column = shifted // LOOP
    across, down = (shifted % LOOP + 0.5) / LOOP - 0.5, (rows % LOOP + 0.5) / LOOP - 0.5
    dome = 1 - 3.2 * (across ** 2 * 1.3 + down ** 2)
    yarn = random.choice([-17.0, -5.0, 6.0, 16.0], (count, count), p=[0.22, 0.3, 0.3, 0.18]) + random.uniform(-4, 4, (count, count))
    shade = yarn[row, column] + (dome - dome.mean()) * 52 + repeating_noise(CARPET_SIZE, CARPET_SIZE, 256, random, True) * 5
    picture = np.array(CARPET, dtype="float32") + (shade - shade.mean())[..., None] * np.array((1.0, 0.97, 0.92))
    Image.fromarray(np.clip(picture, 0, 255).astype("uint8")).save(TEXTURES / "TheatreCarpet.png", optimize=True)


def mat():
    """Plain weave with a pale ring to stand in and a stitched binding round the edge."""
    random = np.random.default_rng(34)
    count = MAT_SIZE // YARN
    rows, columns = np.mgrid[0:MAT_SIZE, 0:MAT_SIZE]
    row, column = rows // YARN, columns // YARN
    across, down = (columns % YARN + 0.5) / YARN - 0.5, (rows % YARN + 0.5) / YARN - 0.5
    over = (row + column) % 2 == 0
    # The yarn on top bulges along its own length and dips at both sides.
    bulge = np.where(over, 1 - 3.6 * down ** 2 - 1.2 * across ** 2, 0.8 - 3.6 * across ** 2 - 1.2 * down ** 2)
    yarn = np.where(over, random.uniform(-8, 8, count)[row], random.uniform(-8, 8, count)[column])
    shade = (bulge - bulge.mean()) * 46 + yarn
    out, up = (columns + 0.5) / MAT_SIZE * MAT_HALF, (MAT_SIZE - rows - 0.5) / MAT_SIZE * MAT_HALF
    beyond = np.stack([out, up]) - (MAT_HALF - MAT_CORNER)
    inside = MAT_CORNER - np.hypot(*np.maximum(beyond, 0)) - np.minimum(beyond.max(axis=0), 0)
    ring = np.abs(np.hypot(out, up) - MAT_RING) < MAT_RING_WIDE / 2
    colour = np.where(ring[..., None], MAT_LIGHT, MAT).astype("float32")
    bound = inside < MAT_BORDER
    colour[bound] = MAT_BINDING
    shade = np.where(bound, shade * 0.45, shade)
    # Two rows of stitches hold the binding, and its inner edge throws a thin shade on the weave.
    along = np.where(out > up, up, out)
    for seam in (0.008, 0.046):
        stitch = (np.abs(inside - seam) < 0.0016) & (along % 0.012 < 0.008)
        colour[stitch] = np.array(MAT_BINDING) + 46
    shade -= np.where(~bound, np.clip(1 - (inside - MAT_BORDER) / 0.006, 0, 1) * 26, 0)
    Image.fromarray(np.clip(colour + shade[..., None], 0, 255).astype("uint8")).save(TEXTURES / "TheatreMat.png", optimize=True)


if __name__ == "__main__":
    trim()
    carpet()
    mat()
