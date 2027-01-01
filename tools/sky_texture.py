"""Paints FacilitySky.jpg, the whole sky seen from below as one disc (straight up in its middle): python tools/sky_texture.py [size]

Needs numpy, scipy and Pillow. The sun stands where FacilityBuilder.PlaceSun points it from.
"""
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates
from scipy.spatial import cKDTree

TARGET = Path(__file__).resolve().parent.parent / "Assets/TestField/Textures/FacilitySky.jpg"
SIZE = 4096
WORKERS = 12
# Degrees from straight up to the disc's rim; SiteMeshes.Sky lays the dome out with the same number.
RIM_ANGLE = 102
SUN_HEIGHT, SUN_BEARING = np.radians(52), np.radians(-38 + 180)
SUN = np.array([np.sin(SUN_BEARING) * np.cos(SUN_HEIGHT), np.sin(SUN_HEIGHT), np.cos(SUN_BEARING) * np.cos(SUN_HEIGHT)], dtype="float32")

EARTH = 6_371_000
CLOUD_FOOT, CLOUD_HEAD = 1300, 3300
COVER = 0.385
THICKNESS = 0.022
HAZE_DISTANCE = 26_000
STEPS, SUN_STEPS = 72, 5
NOISE_SIZE = 96

ZENITH = np.array([0.075, 0.215, 0.50], dtype="float32")
HORIZON = np.array([0.56, 0.72, 0.84], dtype="float32")
SUNLIGHT = np.array([1.0, 0.955, 0.88], dtype="float32") * 1.02
SHADE = np.array([0.40, 0.49, 0.60], dtype="float32")


def smooth(low, high, value):
    share = np.clip((value - low) / (high - low), 0, 1)
    return share * share * (3 - 2 * share)


def billows(cells, random):
    """Repeating round lumps: 1 in the middle of each, 0 between them."""
    points = (np.stack(np.meshgrid(*[np.arange(cells)] * 3, indexing="ij"), -1).reshape(-1, 3) + random.random((cells**3, 3))) / cells
    axis = (np.arange(NOISE_SIZE) + 0.5) / NOISE_SIZE
    spots = np.stack(np.meshgrid(axis, axis, axis, indexing="ij"), -1).reshape(-1, 3)
    distance, _ = cKDTree(points % 1, boxsize=1).query(spots, workers=4)
    return (1 - np.clip(distance * cells, 0, 1)).reshape((NOISE_SIZE,) * 3).astype("float32")


def swells(cells, random):
    grid = np.pad(random.random((cells,) * 3), 2, mode="wrap")
    axis = np.arange(NOISE_SIZE) / NOISE_SIZE * cells + 2
    return map_coordinates(grid, np.meshgrid(axis, axis, axis, indexing="ij"), order=3).astype("float32")


def make_noise():
    random = np.random.default_rng(11)
    body = 0.55 * billows(4, random) + 0.28 * billows(8, random) + 0.17 * billows(16, random)
    spread = 0.65 * swells(3, random) + 0.35 * swells(7, random)
    return body, spread


def start_worker(body, spread):
    global BODY, SPREAD
    BODY, SPREAD = body, spread


def look_up(field, x, y, z, metres):
    scale = NOISE_SIZE / metres
    return map_coordinates(field, [x * scale, y * scale, z * scale], order=1, mode="grid-wrap", prefilter=False)


def density(x, y, z, fine=True):
    height = np.sqrt(x * x + (y + EARTH) ** 2 + z * z) - EARTH
    share = (height - CLOUD_FOOT) / (CLOUD_HEAD - CLOUD_FOOT)
    cover = smooth(1 - COVER - 0.12, 1 - COVER + 0.24, look_up(SPREAD, x + 900, 0 * y + 400, z + 1500, 12_000))
    # Flat feet, and heads that rise highest where the cover is thickest.
    shape = smooth(0, 0.07, share) * (1 - smooth(0.25 + 0.3 * cover, 0.45 + 0.55 * cover, share)) * cover
    amount = shape - 1.05 * (0.78 - look_up(BODY, x, y, z, 6400))
    if fine:
        amount = amount - 0.3 * (0.8 - look_up(BODY, x + 77, y, z + 31, 1500)) * np.clip(1.3 - amount, 0, 1)
    # Lumps swell a cloud but never start one, or specks fill the blue.
    return np.clip(amount * 2.6, 0, 1) * smooth(0.02, 0.22, shape)


def reach_height(up, height):
    return -EARTH * up + np.sqrt((EARTH * up) ** 2 + 2 * EARTH * height + height * height)


def forward_scatter(cosine, focus):
    return (1 - focus**2) / (1 + focus**2 - 2 * focus * cosine) ** 1.5


def clear_sky(direction):
    up = np.clip(direction[:, 1], 0, 1)[:, None]
    toward_sun = np.clip(direction @ SUN, -1, 1)[:, None]
    sky = ZENITH + (HORIZON - ZENITH) * np.exp(-up * 4.2) + 0.10 * (HORIZON - ZENITH) * (1 - up)
    glow = 0.02 * forward_scatter(toward_sun, 0.8) * np.array([1, 0.93, 0.82])
    angle = np.degrees(np.arccos(toward_sun))
    disc = 3 * (1 - smooth(0.55, 1.0, angle)) + 0.5 * np.exp(-angle / 2.2)
    return (sky + 0.45 * (1 - np.exp(-glow / 0.45)) + disc * np.array([1, 0.97, 0.9])).astype("float32")


def high_wisps(direction, sky):
    up = direction[:, 1]
    seen = up > 0.05
    distance = np.where(seen, 8000 / np.maximum(up, 0.05), 0)
    x, z = direction[:, 0] * distance, direction[:, 2] * distance
    along, across = 0.82 * x + 0.57 * z, -0.57 * x + 0.82 * z
    streak = look_up(SPREAD, along / 5.5, across * 0 + 100, across, 9000) * 0.6 + look_up(BODY, along / 7, across * 0 + 700, across, 5200) * 0.4
    patches = smooth(0.42, 0.72, look_up(SPREAD, x + 5000, x * 0 + 9000, z, 60_000))
    share = (0.42 * smooth(0.36, 0.78, streak) * patches * smooth(0.07, 0.3, up) * seen)[:, None]
    return sky * (1 - share) + np.array([0.88, 0.92, 0.96], dtype="float32") * share


def paint(job):
    direction, seed = job
    random = np.random.default_rng(seed)
    sky = high_wisps(direction, clear_sky(direction))
    seen = np.flatnonzero(direction[:, 1] > 0.012)
    if seen.size == 0:
        return sky
    ray = direction[seen].astype("float64")
    near, far = reach_height(ray[:, 1], CLOUD_FOOT), reach_height(ray[:, 1], CLOUD_HEAD)
    step = (far - near) / STEPS
    toward_sun = ray @ SUN
    phase = 0.72 + 0.28 * np.clip(0.55 * forward_scatter(toward_sun, 0.6) + 0.45 * forward_scatter(toward_sun, -0.25), 0, 2.6)
    clear = np.ones(seen.size)
    light = np.zeros((seen.size, 3))
    depth = np.zeros(seen.size)
    offset = random.random(seen.size)
    for index in range(STEPS):
        alive = np.flatnonzero(clear > 0.01)
        if alive.size == 0:
            break
        distance = near[alive] + (index + offset[alive]) * step[alive]
        x, y, z = (ray[alive] * distance[:, None]).T
        amount = density(x, y, z)
        full = amount > 0.002
        if not full.any():
            continue
        alive, amount, distance = alive[full], amount[full], distance[full]
        x, y, z = x[full], y[full], z[full]
        shade, reach = np.zeros(alive.size), 45.0
        for _ in range(SUN_STEPS):
            shade += density(x + SUN[0] * reach, y + SUN[1] * reach, z + SUN[2] * reach, reach < 200) * reach * 0.8
            reach *= 1.9
        # Light bounced about inside the cloud keeps its shaded side from going black.
        sunlit = 0.72 * np.exp(-shade * THICKNESS * 0.42) + 0.28 * np.exp(-shade * THICKNESS * 0.09)
        height = np.clip((y - CLOUD_FOOT) / (CLOUD_HEAD - CLOUD_FOOT), 0, 1)
        colour = SUNLIGHT * (sunlit * phase[alive])[:, None] + SHADE * (0.62 + 0.32 * height)[:, None]
        passed = np.exp(-amount * THICKNESS * step[alive])
        share = clear[alive] * (1 - passed)
        light[alive] += colour * share[:, None]
        depth[alive] += distance * share
        clear[alive] *= passed
    cover = 1 - clear
    haze = np.exp(-np.divide(depth, cover, out=np.zeros_like(depth), where=cover > 0) / HAZE_DISTANCE)
    haze *= smooth(0.012, 0.05, ray[:, 1])
    sky[seen] = sky[seen] * (1 - cover * haze)[:, None] + light * haze[:, None]
    return sky


def rays(size):
    """Each pixel's direction; x runs east to the right and z north toward the top, as Unity's V does."""
    axis = (np.arange(size) + 0.5) / size * 2 - 1
    east, north = np.meshgrid(axis, -axis)
    reach = np.sqrt(east * east + north * north)
    angle = np.radians(np.minimum(reach, 1.02) * RIM_ANGLE)
    flat = np.sin(angle) / np.maximum(reach, 1e-9)
    return np.stack([east * flat, np.cos(angle), north * flat], -1).astype("float32").reshape(-1, 3)


def main():
    size = int(sys.argv[1]) if len(sys.argv) > 1 else SIZE
    directions = rays(size)
    jobs = [(part, seed) for seed, part in enumerate(np.array_split(directions, WORKERS * 8))]
    with ProcessPoolExecutor(WORKERS, initializer=start_worker, initargs=make_noise()) as workers:
        picture = np.concatenate(list(workers.map(paint, jobs))).reshape(size, size, 3)
    picture = gaussian_filter(np.clip(picture, 0, 1), (0.7, 0.7, 0))
    encoded = np.where(picture < 0.0031308, picture * 12.92, 1.055 * np.maximum(picture, 0.0031308) ** (1 / 2.4) - 0.055) * 255
    # A grain below one shade keeps the smooth blue from showing steps.
    encoded += np.random.default_rng(3).random(encoded.shape) - 0.5
    Image.fromarray(np.clip(encoded + 0.5, 0, 255).astype("uint8")).save(TARGET, quality=94, subsampling=0)
    print(f"{TARGET.name}: {size} px, mean linear colour above the horizon {picture.reshape(-1, 3)[directions[:, 1] > 0].mean(0).round(3)}")


if __name__ == "__main__":
    main()
