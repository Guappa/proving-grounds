"""python tools/craft/stungun_build.py [look.blend]: the stun gun's FBX and maps. Needs bpy and numpy.

With a .blend named, it only saves the drawn gun there. PhaserGun.cs joins the scene's three meshes from the FBX when their files in Meshes are gone."""
import sys
from pathlib import Path

import bpy
import numpy

HERE = Path(__file__).resolve().parent
sys.path.append(str(HERE))
import paints
import stungun

PROJECT = HERE.parent.parent
MODEL = PROJECT / "Assets/TestField/Models/Weapons/Ranged/PhaserGun.fbx"
TEXTURES = PROJECT / "Assets/TestField/Textures/Weapons/Ranged"
FONT = Path("Assets/ThirdParty/Roboto/Roboto-Medium.ttf")
MAP_SIZE = 1024
FLAT = (0.5, 0.5, 1.0)


def drawn(font=PROJECT / FONT):
    """The body, the trigger and the glass, in that order."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    looks = paints.all_paints()
    opaque, glass = stungun.draw(bpy.data.fonts.load(str(font)))
    parts = [model.finish(looks) for model in [*opaque, glass]]
    total = sum(len(part.data.polygons) for part in parts)
    if total > stungun.TRIANGLES:
        sys.exit(f"The stun gun has {total} triangles, over its limit of {stungun.TRIANGLES}: lower a part's sides or steps in stungun.py.")
    return parts


def painted(parts):
    body, trigger, glass = parts
    for folder in (MODEL.parent, TEXTURES):
        folder.mkdir(parents=True, exist_ok=True)
    paints.unwrap([body, trigger], paints.UNWRAP_ANGLE)
    glass.data.uv_layers.new(name=paints.ATLAS_UV)
    glass.hide_render = True
    # Apart from each other, so neither shades the other.
    trigger.location.x = 10
    bpy.context.view_layer.update()
    paints.bake([body, trigger], TEXTURES, stungun.NAME, MAP_SIZE)
    trigger.location.x = 0
    paints.save(TEXTURES / f"{stungun.NAME}Normal.png", numpy.full((8, 8, 3), FLAT, dtype=numpy.float32))
    finish = paints.finished(TEXTURES, stungun.NAME)
    for part in (body, trigger):
        part.data.materials.clear()
        part.data.materials.append(finish)
        part.data.polygons.foreach_set("material_index", [0] * len(part.data.polygons))
    glass.data.materials[0].name = "PhaserGlass"
    glass.hide_render = False
    bpy.context.view_layer.update()


def export(parts):
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(MODEL), use_selection=True, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="OFF", path_mode="STRIP", embed_textures=False)


if __name__ == "__main__":
    gun = drawn()
    if len(sys.argv) > 1:
        bpy.ops.wm.save_as_mainfile(filepath=str(Path(sys.argv[1]).resolve()))
    else:
        painted(gun)
        export(gun)
