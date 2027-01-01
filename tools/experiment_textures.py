"""Paints the experiments' own tiling textures into Assets/TestField/Textures. Run: python tools/experiment_textures.py"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.spatial import cKDTree

SIZE = 512
FOLDER = Path(__file__).resolve().parent.parent / "Assets/TestField/Textures"


def secret_signs() -> Image.Image:
    """Area 07's hidden signs, white on black: eight cells side by side, a question mark, the numbers 1 to 6 and one left empty."""
    cell = 128
    font = ImageFont.truetype(str(FOLDER.parent.parent / "ThirdParty/Roboto/Roboto-Medium.ttf"), 112)
    signs = Image.new("L", (8 * cell, cell))
    pen = ImageDraw.Draw(signs)
    for place, sign in enumerate("?123456"):
        pen.text(((place + 0.5) * cell, cell / 2), sign, fill=255, font=font, anchor="mm")
    return signs


def tiling_noise(size: int, slope: float, seed: int, coarsest: float = 1.0) -> np.ndarray:
    """Cloudy noise from 0 to 1 that tiles; a steeper slope is softer."""
    rng = np.random.default_rng(seed)
    across = np.fft.fftfreq(size)[:, None] * size
    along = np.fft.rfftfreq(size)[None, :] * size
    wave = np.hypot(across, along)
    weight = np.where(wave >= coarsest, 1.0 / np.maximum(wave, 1.0) ** slope, 0.0)
    clouds = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((size, size))) * weight, s=(size, size))
    ranks = clouds.ravel().argsort().argsort().reshape(size, size)
    return ranks / (size * size - 1.0)


def crack_lines(size: int, cells: int, thickness: float, bend: float, seed: int) -> np.ndarray:
    """The borders between scattered cells as thin bent lines that tile; thickness and bend in pixels."""
    rng = np.random.default_rng(seed)
    points = rng.random((cells, 2)) * size
    tree = cKDTree(points, boxsize=size)
    rows, columns = np.mgrid[0:size, 0:size].astype(float)
    rows = (rows + bend * (tiling_noise(size, 2.8, seed + 1, 3) - 0.5)) % size
    columns = (columns + bend * (tiling_noise(size, 2.8, seed + 2, 3) - 0.5)) % size
    near = tree.query(np.stack([rows, columns], axis=-1), k=2, workers=-1)[0]
    return np.clip(1.0 - (near[..., 1] - near[..., 0]) / thickness, 0.0, 1.0)


def ice_detail() -> Image.Image:
    """The frost gun's ice: hairline cracks (red), the paler net deeper in (green), where frost lies (blue), bubbles and glitter (alpha)."""
    size = 1024
    fades = np.clip(tiling_noise(size, 1.4, 11, 2) * 2.2 - 0.7, 0.0, 1.0)
    hairlines = np.maximum(crack_lines(size, 18, 4.0, 60, 21) * fades, 0.6 * crack_lines(size, 90, 3.0, 40, 31) * fades[::-1, ::-1] ** 2)
    net = np.maximum(crack_lines(size, 40, 22.0, 70, 41) ** 1.8, 0.3 * tiling_noise(size, 2.4, 51, 3) ** 2)
    frost = np.clip(0.8 * tiling_noise(size, 1.55, 61, 3) + 0.2 * tiling_noise(size, 0.9, 71, 30), 0.0, 1.0)
    rng = np.random.default_rng(81)
    tree = cKDTree(rng.random((900, 2)) * size, boxsize=size)
    far, which = tree.query(np.stack(np.mgrid[0:size, 0:size], axis=-1).astype(float), workers=-1)
    radius = (1.0 + 3.6 * rng.random(900) ** 3)[which]
    bubbles = np.clip((radius - far) / 1.4, 0.0, 1.0) * (0.35 + 0.65 * rng.random(900))[which]
    return Image.fromarray((np.stack([hairlines, net, frost, bubbles], axis=-1) * 255.0 + 0.5).astype(np.uint8), "RGBA")


def gold_shine() -> Image.Image:
    """What the gold mirrors, by which way its surface faces the eye: one bright band above the middle and a lit rim, as on Rubber Duck Idle's gold, with the sky over it, the floor under it and a streak down each side for round shapes."""
    size = 128
    up, across = np.meshgrid(1.0 - (np.arange(size) + 0.5) / size * 2.0, (np.arange(size) + 0.5) / size * 2.0 - 1.0, indexing="ij")
    ahead = np.sqrt(np.clip(1.0 - across**2 - up**2, 0.0, 1.0))
    height = 2.0 * up * ahead
    band = np.exp(-(((height - 0.35) / 0.16) ** 2))
    sky = np.clip((height - 0.6) / 0.4, 0.0, 1.0) ** 2
    floor = np.exp(-(((height + 0.42) / 0.2) ** 2)) * (0.55 + 0.45 * across)
    streaks = 0.8 * np.exp(-(((across + 0.42) / 0.11) ** 2)) + 0.4 * np.exp(-(((across - 0.6) / 0.08) ** 2))
    bright = np.clip(0.9 * band + streaks * (1.0 - band) + 0.22 * sky + 0.42 * floor + 0.35 * (1.0 - ahead) ** 3, 0.0, 1.0)
    return Image.fromarray((bright * 255.0 + 0.5).astype(np.uint8), "L").convert("RGB")


if __name__ == "__main__":
    for name, picture in {"SecretSigns": secret_signs, "IceDetail": ice_detail, "GoldShine": gold_shine}.items():
        picture().save(FOLDER / f"{name}.png")
        print(f"painted {name}.png")
