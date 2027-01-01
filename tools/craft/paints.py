"""The craft's paints, and baking them with soft shading into the maps Unity reads. The baking follows unity-assets' phaser-gun/bake.py."""
import bpy
import numpy

from shapes import FLAT_UV

ATLAS_UV = "UVMap"
MARGIN = 3
UNWRAP_ANGLE = 1.05
SHADING = 0.75
# Lettering and screens are read from near by, so they get more of the texture than their size would give them.
SHARE = {"ink": 1.6, "letters": 1.6, "hidden": 0.4, "liner": 0.7}

# base colour (sRGB), metal, roughness, glow (sRGB)
PAINTS = {
    "shell": ((0.86, 0.87, 0.86), 0.0, 0.32, None),
    "frame": ((0.19, 0.24, 0.30), 0.35, 0.45, None),
    "liner": ((0.15, 0.18, 0.22), 0.0, 0.75, None),
    "hidden": ((0.09, 0.11, 0.14), 0.0, 0.8, None),
    "accent": ((0.96, 0.60, 0.10), 0.0, 0.38, None),
    "rubber": ((0.075, 0.08, 0.09), 0.0, 0.85, None),
    "cushion": ((0.20, 0.25, 0.31), 0.0, 0.9, None),
    "steel": ((0.72, 0.74, 0.76), 0.5, 0.34, None),
    "hole": ((0.015, 0.017, 0.02), 0.0, 0.95, None),
    "ink": ((0.10, 0.12, 0.15), 0.0, 0.6, None),
    "letters": ((0.88, 0.89, 0.88), 0.0, 0.5, None),
    "glow": ((0.55, 0.95, 0.90), 0.0, 0.3, (0.25, 1.0, 0.88)),
    "violet": ((0.80, 0.62, 1.0), 0.0, 0.3, (0.62, 0.30, 1.0)),
    "violet-film": ((0.30, 0.12, 0.50), 0.0, 0.3, (0.30, 0.10, 0.62)),
    "grow": ((0.78, 0.98, 0.45), 0.0, 0.3, (0.55, 1.0, 0.12)),
    "shrink": ((0.50, 0.68, 1.0), 0.0, 0.3, (0.16, 0.40, 1.0)),
    "unlit": ((0.10, 0.25, 0.26), 0.0, 0.3, (0.03, 0.13, 0.13)),
    "film": ((0.08, 0.36, 0.36), 0.0, 0.3, (0.05, 0.42, 0.40)),
    "halo": ((0.20, 0.55, 0.52), 0.0, 0.3, (0.08, 0.55, 0.50)),
    "ice": ((0.60, 0.86, 0.94), 0.0, 0.12, (0.05, 0.22, 0.27)),
    "core": ((0.62, 0.95, 0.96), 0.0, 0.12, (0.16, 0.72, 0.72)),
    "screen": ((0.03, 0.09, 0.10), 0.0, 0.2, (0.02, 0.16, 0.16)),
}
GLASS = "CraftGlass"


def linear(colour):
    return tuple(part / 12.92 if part <= 0.04045 else ((part + 0.055) / 1.055) ** 2.4 for part in colour)


def material(name, base, metal, rough, glow):
    made = bpy.data.materials.new(name)
    made.use_nodes = True
    surface = made.node_tree.nodes["Principled BSDF"]
    surface.inputs["Base Color"].default_value = (*linear(base), 1)
    surface.inputs["Metallic"].default_value = metal
    surface.inputs["Roughness"].default_value = rough
    surface.inputs["Emission Color"].default_value = (*(linear(glow) if glow else (0, 0, 0)), 1)
    surface.inputs["Emission Strength"].default_value = 1
    return made


def all_paints():
    made = {name: material(name, *looks) for name, looks in PAINTS.items()}
    made[GLASS] = material(GLASS, (0.35, 0.62, 0.66), 0.0, 0.05, None)
    made[GLASS].node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = 0.3
    return made


def unwrap(parts, angle):
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.data.uv_layers.new(name=ATLAS_UV).active = True
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=angle, island_margin=0.0, area_weight=0.6, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    for part in parts:
        flat = part.data.uv_layers.get(FLAT_UV)
        if not flat:
            continue
        layer = part.data.uv_layers[ATLAS_UV].uv
        for corner, place in enumerate(flat.uv):
            if place.vector.x >= 0:
                layer[corner].vector = place.vector
        part.data.uv_layers.remove(flat)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale()
    bpy.ops.object.mode_set(mode="OBJECT")
    for part in parts:
        layer = part.data.uv_layers[ATLAS_UV].uv
        for face in part.data.polygons:
            share = SHARE.get(part.data.materials[face.material_index].name, 1)
            for corner in face.loop_indices:
                layer[corner].vector = layer[corner].vector * share
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method="FRACTION", margin=0.007, shape_method="CONCAVE")
    bpy.ops.object.mode_set(mode="OBJECT")


def bake(parts, folder, name, size):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.world = scene.world or bpy.data.worlds.new("World")
    materials = {slot for part in parts for slot in part.data.materials}
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]

    def run(kind, samples):
        image = bpy.data.images.new(kind, size, size, float_buffer=True, is_data=True)
        for found in materials:
            nodes = found.node_tree.nodes
            target = nodes.get("BakeTarget") or nodes.new("ShaderNodeTexImage")
            target.name, target.image = "BakeTarget", image
            nodes.active = target
        scene.cycles.samples = samples
        bpy.ops.object.bake(type=kind, margin=MARGIN, use_clear=True)
        values = numpy.empty(size * size * 4, dtype=numpy.float32)
        image.pixels.foreach_get(values)
        bpy.data.images.remove(image)
        return values.reshape(size, size, 4)[:, :, :3]

    def shown(pick):
        kept = {}
        for found in materials:
            surface = found.node_tree.nodes["Principled BSDF"].inputs
            kept[found] = tuple(surface["Emission Color"].default_value)
            surface["Emission Color"].default_value = pick(surface)
        values = run("EMIT", 4)
        for found, colour in kept.items():
            found.node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value = colour
        return values

    def grey(socket):
        return lambda surface: (*[surface[socket].default_value] * 3, 1)
    glow = run("EMIT", 4)
    colour = shown(lambda surface: tuple(surface["Base Color"].default_value))
    rough, metal = shown(grey("Roughness")), shown(grey("Metallic"))
    # A small reach shades joints and recesses without darkening all that faces the ground.
    scene.world.light_settings.distance = 0.35
    shade = run("AO", 64)
    colour = colour * (1 - SHADING * (1 - shade))
    save(folder / f"{name}BaseColor.png", to_srgb(colour))
    save(folder / f"{name}Emission.png", to_srgb(glow))
    save(folder / f"{name}MetallicSmoothness.png", metal, 1 - rough[:, :, 0])


def to_srgb(values):
    values = numpy.clip(values, 0, 1)
    return numpy.where(values <= 0.0031308, values * 12.92, 1.055 * values ** (1 / 2.4) - 0.055)


def save(path, colour, alpha=None):
    size = colour.shape[0]
    image = bpy.data.images.new(path.stem, size, size, alpha=alpha is not None, is_data=True)
    image.alpha_mode = "CHANNEL_PACKED"
    pixels = numpy.dstack((colour, numpy.ones((size, size), dtype=numpy.float32) if alpha is None else alpha))
    image.pixels.foreach_set(numpy.clip(pixels, 0, 1).astype(numpy.float32).ravel())
    image.filepath_raw, image.file_format = str(path), "PNG"
    image.save()


def finished(folder, name):
    made = bpy.data.materials.new(name)
    made.use_nodes = True
    tree = made.node_tree
    surface = tree.nodes["Principled BSDF"]

    def texture(kind, is_data=False):
        node = tree.nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(str(folder / f"{name}{kind}.png"))
        if is_data:
            node.image.colorspace_settings.name, node.image.alpha_mode = "Non-Color", "CHANNEL_PACKED"
        return node
    tree.links.new(texture("BaseColor").outputs[0], surface.inputs["Base Color"])
    tree.links.new(texture("Emission").outputs[0], surface.inputs["Emission Color"])
    surface.inputs["Emission Strength"].default_value = 1.5
    shine = texture("MetallicSmoothness", True)
    tree.links.new(shine.outputs[0], surface.inputs["Metallic"])
    rough = tree.nodes.new("ShaderNodeMath")
    rough.operation, rough.inputs[0].default_value = "SUBTRACT", 1
    tree.links.new(shine.outputs["Alpha"], rough.inputs[1])
    tree.links.new(rough.outputs[0], surface.inputs["Roughness"])
    return made
