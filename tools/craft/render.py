# blender -b --factory-startup --python tools/craft/render.py -- <craft .blend> <out folder> [view ...] [frost=0..1] [size=grow|shrink]: review pictures before anything goes into Unity
import sys
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import resizer
from shapes import to_blender

# where from, looked at (Unity's axes, metres), lens
VIEWS = {
    "front": ((-2.6, 1.7, 2.9), (0, 0.62, 0.05), 45),
    "side": ((-4.6, 0.95, 0.0), (0, 0.75, 0), 50),
    "rear": ((2.5, 1.8, -2.9), (0, 0.62, -0.05), 45),
    "top": ((-0.01, 4.2, -0.6), (0, 0.3, 0), 45),
    "rider": ((0, 1.4, -0.28), (0, 0.85, 0.75), 18),
    "cockpit": ((-0.75, 1.75, -0.95), (0, 0.65, 0.2), 32),
    "nose": ((-0.9, 0.95, 1.75), (0, 0.45, 0.75), 45),
    "jets": ((-0.35, 0.45, -1.75), (0, 0.24, -1.1), 45),
    "stern": ((-0.9, 0.9, -1.95), (0, 0.45, -0.8), 45),
    "seat-back": ((0.9, 1.3, -1.3), (0, 0.85, -0.62), 50),
    "arms": ((0.6, -0.1, -0.95), (0.25, 0.27, -0.45), 75),
    "tail": ((0.75, 1.35, -1.75), (0, 0.4, -0.8), 50),
    "tail-side": ((1.6, 0.4, -0.85), (0.1, 0.34, -0.75), 70),
    "under": ((0.5, -1.7, -0.5), (0, 0.25, 0), 38),
    "under-tail": ((0.6, -0.25, -1.6), (0, 0.3, -0.75), 50),
    "under-nose": ((-0.6, -0.25, 1.6), (0, 0.3, 0.75), 50),
    "ahead": ((0, 1.2, 2.5), (0, 0.75, 0.5), 75),
    "ahead-standing": ((0, 1.65, 2.5), (0, 0.75, 0.5), 75),
    "corner-left": ((-1.5, 1.2, 1.9), (0, 0.75, 0.5), 60),
    "corner-right": ((1.5, 1.65, 1.9), (0, 0.75, 0.5), 60),
    "catch": ((0.1, 0.95, 1.05), (0, 0.79, 0.65), 50),
    "catch-side": ((0.5, 0.86, 0.75), (0, 0.78, 0.65), 60),
    "dash-left": ((-0.65, 1.3, 1.05), (-0.15, 0.74, 0.5), 50),
    "dash-right": ((0.65, 1.3, 1.05), (0.15, 0.74, 0.5), 50),
    "dash-seam": ((-0.75, 0.85, 0.75), (-0.22, 0.73, 0.53), 70),
    "reins-rider": ((0.05, 0.33, -0.33), (0, 0.035, 0.02), 45),
    "reins-front": ((-0.27, 0.2, 0.36), (0, 0.03, 0.03), 52),
    "reins-side": ((-0.5, 0.06, 0.03), (0, 0.027, 0.03), 58),
    "reins-back": ((0.25, 0.18, -0.26), (0, 0.035, 0.015), 48),
    "reins-nose": ((0.13, 0.19, 0.28), (0, 0.085, 0.07), 60),
    "resizer-side": ((-0.56, 0.09, 0.03), (0, 0.045, 0.03), 58),
    "resizer-front": ((-0.3, 0.2, 0.42), (0, 0.05, 0.04), 58),
    "resizer-hand": ((0.1, 0.3, -0.36), (0, 0.075, 0.03), 52),
    "resizer-back": ((0.0, 0.17, -0.42), (0, 0.075, 0.0), 75),
    "resizer-top": ((-0.16, 0.36, -0.12), (0, 0.09, 0.02), 62),
    "doorway-pair": ((-0.4, 1.6, 6.6), (1.4, 1.1, 0.2), 32),
    "doorway-side": ((-2.9, 1.6, 2.7), (0, 1.1, 0.2), 32),
    "doorway-foot": ((-1.1, 1.0, 1.7), (-0.55, 0.2, 0.3), 40),
}


def lamp(spot, size, power):
    data = bpy.data.lights.new("Light", "AREA")
    data.size, data.energy = size, power
    holder = bpy.data.objects.new("Light", data)
    holder.location = to_blender(spot)
    holder.rotation_euler = (-holder.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.collection.objects.link(holder)


def set_size(size):
    """The Resizer as its graph sets it: one mode's lamps are lit, and the horn stands open or folded."""
    for mode in ("Grow", "Shrink"):
        lamp_part = bpy.data.objects.get("ResizerLamp" + mode)
        if lamp_part:
            lamp_part.hide_render = mode.lower() != size
    for name, folded in resizer.FOLDED.items():
        part = bpy.data.objects.get(name)
        if part and size == "shrink":
            part.location = to_blender((0, 0, folded))


def main(blend, out, names, frost, size):
    bpy.ops.wm.open_mainfile(filepath=str(blend))
    scene = bpy.context.scene
    world = scene.world = bpy.data.worlds.new("Stage")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.42, 0.47, 0.55, 1)
    axle = bpy.data.objects.get("HillCartAxle")
    if axle:
        for along in (0.42, -0.42):
            copy = axle.copy()
            copy.location = to_blender((0, 0.16, along))
            scene.collection.objects.link(copy)
        axle.hide_render = True
    second = bpy.data.objects.get("LatchkeyDoorwayTwo")
    if second:
        second.location = to_blender((2.8, 0, 0))
    creep = bpy.data.materials.get("FrostCreep")
    if creep:
        creep.node_tree.nodes["Cutoff"].inputs[1].default_value = 1 - frost
    set_size(size)
    lamp((-3, 4, 3), 1.5, 260)
    lamp((3, 3, -3), 2.5, 120)
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 24
    scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x, scene.render.resolution_y = 1100, 800
    camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    camera.data.clip_start = 0.02
    scene.collection.objects.link(camera)
    scene.camera = camera
    for name in names or [view for view in VIEWS if not view.startswith(("reins-", "doorway-", "resizer-"))]:
        spot, target, lens = VIEWS[name]
        camera.location = to_blender(spot)
        camera.rotation_euler = (to_blender(target) - camera.location).to_track_quat("-Z", "Y").to_euler()
        camera.data.lens = lens
        scene.render.filepath = str(out / f"{name}.jpg")
        scene.render.image_settings.file_format = "JPEG"
        bpy.ops.render.render(write_still=True)


arguments = sys.argv[sys.argv.index("--") + 1:]
settings = dict(argument.split("=") for argument in arguments[2:] if "=" in argument)
views = [argument for argument in arguments[2:] if "=" not in argument]
main(Path(arguments[0]).resolve(), Path(arguments[1]).resolve(), views, float(settings.get("frost", 0)), settings.get("size", "grow"))
