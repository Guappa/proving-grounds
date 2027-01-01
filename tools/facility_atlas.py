"""Paints FacilityAtlas.png and SiteAtlas.png from the regions in the JSON beside each: python tools/facility_atlas.py"""
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

WORLD = Path(__file__).resolve().parent.parent
TEXTURES = WORLD / "Assets/TestField/Textures"
LAND_GRASS = WORLD / "Assets/TestField/Landscape/Textures/Grass.png"
LAYOUT = WORLD / "Assets/TestField/FacilityLayout.json"
FONT = WORLD / "Assets/TextMesh Pro/Fonts/LiberationSans.ttf"
SIGN_FONT = WORLD / "Assets/ThirdParty/Roboto/Roboto-Medium.ttf"
SUPERSAMPLE = 2

OFF_WHITE = (196, 199, 198)
CONCRETE = (138, 142, 144)
SLATE = (62, 72, 82)
DARK = (38, 43, 48)
STEEL = (120, 127, 133)
AMBER = (226, 158, 38)
RUBBER = (50, 52, 55)
TEAL = (44, 120, 128)
PAPER = (222, 224, 221)
ASPHALT = (92, 96, 100)
POOL = (150, 186, 192)
HILL_NEAR = (104, 124, 84)
HILL_FAR = (134, 152, 146)
PINE = (62, 88, 66)

FLOOR_METRES = 2.0
YARD_CELL_METRES = 4.0
# Must match _Repeats.x in LandGround.shader.
LAND_GRASS_REPEATS = 0.625
LAWN_PATCH_METRES = 0.04
# The land as it looks from the yard, over the barrier and through a little haze.
LAWN_TONE = (101, 111, 63)
LINE_METRES = 0.10
LINE_INSET_METRES = 0.12


def noise(width, height, cell, random):
    small = random.random((max(2, height // cell + 2), max(2, width // cell + 2))) * 255
    image = Image.fromarray(small.astype("uint8")).resize((width, height), Image.BICUBIC)
    return np.asarray(image, dtype="float32") / 255 - 0.5


class Panel:
    def __init__(self, width, height, colour, seed, grain=7, blotch=9):
        self.width, self.height = width * SUPERSAMPLE, height * SUPERSAMPLE
        random = np.random.default_rng(seed)
        base = np.ones((self.height, self.width, 3), dtype="float32") * np.array(colour, dtype="float32")
        shade = noise(self.width, self.height, 160, random) * blotch * 2 + noise(self.width, self.height, 24, random) * blotch
        shade += noise(self.width, self.height, 3, random) * grain
        self.image = Image.fromarray(np.clip(base + shade[..., None], 0, 255).astype("uint8"))
        self.random = random

    @property
    def draw(self):
        return ImageDraw.Draw(self.image)

    def box(self, left, top, right, bottom, colour):
        self.draw.rectangle([left * self.width, top * self.height, right * self.width - 1, bottom * self.height - 1], fill=colour)

    def tint(self, left, top, right, bottom, colour):
        area = [int(left * self.width), int(top * self.height), int(right * self.width), int(bottom * self.height)]
        patch = np.asarray(self.image.crop(area), dtype="float32")
        texture = patch - patch.mean(axis=(0, 1), keepdims=True)
        self.image.paste(Image.fromarray(np.clip(np.array(colour, dtype="float32") + texture, 0, 255).astype("uint8")), area[:2])

    def frame(self, inset, thickness, colour):
        far = 1 - inset
        aspect = self.width / self.height
        self.box(inset, inset * aspect, far, (inset + thickness) * aspect, colour)
        self.box(inset, 1 - (inset + thickness) * aspect, far, 1 - inset * aspect, colour)
        self.box(inset, inset * aspect, inset + thickness, 1 - inset * aspect, colour)
        self.box(far - thickness, inset * aspect, far, 1 - inset * aspect, colour)

    def bolt(self, x, y, radius, colour):
        centre_x, centre_y, size = x * self.width, y * self.height, radius * self.width
        self.draw.ellipse([centre_x - size, centre_y - size, centre_x + size, centre_y + size], fill=colour)

    def text(self, x, y, height, words, colour):
        font = ImageFont.truetype(str(FONT), int(height * self.height))
        self.draw.text((x * self.width, y * self.height), words, font=font, fill=colour, anchor="mm")

    def scuffs(self, count, colour):
        layer = Image.new("L", self.image.size, 0)
        draw = ImageDraw.Draw(layer)
        for _ in range(count):
            x, y = self.random.random(2) * (self.width, self.height)
            angle, length = self.random.random() * 6.28, (0.03 + self.random.random() * 0.12) * self.width
            draw.line([x, y, x + np.cos(angle) * length, y + np.sin(angle) * length], fill=46, width=3)
        layer = layer.filter(ImageFilter.GaussianBlur(1.5))
        self.image.paste(Image.new("RGB", self.image.size, colour), (0, 0), layer)

    def finished(self):
        return self.image.resize((self.width // SUPERSAMPLE, self.height // SUPERSAMPLE), Image.LANCZOS)


def floor(width, height, seed, scuffs):
    panel = Panel(width, height, CONCRETE, seed)
    panel.scuffs(scuffs, (92, 95, 97))
    panel.frame(0, 0.006, (92, 96, 99))
    return panel


def marked_floor(width, height, seed, sides):
    panel = floor(width, height, seed, 5)
    near, far = LINE_INSET_METRES / FLOOR_METRES, (LINE_INSET_METRES + LINE_METRES) / FLOOR_METRES
    if "left" in sides:
        panel.box(near, 0, far, 1 - near, AMBER)
        panel.box(near, 0, far, 0.006, (150, 108, 38))
    if "bottom" in sides:
        panel.box(near if "left" in sides else 0, 1 - far, 1, 1 - near, AMBER)
    return panel


def number_floor(width, height):
    panel = marked_floor(width, height, 15, ["bottom"])
    panel.box(0.2, 0.17, 0.8, 0.69, AMBER)
    panel.text(0.5, 0.43, 0.46, "01", DARK)
    return panel


def wall(width, height, seed, vent):
    panel = Panel(width, height, OFF_WHITE, seed, grain=4, blotch=5)
    metre = 1 / 4
    panel.tint(0, 1 - 1.0 * metre, 1, 1, SLATE)
    panel.box(0, 1 - 1.06 * metre, 1, 1 - 1.0 * metre, AMBER)
    panel.box(0, 1 - 0.15 * metre, 1, 1, DARK)
    panel.box(0, 1 - 2.503 * metre, 1, 1 - 2.494 * metre, (140, 143, 143))
    for edge in (0, 1 - 0.006):
        panel.box(edge, 0, edge + 0.006, 1 - 0.15 * metre, (120, 124, 125))
    for x in (0.05, 0.95):
        for y in (0.25, 1.36, 2.36, 2.64, 3.85):
            panel.bolt(x, 1 - y * metre, 0.011, (112, 117, 120))
    if vent:
        panel.box(0.25, 1 - 3.6 * metre, 0.75, 1 - 2.95 * metre, (128, 132, 134))
        for slat in range(7):
            top = 1 - (3.54 - slat * 0.083) * metre
            panel.box(0.28, top, 0.72, top + 0.042 * metre, DARK)
    return panel


def swatch(width, height, colour, seed):
    return Panel(width, height, colour, seed, grain=9, blotch=6)


def crate(width, height, colour, plate, words, seed):
    panel = Panel(width, height, colour, seed, grain=6, blotch=6)
    panel.scuffs(10, tuple(min(255, channel + 40) for channel in colour))
    panel.frame(0.0, 0.07, tuple(int(channel * 0.72) for channel in colour))
    for x in (0.035, 0.965):
        for y in (0.035, 0.965):
            panel.bolt(x, y, 0.014, STEEL)
    panel.box(0.14, 0.34, 0.86, 0.66, plate)
    panel.text(0.5, 0.5, 0.22, words, DARK)
    return panel


def ball(width, height):
    panel = Panel(width, height, RUBBER, 41, grain=8, blotch=5)
    panel.box(0, 0.36, 1, 0.64, AMBER)
    for x in (0.25, 0.75):
        panel.text(x, 0.5, 0.2, "4 KG", DARK)
    return panel


def mallet_side(width, height):
    panel = Panel(width, height, AMBER, 42, grain=6, blotch=6)
    panel.text(0.5, 0.5, 0.62, "5 KG", DARK)
    return panel


def board(width, height):
    panel = Panel(width, height, DARK, 43, grain=3, blotch=3)
    panel.box(0.03, 0.045, 0.97, 0.25, AMBER)
    panel.text(0.5, 0.148, 0.13, "TEST AREA 01", DARK)
    panel.text(0.5, 0.36, 0.08, "Look sample", PAPER)
    panel.text(0.5, 0.48, 0.062, "Start, Reset, Slow and live", PAPER)
    panel.text(0.5, 0.56, 0.062, "readings go on this board", PAPER)
    for index, words in enumerate(("Start", "Reset", "Slow")):
        left = 0.07 + index * 0.3
        panel.box(left, 0.7, left + 0.26, 0.9, STEEL)
        panel.box(left + 0.006, 0.709, left + 0.254, 0.891, SLATE)
        panel.text(left + 0.13, 0.8, 0.075, words, PAPER)
    return panel


PAINTERS = {
    "floorPlain": lambda width, height: floor(width, height, 11, 4),
    "floorWorn": lambda width, height: floor(width, height, 12, 26),
    "markCorner": lambda width, height: marked_floor(width, height, 13, ["left", "bottom"]),
    "markEdge": lambda width, height: marked_floor(width, height, 14, ["bottom"]),
    "markNumber": number_floor,
    "wallPlain": lambda width, height: wall(width, height, 21, False),
    "wallVent": lambda width, height: wall(width, height, 22, True),
    "steel": lambda width, height: swatch(width, height, STEEL, 31),
    "slate": lambda width, height: swatch(width, height, SLATE, 32),
    "amber": lambda width, height: swatch(width, height, AMBER, 33),
    "rubber": lambda width, height: swatch(width, height, RUBBER, 34),
    "board": board,
    "malletSide": mallet_side,
    "ball": ball,
    "hillNear": lambda width, height: swatch(width, height, HILL_NEAR, 35),
    "hillFar": lambda width, height: swatch(width, height, HILL_FAR, 36),
    "pine": lambda width, height: swatch(width, height, PINE, 37),
    "crateLight": lambda width, height: crate(width, height, TEAL, PAPER, "2 KG", 44),
    "crateHeavy": lambda width, height: crate(width, height, SLATE, AMBER, "20 KG", 45),
}


def sign_letters(panel, height):
    return ImageFont.truetype(str(SIGN_FONT), int(height * panel.height))


def print_line(panel, x, y, height, words, colour, anchor="lm"):
    panel.draw.text((x * panel.width, y * panel.height), words, font=sign_letters(panel, height), fill=colour, anchor=anchor)


def sign_face(width, height, seed):
    return Panel(width, height, DARK, seed, grain=2, blotch=2)


def area_sign(width, height, area):
    panel = sign_face(width, height, 60 + area["number"])
    print_line(panel, 0.055, 0.5, 0.6, f"{area['number']:02}", AMBER)
    panel.box(0.412, 0.2, 0.418, 0.8, AMBER)
    words = area["name"].split(" ")
    lines = [area["name"]] if len(words) == 1 else [" ".join(words[:-1]), words[-1]]
    left, right, tallest = 0.455, 0.965, 0.21
    widest = max(sign_letters(panel, tallest).getlength(line) for line in lines) / panel.width
    height = tallest * min(1, (right - left) / widest)
    for index, line in enumerate(lines):
        print_line(panel, left, 0.5 + (index - (len(lines) - 1) / 2) * 0.25, height, line, PAPER)
    return panel


def gallery_sign(width, height):
    panel = sign_face(width, height, 59)
    print_line(panel, 0.5, 0.36, 0.25, "Showcase", PAPER, "mm")
    print_line(panel, 0.5, 0.66, 0.25, "gallery", PAPER, "mm")
    return panel


def exit_sign(width, height):
    panel = sign_face(width, height, 71)
    print_line(panel, 0.5, 0.36, 0.23, "Way out to", PAPER, "mm")
    print_line(panel, 0.5, 0.64, 0.23, "arrival hall", PAPER, "mm")
    return panel


def floor_number(width, height, area):
    panel = Panel(width, height, AMBER, 80 + area["number"], grain=4, blotch=4)
    print_line(panel, 0.5, 0.5, 0.7, f"{area['number']:02}", DARK, "mm")
    return panel


def level_edges(image):
    """The yard turns its tiles every which way, so all four edges end in the picture's mean tone or the joints show."""
    pixels = np.asarray(image, dtype="float32")
    height, width = pixels.shape[:2]
    reach = width * 0.22
    broad = np.asarray(image.filter(ImageFilter.GaussianBlur(width * 0.04)), dtype="float32")
    down, across = np.mgrid[0:height, 0:width]
    from_edge = np.minimum(np.minimum(across, width - 1 - across), np.minimum(down, height - 1 - down))
    share = np.clip(1 - from_edge / reach, 0, 1)
    share = share * share * (3 - 2 * share)
    levelled = pixels - (broad - pixels.mean(axis=(0, 1))) * share[..., None]
    return Image.fromarray(np.clip(levelled, 0, 255).astype("uint8"))


def yard_grass(width, height):
    """The land's own grass at the land's own scale, so the lawn and the ground outside are one kind of green."""
    side = round(YARD_CELL_METRES * LAND_GRASS_REPEATS * Image.open(LAND_GRASS).width)
    picture = np.asarray(Image.open(LAND_GRASS).convert("RGB"))
    span = np.arange(side)
    panel = Panel(width, height, ASPHALT, 112)
    blades = Image.fromarray(picture.take(span, 0, mode="wrap").take(span, 1, mode="wrap")).resize(panel.image.size, Image.LANCZOS)
    pixels = np.asarray(blades, dtype="float32")
    # Any patch lighter than the rest would come back in every tile, a grid when seen from above.
    patches = np.asarray(blades.filter(ImageFilter.GaussianBlur(LAWN_PATCH_METRES / YARD_CELL_METRES * panel.width)), dtype="float32")
    panel.image = Image.fromarray(np.clip(pixels - patches + np.array(LAWN_TONE, dtype="float32"), 0, 255).astype("uint8"))
    return panel


def asphalt(width, height, seed, dashed):
    panel = Panel(width, height, ASPHALT, seed, grain=16, blotch=5)
    panel.image = level_edges(panel.image)
    if dashed:
        panel.box(0.2, 0.978, 0.8, 1, PAPER)
    return panel


def pool_tile(width, height):
    panel = Panel(width, height, POOL, 113, grain=3, blotch=4)
    for line in range(9):
        at = min(line / 8, 1 - 0.006)
        panel.box(at, 0, at + 0.006, 1, (116, 152, 160))
        panel.box(0, at, 1, at + 0.006, (116, 152, 160))
    return panel


def site_painters():
    areas = json.loads(LAYOUT.read_text(encoding="utf-8"))["areas"]
    painters = {
        "exitSign": exit_sign,
        "signGallery": gallery_sign,
        "asphalt": lambda width, height: asphalt(width, height, 110, False),
        "asphaltDash": lambda width, height: asphalt(width, height, 111, True),
        "grass": yard_grass,
        "poolTile": pool_tile,
    }
    for prefix, painter in (("sign", area_sign), ("number", floor_number)):
        for area in areas:
            painters[f"{prefix}{area['number']:02}"] = lambda width, height, painter=painter, area=area: painter(width, height, area)
    return painters


def paint(name, painters):
    layout = json.loads((TEXTURES / f"{name}.json").read_text(encoding="utf-8"))
    atlas = np.zeros((layout["size"], layout["size"], 3), dtype="uint8")
    for region in layout["regions"]:
        # Ground seen far off at a slant needs a wider rim, or its neighbours bleed in.
        padding = region.get("padding", layout["padding"])
        inner = painters[region["name"]](region["width"] - 2 * padding, region["height"] - 2 * padding).finished()
        padded = np.pad(np.asarray(inner), ((padding, padding), (padding, padding), (0, 0)), mode="edge")
        atlas[region["y"]:region["y"] + region["height"], region["x"]:region["x"] + region["width"]] = padded
    Image.fromarray(atlas).save(TEXTURES / f"{name}.png", optimize=True)


def main():
    paint("FacilityAtlas", PAINTERS)
    paint("SiteAtlas", site_painters())


if __name__ == "__main__":
    main()
