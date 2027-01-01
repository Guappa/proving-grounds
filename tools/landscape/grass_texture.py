"""Renders Grass.png, a repeating patch of modelled grass seen from above with its height in alpha:
blender -b --factory-startup --python tools/landscape/grass_texture.py
"""
import math
import random
from pathlib import Path

import bpy
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
TARGET = ROOT / "Assets/TestField/Landscape/Textures/Grass.png"
SCRATCH = ROOT / ".scratch/landscape"
SIZE, METRES = 1024, 1.6
BLADES, TALLEST = 15000, 0.11
CAMERA_HEIGHT = 2.0
# The colour the far ground starts in (NEAR_GRASS in ground_textures.py), which the grass is brightened to on average.
AVERAGE = np.array((100, 111, 54)) / 255


def swell(x, y, seed):
    """Repeating soft waves across the patch, from -1 to 1."""
    dice = random.Random(seed)
    total = 0
    for _ in range(7):
        across, down, start = dice.randint(-3, 3), dice.randint(-3, 3), dice.random() * math.tau
        total += math.sin(math.tau * (across * x + down * y) / METRES + start)
    return total / 4


def blades():
    dice = random.Random(3)
    corners, faces, tones = [], [], []
    palette = [(0.085, 0.125, 0.022), (0.115, 0.155, 0.030), (0.150, 0.178, 0.042), (0.066, 0.100, 0.020), (0.235, 0.205, 0.085)]
    for _ in range(BLADES):
        x, y = dice.random() * METRES, dice.random() * METRES
        thick = 0.5 + 0.5 * swell(x, y, 1)
        length = TALLEST * dice.uniform(0.45, 1.0) * (0.72 + 0.4 * thick)
        turn, width, lean = dice.random() * math.tau, dice.uniform(0.0028, 0.0058), dice.uniform(0.35, 0.95)
        dry = dice.random() < 0.05 + 0.10 * max(0, -swell(x, y, 2))
        tone = palette[4] if dry else palette[dice.randrange(4)]
        light = dice.uniform(0.78, 1.2) * (1 + 0.10 * swell(x, y, 5))
        first = len(corners)
        steps = 4
        for step in range(steps + 1):
            share = step / steps
            out = length * lean * share ** 1.5
            up = length * math.sqrt(max(0.05, 1 - lean * lean)) * share * (1 - 0.3 * lean * share)
            half = width * (1 - share ** 2.2) * 0.5 + 0.0002
            for side in (-1, 1):
                corners.append((x + math.cos(turn) * out - math.sin(turn) * half * side, y + math.sin(turn) * out + math.cos(turn) * half * side, up))
            if step:
                at = first + step * 2
                faces.append((at - 2, at - 1, at + 1, at))
                tones.append([channel * light * (0.62 + 0.5 * share) for channel in tone])
    return corners, faces, tones


def painted(name):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    shader = nodes["Principled BSDF"]
    shader.inputs["Roughness"].default_value = 0.85
    shader.inputs["Specular IOR Level"].default_value = 0.15
    colour = nodes.new("ShaderNodeAttribute")
    colour.attribute_name = "Tone"
    links.new(colour.outputs["Color"], shader.inputs["Base Color"])
    return material


def make_mesh(name, corners, faces, tones, material):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(corners, [], faces)
    layer = mesh.color_attributes.new("Tone", "FLOAT_COLOR", "CORNER")
    values = []
    for face, tone in zip(mesh.polygons, tones):
        values.extend([*tone, 1.0] * face.loop_total)
    layer.data.foreach_set("color", values)
    mesh.materials.append(material)
    return mesh


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    material = painted("Painted")
    grass = make_mesh("Blades", *blades(), material)
    earth = make_mesh("Earth", [(-METRES, -METRES, 0), (2 * METRES, -METRES, 0), (2 * METRES, 2 * METRES, 0), (-METRES, 2 * METRES, 0)], [(0, 1, 2, 3)], [(0.055, 0.050, 0.022)], material)
    scene.collection.objects.link(bpy.data.objects.new("Earth", earth))
    for column in (-1, 0, 1):
        for row in (-1, 0, 1):
            copy = bpy.data.objects.new(f"Blades {column} {row}", grass)
            copy.location = (column * METRES, row * METRES, 0)
            scene.collection.objects.link(copy)

    world = bpy.data.worlds.new("Daylight")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (1, 1, 1, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 1.0
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy, sun.angle = 0.7, 0.9
    lamp = bpy.data.objects.new("Sun", sun)
    lamp.rotation_euler = (0.5, 0.3, 0)
    scene.collection.objects.link(lamp)

    lens = bpy.data.cameras.new("Above")
    lens.type, lens.ortho_scale = "ORTHO", METRES
    lens.clip_start, lens.clip_end = 0.1, 10
    camera = bpy.data.objects.new("Above", lens)
    camera.location = (METRES / 2, METRES / 2, CAMERA_HEIGHT)
    scene.collection.objects.link(camera)
    scene.camera = camera

    scene.render.engine = "CYCLES"
    use_graphics_card(scene)
    scene.cycles.samples = 64
    scene.cycles.use_denoising = False
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.render.filepath = str(SCRATCH / "grass.exr")
    scene.render.image_settings.file_format = "OPEN_EXR"
    bpy.ops.render.render(write_still=True)
    colour = read(scene.render.filepath)

    # Height comes from a second render, of a material that glows by how high it is.
    nodes, links = material.node_tree.nodes, material.node_tree.links
    place, split, scale, glow = (nodes.new(kind) for kind in ("ShaderNodeNewGeometry", "ShaderNodeSeparateXYZ", "ShaderNodeMath", "ShaderNodeEmission"))
    scale.operation, scale.inputs[1].default_value = "DIVIDE", TALLEST
    links.new(place.outputs["Position"], split.inputs[0])
    links.new(split.outputs["Z"], scale.inputs[0])
    links.new(scale.outputs[0], glow.inputs["Strength"])
    links.new(glow.outputs[0], nodes["Material Output"].inputs["Surface"])
    scene.cycles.samples = 32
    scene.render.filepath = str(SCRATCH / "grass_height.exr")
    bpy.ops.render.render(write_still=True)
    height = read(scene.render.filepath)[..., 0]

    linear = np.clip(colour[..., :3] * (AVERAGE ** 2.2 * 1.12 / colour[..., :3].reshape(-1, 3).mean(0)), 0, 1)
    encoded = np.where(linear <= 0.0031308, linear * 12.92, 1.055 * linear ** (1 / 2.4) - 0.055)
    finished = np.dstack([encoded, np.clip(height / np.percentile(height, 99.5), 0, 1)]).astype("float32")
    image = bpy.data.images.new("Grass", SIZE, SIZE, alpha=True)
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(finished.ravel())
    image.filepath_raw, image.file_format = str(TARGET), "PNG"
    image.save()
    print("GRASS average", (finished.reshape(-1, 4).mean(0) * 255).round())


def use_graphics_card(scene):
    settings = bpy.context.preferences.addons["cycles"].preferences
    settings.compute_device_type = "OPTIX"
    settings.get_devices()
    for device in settings.devices:
        device.use = device.type == "OPTIX"
    if any(device.use for device in settings.devices):
        scene.cycles.device = "GPU"


def read(path):
    image = bpy.data.images.load(path, check_existing=False)
    pixels = np.empty(SIZE * SIZE * 4, dtype="float32")
    image.pixels.foreach_get(pixels)
    return pixels.reshape(SIZE, SIZE, 4)


main()
