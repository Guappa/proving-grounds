"""Paints HallTrim.png (strips that repeat sideways, placed by HallTrim.json) and HallFloor.png: python tools/hall_textures.py"""
import json
from pathlib import Path

import numpy as np
from PIL import Image

TEXTURES = Path(__file__).resolve().parent.parent / "Assets/TestField/Textures"
FLOOR_SIZE = 1024
FLOOR_METRES = 4

PANEL = (226, 230, 231)
BASE = (92, 104, 114)
SKIRTING = (52, 58, 64)
DECK = (208, 213, 215)
GALVANISED = (172, 179, 184)
STEEL_DARK = (66, 75, 84)
STEEL_LIGHT = (198, 203, 205)
AMBER = (232, 164, 40)
FLOOR = (172, 178, 181)
FLOOR_JOINT = (126, 132, 135)


def repeating_noise(width, height, cell, random, wrap_rows=False):
    columns, rows = max(2, width // cell), max(2, height // cell)
    grid = np.tile(random.random((rows, columns)), (3, 3))
    picture = Image.fromarray((grid * 255).astype("uint8")).resize((width * 3, height * 3), Image.BICUBIC)
    top = height if wrap_rows else 0
    return np.asarray(picture, dtype="float32")[top:top + height, width:2 * width] / 255 - 0.5


def surface(width, height, colour, seed, grain, blotch, wrap_rows=False):
    random = np.random.default_rng(seed)
    shade = repeating_noise(width, height, 192, random, wrap_rows) * blotch + repeating_noise(width, height, 3, random, wrap_rows) * grain
    return np.ones((height, width, 3), dtype="float32") * np.array(colour, dtype="float32") + shade[..., None]


def wall_panel(width, height, metre):
    picture = surface(width, height, PANEL, 1, 2, 4)
    joint = max(2, round(0.008 * metre))
    picture[:joint] = (150, 156, 160)
    picture[joint:joint + 2] += 14
    picture[-3:] -= 16
    picture[:, :joint] = (158, 164, 168)
    picture[:, joint:joint + 2] += 12
    return picture


def wall_base(width, height, metre):
    picture = surface(width, height, BASE, 2, 5, 6)
    cap, skirting = round(0.035 * metre), round(0.12 * metre)
    picture[:cap] = np.array(GALVANISED) + 20
    picture[cap:cap + 4] -= 26
    picture[-skirting:] = surface(width, skirting, SKIRTING, 3, 4, 4)
    picture[-skirting:-skirting + 2] += 26
    for joint in range(0, width, width // 2):
        picture[cap:-skirting, joint:joint + 3] -= 26
    return picture


def deck(width, height, metre):
    picture = surface(width, height, DECK, 4, 2, 4)
    ribs = 8
    along = (np.arange(height) / height * ribs) % 1
    shade = np.select([along < 0.08, along < 0.4, along < 0.48], [-34, -58, -20], 0)
    return picture + shade[:, None, None]


def duct(width, height, metre):
    picture = surface(width, height, GALVANISED, 5, 5, 10)
    for seam in range(0, width, width // 4):
        picture[:, seam:seam + 5] -= 40
        picture[:, seam + 5:seam + 9] += 22
    return picture


def tray(width, height, metre):
    picture = surface(width, height, GALVANISED, 6, 4, 6)
    step = width // 32
    for hole in range(0, width, step):
        for row in (0.28, 0.72):
            top = round((row - 0.1) * height)
            picture[top:top + round(0.2 * height), hole + step // 4:hole + 3 * step // 4] = (74, 80, 86)
    return picture


def grille(width, height, metre):
    picture = surface(width, height, GALVANISED, 7, 3, 4)
    for slat in range(5):
        top = round((0.12 + slat * 0.16) * height)
        picture[top:top + round(0.08 * height)] = (58, 64, 70)
    return picture


def plain(colour, seed):
    return lambda width, height, metre: surface(width, height, colour, seed, 4, 5)


PAINTERS = {
    "wallPanel": wall_panel, "wallBase": wall_base, "deck": deck, "duct": duct, "tray": tray, "grille": grille,
    "steelDark": plain(STEEL_DARK, 8), "steelLight": plain(STEEL_LIGHT, 9), "amber": plain(AMBER, 10),
}


def trim():
    layout = json.loads((TEXTURES / "HallTrim.json").read_text(encoding="utf-8"))
    size, padding = layout["size"], layout["padding"]
    sheet = np.zeros((size, size, 3), dtype="float32")
    for strip in layout["strips"]:
        inner = PAINTERS[strip["name"]](size, strip["height"] - 2 * padding, size / layout["metres"])
        sheet[strip["y"]:strip["y"] + strip["height"]] = np.pad(inner, ((padding, padding), (0, 0), (0, 0)), mode="edge")
    Image.fromarray(np.clip(sheet, 0, 255).astype("uint8")).save(TEXTURES / "HallTrim.png", optimize=True)


def floor():
    picture = surface(FLOOR_SIZE, FLOOR_SIZE, FLOOR, 11, 1, 1.5, wrap_rows=True)
    joint = max(2, round(0.005 * FLOOR_SIZE / FLOOR_METRES))
    picture[:joint] = picture[:, :joint] = FLOOR_JOINT
    Image.fromarray(np.clip(picture, 0, 255).astype("uint8")).save(TEXTURES / "HallFloor.png", optimize=True)


if __name__ == "__main__":
    trim()
    floor()
