"""Paints the landscape test's soil, scree, leaf and far-ground textures: python tools/landscape/ground_textures.py

Needs numpy, scipy and Pillow. Soil and scree carry their height in alpha, which the ground shader blends by.
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter, map_coordinates

from bark_colour import bark_colour

ROOT = Path(__file__).resolve().parents[2]
TEXTURES = ROOT / "Assets/TestField/Landscape/Textures"
SKY = ROOT / "Assets/TestField/Textures/FacilitySky.jpg"
SIZE = 1024
SOIL_METRES, SCREE_METRES, FAR_METRES = 2.5, 3.0, 1400.0
# The average of Grass.png, so the far ground starts in the colour the near ground ends in.
NEAR_GRASS = (100.0, 111.0, 54.0)
# Must match LEAF_FOOT and BARK_TOP in trees.py.
LEAF_FOOT, BARK_TOP = 0.375, 0.34


def smooth(low, high, value):
    share = np.clip((value - low) / (high - low), 0, 1)
    return share * share * (3 - 2 * share)


def noise(seed, slope, shape=(SIZE, SIZE), lowest=1, highest=None):
    """Repeating noise from 0 to 1; a steeper slope makes it smoother."""
    random = np.random.default_rng(seed)
    across, down = np.meshgrid(np.fft.fftfreq(shape[1]) * shape[1], np.fft.fftfreq(shape[0]) * shape[0])
    frequency = np.hypot(across, down)
    strength = np.where(frequency >= lowest, 1 / np.maximum(frequency, 1) ** slope, 0)
    if highest:
        strength = np.where(frequency <= highest, strength, 0)
    field = np.fft.ifft2(np.fft.fft2(random.standard_normal(shape)) * strength).real
    low, high = np.percentile(field, [0.5, 99.5])
    return np.clip((field - low) / (high - low), 0, 1)


def shade(height, metres, relief):
    """Soft daylight on a height map: hollows go dark, slopes toward the light brighten a little."""
    metric = height * relief
    texel = metres / SIZE
    hollow = sum(np.clip((gaussian_filter(metric, reach, mode="wrap") - metric) / (reach * texel), 0, 1.2) for reach in (2, 5, 12))
    down, across = np.gradient(np.pad(metric, 1, mode="wrap"), texel)
    slope = (across - down)[1:-1, 1:-1]
    return np.clip(1.06 - 0.42 * hollow, 0.25, 1.1) * np.clip(1 + 0.16 * slope, 0.72, 1.25)


def even(values):
    return (values - values.mean()) / values.std()


def mix(first, second, share):
    share = share[..., None]
    return np.asarray(first, dtype=float) * (1 - share) + np.asarray(second, dtype=float) * share


def save(name, colour, height=None):
    pixels = np.clip(colour, 0, 255)
    if height is not None:
        pixels = np.dstack([pixels, np.clip(height, 0, 1) * 255])
    Image.fromarray(pixels.round().astype("uint8")).save(TEXTURES / name)
    print(name, pixels.shape, "average", pixels.reshape(-1, pixels.shape[2]).mean(0).round())


def scatter_stones(height, colour, metres, radii, tones, lift, random):
    """Lays rounded, slightly uneven stones on a height map, each hiding what it covers."""
    texel = metres / SIZE
    for radius in np.sort(radii):
        middle_x, middle_y = random.random(2) * SIZE
        turn, squash = random.random() * np.pi, random.uniform(0.62, 0.95)
        reach = int(radius / texel / squash) + 3
        ys = np.arange(int(middle_y) - reach, int(middle_y) + reach + 1)
        xs = np.arange(int(middle_x) - reach, int(middle_x) + reach + 1)
        dx, dy = np.meshgrid(xs - middle_x, ys - middle_y)
        along, aside = dx * np.cos(turn) + dy * np.sin(turn), (dy * np.cos(turn) - dx * np.sin(turn)) / squash
        angle = np.arctan2(aside, along)
        edge = 1 + 0.09 * np.sin(3 * angle + turn * 5) + 0.05 * np.sin(5 * angle + turn * 9)
        away = np.hypot(along, aside) * texel / (radius * edge)
        spot = np.ix_(ys % SIZE, xs % SIZE)
        tilt = 1 + 0.25 * (along * np.cos(turn * 3) + aside * np.sin(turn * 3)) * texel / radius
        dome = height[spot].mean() + radius * lift * tilt * np.clip(1 - away ** 3.2, 0, 1) ** 0.5
        covers = (away < 1) & (dome > height[spot])
        height[spot] = np.where(covers, dome, height[spot])
        patch = colour[spot]
        patch[covers] = tones[random.integers(len(tones))] * random.uniform(0.82, 1.12)
        colour[spot] = patch


def soil():
    random = np.random.default_rng(5)
    height = 0.35 * noise(1, 1.7) + 0.12 * noise(2, 0.9, lowest=12)
    colour = mix((104, 90, 62), (130, 114, 80), noise(3, 1.5))
    colour = mix(colour, (80, 70, 48), 0.5 * noise(4, 1.1, lowest=6))
    tones = np.array([(150, 140, 126), (128, 116, 102), (166, 152, 132), (112, 104, 96), (140, 120, 98)], dtype=float)
    radii = np.clip(0.004 * (1 - random.random(2600)) ** -0.62, 0.004, 0.036)
    scatter_stones(height, colour, SOIL_METRES, radii, tones, 13.8, random)
    colour *= (0.9 + 0.2 * noise(6, 0.6, lowest=20))[..., None]
    save("Soil.png", colour * shade(height, SOIL_METRES, 0.045)[..., None], height / height.max())


def scree():
    random = np.random.default_rng(9)
    height = 0.2 * noise(21, 1.7)
    colour = mix((92, 82, 66), (112, 104, 84), noise(24, 1.5))
    tones = np.array([(148, 143, 132), (132, 127, 117), (160, 153, 140), (118, 114, 106), (146, 132, 112), (124, 126, 104)], dtype=float)
    radii = np.clip(0.013 * (1 - random.random(5200)) ** -0.55, 0.013, 0.15)
    scatter_stones(height, colour, SCREE_METRES, radii, tones, 6.0, random)
    colour *= (0.86 + 0.28 * noise(27, 0.7, lowest=16))[..., None]
    save("Scree.png", colour * shade(height, SCREE_METRES, 0.11)[..., None], height / height.max())


def rock_grain():
    """Grey detail laid over the rocks' own colours up close; its average leaves them as they are."""
    size = (512, 512)
    grain = 0.55 * (noise(41, 1.0, size, lowest=3) - 0.5) + 0.35 * (noise(42, 0.35, size, lowest=24) - 0.5)
    cracks = np.minimum(np.abs(noise(43, 1.4, size, lowest=2) - 0.5), np.abs(noise(44, 1.4, size, lowest=3) - 0.5))
    pits = smooth(0.72, 0.95, noise(45, 0.7, size, lowest=16))
    grain = grain - 0.34 * (1 - smooth(0.0, 0.022, cracks)) - 0.22 * pits
    grain = grain - grain.mean() + 0.5
    save("RockGrain.png", np.repeat(grain[..., None], 3, axis=2) * 255)


def bark_grain():
    """Fine grey flecks laid over the oaks' pages up close. It runs no way of its own: the page's pieces lie turned every way."""
    size = (256, 256)
    flecks = 0.5 * (noise(71, 0.5, size, lowest=10) - 0.5) + 0.3 * (noise(72, 0.2, size, lowest=40) - 0.5)
    lines = np.minimum(np.abs(noise(73, 1.0, size, lowest=6) - 0.5), np.abs(noise(74, 1.0, size, lowest=8) - 0.5))
    grain = flecks - 0.22 * (1 - smooth(0.0, 0.03, lines))
    grain = grain - grain.mean() + 0.5
    save("BarkGrain.png", np.repeat(grain[..., None], 3, axis=2) * 255)


def meadow():
    """Tussocks, clover and drier spots over 26 metres of grass, as light and dark round the middle grey."""
    size = (512, 512)
    tussocks = noise(61, 0.55, size, lowest=22) - 0.5
    spots = noise(62, 1.3, size, lowest=4) - 0.5
    dry = smooth(0.58, 0.8, noise(63, 1.1, size, lowest=5))
    clover = smooth(0.62, 0.76, noise(64, 1.0, size, lowest=8))
    light = 0.42 * tussocks + 0.34 * spots
    colour = np.stack([light + 0.16 * dry - 0.10 * clover, light + 0.08 * dry - 0.03 * clover, light - 0.02 * dry - 0.05 * clover], -1)
    save("Meadow.png", (colour - colour.mean((0, 1)) + 0.5) * 255)


def leaf_outline(length, width, steps=9):
    along = np.linspace(0, 1, steps)
    half = width / 2 * np.sin(np.pi * along ** 0.8) ** 0.85
    upper = np.stack([along * length, half], -1)
    return np.concatenate([upper, np.stack([along[::-1] * length, -half[::-1]], -1)])


def leaves():
    """Top: a carpet of leaves on the left, eight single leaves on the right. Foot: bark, running along the picture."""
    large = 2
    side = SIZE * large
    top = int(side * (1 - LEAF_FOOT))
    random = np.random.default_rng(8)
    sheet = Image.new("RGB", (side, side), (30, 38, 16))
    draw = ImageDraw.Draw(sheet)
    greens = np.array([(88, 101, 48), (100, 112, 55), (78, 93, 44), (114, 121, 62), (92, 104, 58)], dtype=float)

    def leaf(x, y, turn, length, light, wrap):
        tone = greens[random.integers(len(greens))] * light
        outline = leaf_outline(length, length * 0.52) @ np.array([[np.cos(turn), np.sin(turn)], [-np.sin(turn), np.cos(turn)]])
        rib = np.array([[0, 0], [length * 0.94, 0]]) @ np.array([[np.cos(turn), np.sin(turn)], [-np.sin(turn), np.cos(turn)]])
        for shift in ((0,) if not wrap else (-top, 0, top)):
            for slide in ((0,) if not wrap else (-top, 0, top)):
                place = np.array([x + slide, y + shift])
                draw.polygon([tuple(p) for p in outline[: len(outline) // 2] + place] + [tuple(p) for p in rib[::-1] + place], fill=tuple((tone * 1.08).astype(int)))
                draw.polygon([tuple(p) for p in outline[len(outline) // 2:] + place] + [tuple(p) for p in rib + place], fill=tuple((tone * 0.92).astype(int)))
                draw.line([tuple(p) for p in rib + place], fill=tuple(np.minimum(tone * 1.32, 255).astype(int)), width=2 * large)

    for layer, light in enumerate(np.linspace(0.42, 1.04, 9)):
        for _ in range(230 if layer < 8 else 130):
            leaf(random.random() * top, random.random() * top, random.random() * 2 * np.pi, random.uniform(54, 84) * large, light * random.uniform(0.9, 1.1), True)
    carpet = sheet.crop((0, 0, top, top)).resize((SIZE * 5 // 8, int(SIZE * (1 - LEAF_FOOT))), Image.LANCZOS)

    singles = Image.new("RGB", (side, side))
    draw = ImageDraw.Draw(singles)
    # A leaf fills its whole cell, so the modelled leaf's own edge is the only edge there is.
    left, cell_width, cell_height = side * 5 // 8, side * 3 // 16, top // 4
    for index in range(8):
        column, row = index % 2, index // 2
        x, y = left + column * cell_width, row * cell_height
        tone = greens[index % len(greens)] * (0.62, 0.62, 0.84, 0.84, 1.02, 1.02, 1.2, 1.2)[index]
        draw.rectangle([x, y, x + cell_width, y + cell_height / 2], fill=tuple((tone * 1.09).astype(int)))
        draw.rectangle([x, y + cell_height / 2, x + cell_width, y + cell_height], fill=tuple((tone * 0.9).astype(int)))
        middle = y + cell_height / 2
        for vein in np.linspace(0.05, 0.85, 8):
            for way in (-1, 1):
                draw.line([(x + vein * cell_width, middle), (x + (vein + 0.18) * cell_width, middle + way * cell_height * 0.42)], fill=tuple(np.minimum(tone * 1.17, 255).astype(int)), width=2)
        draw.line([(x, middle), (x + cell_width, middle)], fill=tuple(np.minimum(tone * 1.35, 255).astype(int)), width=7)

    picture = np.zeros((SIZE, SIZE, 3))
    foot = int(SIZE * (1 - LEAF_FOOT))
    picture[:foot] = np.asarray(singles.resize((SIZE, SIZE), Image.LANCZOS), dtype=float)[:foot]
    picture[:foot, : SIZE * 5 // 8] = np.asarray(carpet, dtype=float)

    rows = SIZE - foot
    # Bark ridges run along the trunk, which is along the picture.
    random = np.random.default_rng(41)
    grain = random.standard_normal((rows, SIZE))
    for _ in range(5):
        near = gaussian_filter(grain, (3.6, 13), mode="wrap")
        grain = np.tanh(1.6 * even(near - gaussian_filter(near, (6, 6), mode="wrap")))
    shift = 4 * even(gaussian_filter(random.standard_normal((rows, SIZE)), (14, 22), mode="wrap"))
    down, across = np.mgrid[0:rows, 0:SIZE]
    ridge = np.clip(0.62 + 0.42 * map_coordinates(even(gaussian_filter(grain, 1, mode="wrap")), [down + shift, across], order=1, mode="grid-wrap"), 0, 1)
    tone = even(gaussian_filter(random.standard_normal((rows, SIZE)), 9, mode="wrap"))
    height = 1 - (0.6 + 0.15 * np.clip(tone, -2, 2)) * (1 - ridge) ** 2.3
    hollow = np.clip(gaussian_filter(height, 5, mode="wrap") - height, 0, 1)
    moss = 0.5 * smooth(0.6, 0.9, noise(45, 1.5, (rows, SIZE)))
    picture[foot:] = bark_colour(height, hollow, np.zeros_like(height), tone, moss, np.zeros_like(height))
    save("Tree.png", picture)


def far_ground():
    """Seen only from a distance: meadow, drier fields and darker woodland floor, all close to the near grass in tone."""
    colour = mix((92, 104, 50), (112, 118, 60), noise(51, 1.4))
    fields = noise(52, 1.9, lowest=3)
    colour = mix(colour, (134, 130, 78), 0.55 * smooth(0.6, 0.74, fields))
    colour = mix(colour, (62, 80, 42), 0.75 * smooth(0.56, 0.68, noise(53, 1.7, lowest=3)))
    colour = mix(colour, (110, 104, 84), 0.35 * smooth(0.72, 0.88, noise(54, 1.5, lowest=4)))
    rows, columns = (np.mgrid[0:SIZE, 0:SIZE] + 0.5) / SIZE - 0.5
    away = np.hypot(rows, columns) * FAR_METRES
    colour = mix(np.broadcast_to(np.array(NEAR_GRASS), colour.shape), colour, smooth(45, 120, away))
    save("FarGround.png", colour)


def sky():
    picture = Image.open(SKY).convert("RGB").resize((SIZE, SIZE), Image.LANCZOS)
    picture.save(TEXTURES / "Sky.png")
    pixels = np.asarray(picture, dtype=float)
    rows, columns = (np.mgrid[0:SIZE, 0:SIZE] + 0.5) / SIZE * 2 - 1
    degrees = np.hypot(rows, columns) * 102
    print("Sky at the horizon", pixels[(degrees > 86) & (degrees < 90)].mean(0).round())


if __name__ == "__main__":
    soil()
    scree()
    rock_grain()
    bark_grain()
    meadow()
    leaves()
    far_ground()
    sky()
