# blender -b --factory-startup --python tools/craft/build.py -- <boat|cart|toytrain> <review folder> [quick|spots|far]: the craft's FBX and maps, and a .blend for the review pictures; quick leaves the maps and the project alone, spots writes only where Unity places things on the craft, far makes the simple model for a distance from the finished FBX
import importlib
import json
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import paints

PROJECT = HERE.parent.parent
MODELS, TEXTURES = PROJECT / "Assets/TestField/Models/Vehicles", PROJECT / "Assets/TestField/Textures/Vehicles"
FONT = PROJECT / "Assets/ThirdParty/Roboto/Roboto-Medium.ttf"
MAP_SIZE = 1024


def triangles(part):
    return sum(len(face.vertices) - 2 for face in part.data.polygons)


def export(parts, path):
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="OFF", path_mode="STRIP", embed_textures=False)


def write_spots(craft):
    """Read by CraftSpots.cs: each spot and the way it faces, in the craft's own space."""
    def point(values):
        return dict(zip("xyz", (round(value, 5) for value in values)))

    kinds = {kind: [{"at": point(at), "way": point(way), "radius": radius} for at, way, radius in found] for kind, found in craft.spots().items()}
    (MODELS / f"{craft.NAME}Spots.json").write_text(json.dumps(kinds, indent=2) + "\n", encoding="utf-8")


def write_far(craft):
    """The craft as few parts with few triangles, on the same maps."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(MODELS / f"{craft.NAME}.fbx"))
    models = {part.data.name.split(".")[0]: part for part in bpy.context.scene.objects if part.type == "MESH"}
    shapes = [far_shape(models, name, parts, craft.FAR_TRIANGLES) for name, parts in craft.FAR_PARTS.items()]
    export(shapes, MODELS / f"{craft.NAME}Far.fbx")
    for far in shapes:
        print("CRAFT", far.name, triangles(far), "triangles", [round(size, 2) for size in far.dimensions])


def far_shape(models, name, parts, limit):
    placed = []
    for model, (across, up, along) in parts:
        part = models[model].copy()
        part.data = part.data.copy()
        part.location += Vector((-across, -along, up))
        bpy.context.collection.objects.link(part)
        placed.append(part)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    for part in placed:
        part.select_set(True)
    far = bpy.context.view_layer.objects.active = placed[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(placed) > 1:
        bpy.ops.object.join()
    far.name = far.data.name = name
    fewer = far.modifiers.new("Fewer", "DECIMATE")
    fewer.ratio, fewer.use_collapse_triangulate = limit / triangles(far), True
    bpy.ops.object.modifier_apply(modifier="Fewer")
    return far


def main(which, review, quick):
    craft = importlib.import_module(which)
    review.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    looks = paints.all_paints()
    opaque, glass = craft.draw(bpy.data.fonts.load(str(FONT)))
    opaque = [model.finish(looks) for model in opaque]
    parts = opaque + ([glass.finish(looks)] if glass else [])
    counts = {part.name: triangles(part) for part in parts}
    if not quick:
        for folder in (MODELS, TEXTURES):
            folder.mkdir(parents=True, exist_ok=True)
        paints.unwrap(opaque, getattr(craft, "UNWRAP_ANGLE", paints.UNWRAP_ANGLE))
        for part in parts[len(opaque):]:
            part.hide_render = True
        # Side by side, so no part shades another it only shares a zero with.
        for index, part in enumerate(opaque):
            part.location.x = index * 10
        bpy.context.view_layer.update()
        paints.bake(opaque, TEXTURES, craft.NAME, MAP_SIZE)
        for part in opaque:
            part.location.x = 0
        bpy.context.view_layer.update()
        baked = paints.finished(TEXTURES, craft.NAME)
        for part in opaque:
            part.data.materials.clear()
            part.data.materials.append(baked)
            part.data.polygons.foreach_set("material_index", [0] * len(part.data.polygons))
        for part in parts:
            part.hide_render = False
            # Shading is baked at the size it was drawn, so its reach fits the riders.
            part.data.transform(Matrix.Scale(getattr(craft, "SCALE", 1), 4))
        export(parts, MODELS / f"{craft.NAME}.fbx")
        if hasattr(craft, "spots"):
            write_spots(craft)
    bpy.ops.wm.save_as_mainfile(filepath=str(review / f"{craft.NAME}.blend"))
    total = sum(counts.values())
    print("CRAFT", craft.NAME, total, "triangles", counts)
    if total > craft.TRIANGLES:
        sys.exit(f"{craft.NAME} has {total} triangles, over its limit of {craft.TRIANGLES}: lower a part's sides or steps.")


arguments = sys.argv[sys.argv.index("--") + 1:]
if "spots" in arguments[2:]:
    write_spots(importlib.import_module(arguments[0]))
elif "far" in arguments[2:]:
    write_far(importlib.import_module(arguments[0]))
else:
    main(arguments[0], Path(arguments[1]).resolve(), "quick" in arguments[2:])
