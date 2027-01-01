"""Paints the cut-out pictures of the landscape test: python tools/landscape/card_textures.py

LeafCards.png holds four leafy twigs, GrassCards.png four tufts of grass. Alpha is the cut; the colour runs on under it.
"""
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import distance_transform_edt

from ground_textures import NEAR_GRASS, TEXTURES, leaf_outline

LARGE = 3


def turned(points, turn):
    return points @ np.array([[np.cos(turn), np.sin(turn)], [-np.sin(turn), np.cos(turn)]])


def tint(tone, light):
    return tuple(np.clip(np.asarray(tone) * light, 0, 255).astype(int)) + (255,)


def save_cut(sheet, size, name):
    """Shrinks with the colour spread under the cut, so no dark rim shows round an edge."""
    pixels = np.asarray(sheet, dtype=float)
    nearest = distance_transform_edt(pixels[..., 3] < 128, return_distances=False, return_indices=True)
    colour = Image.fromarray(pixels[nearest[0], nearest[1], :3].astype("uint8")).resize(size, Image.LANCZOS)
    cut = Image.fromarray(pixels[..., 3].astype("uint8")).resize(size, Image.LANCZOS)
    colour.putalpha(cut)
    colour.save(TEXTURES / name)
    print(name, size, "covered", round(float((np.asarray(cut) > 127).mean()), 2))


def twig(random, side):
    """One leafy twig growing up from the middle of the foot, its back leaves darker than its front ones."""
    picture = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    draw = ImageDraw.Draw(picture)
    greens = [(88, 101, 48), (100, 112, 55), (78, 93, 44), (114, 121, 62), (92, 104, 58)]
    stems = [[(0.5, 0.99), (0.5 + random.uniform(-0.04, 0.04), 0.55), (0.5 + random.uniform(-0.06, 0.06), 0.16)]]
    for way in (-1, 1, -1, 1, -1, 1):
        start = random.uniform(0.35, 0.86)
        stems.append([(0.5, start), (0.5 + way * 0.2, start - 0.14), (0.5 + way * random.uniform(0.3, 0.38), start - random.uniform(0.16, 0.3))])
    spots = []
    for stem in stems:
        draw.line([(x * side, y * side) for x, y in stem], fill=(84, 70, 52, 255), width=4 * LARGE, joint="curve")
        for share in np.linspace(0.12, 1, 11):
            part = min(int(share * 2), 1)
            start, end = np.array(stem[part]), np.array(stem[part + 1])
            spots.append((start + (end - start) * (share * 2 - part), np.arctan2(*(end - start)[::-1])))
    order = random.permutation(len(spots) * 2)
    for number, index in enumerate(order):
        place, along = spots[index % len(spots)]
        turn = along + (-1 if index < len(spots) else 1) * random.uniform(0.25, 1.15)
        length = random.uniform(0.105, 0.15) * side
        light = 0.62 + 0.52 * number / len(order) + random.uniform(-0.06, 0.06)
        tone = greens[random.integers(len(greens))]
        outline = turned(leaf_outline(length, length * 0.5), turn) + place * side
        rib = turned(np.array([[0, 0], [length * 0.94, 0]]), turn) + place * side
        half = len(outline) // 2
        draw.polygon([tuple(p) for p in outline[:half]] + [tuple(p) for p in rib[::-1]], fill=tint(tone, light * 1.08))
        draw.polygon([tuple(p) for p in outline[half:]] + [tuple(p) for p in rib], fill=tint(tone, light * 0.92))
        draw.line([tuple(p) for p in rib], fill=tint(tone, light * 1.3), width=2 * LARGE)
    edge = 6 * LARGE
    clear = np.asarray(picture).copy()
    clear[:edge], clear[-edge // 3:], clear[:, :edge], clear[:, -edge:] = 0, 0, 0, 0
    return Image.fromarray(clear)


def tuft(random, wide, tall):
    picture = Image.new("RGBA", (wide, tall), (0, 0, 0, 0))
    draw = ImageDraw.Draw(picture)
    count = 34
    for number in range(count):
        front = number / count
        foot = wide * (0.5 + random.uniform(-0.3, 0.3))
        lean = random.uniform(-0.24, 0.24) * wide + (foot - wide / 2) * 0.5
        high = tall * random.uniform(0.45, 0.95) * (1 - 0.25 * front)
        thick = wide * random.uniform(0.016, 0.027)
        dry = random.random() < 0.16
        tone = np.array((142, 134, 78) if dry else NEAR_GRASS) * random.uniform(0.85, 1.15)
        steps = np.linspace(0, 1, 13)
        middle = np.stack([foot + lean * steps ** 1.9, tall - high * (steps - 0.10 * steps ** 3)], -1)
        half = thick * (1 - steps ** 2.2)
        for part in range(12):
            light = (0.55 + 0.75 * steps[part]) * (0.8 + 0.25 * front)
            low, top = middle[part], middle[part + 1]
            draw.polygon([(low[0] - half[part], low[1]), (top[0] - half[part + 1], top[1]), (top[0], top[1]), (low[0], low[1])], fill=tint(tone, light * 1.08))
            draw.polygon([(low[0] + half[part], low[1]), (top[0] + half[part + 1], top[1]), (top[0], top[1]), (low[0], low[1])], fill=tint(tone, light * 0.9))
    clear = np.asarray(picture).copy()
    edge = 4 * LARGE
    clear[:edge], clear[:, :edge], clear[:, -edge:] = 0, 0, 0
    return Image.fromarray(clear)


def main():
    random = np.random.default_rng(19)
    side = 512 * LARGE
    leaves = Image.new("RGBA", (2 * side, 2 * side), (0, 0, 0, 0))
    for index in range(4):
        leaves.paste(twig(random, side), (index % 2 * side, index // 2 * side))
    save_cut(leaves, (1024, 1024), "LeafCards.png")
    wide, tall = 256 * LARGE, 512 * LARGE
    grass = Image.new("RGBA", (4 * wide, tall), (0, 0, 0, 0))
    for index in range(4):
        grass.paste(tuft(random, wide, tall), (index * wide, 0))
    save_cut(grass, (1024, 512), "GrassCards.png")


if __name__ == "__main__":
    main()
