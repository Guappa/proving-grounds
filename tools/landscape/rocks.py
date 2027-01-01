"""Models the landscape test's rocks and paints their cracks and soft shade into one texture per set:
blender -b --factory-startup --python tools/landscape/rocks.py -- outcrop
blender -b --factory-startup --python tools/landscape/rocks.py -- boulders

Each rock is sculpted fine by script, reduced to the mesh that ships, and its colour is baked from the fine one.
"""
import random
import sys
from pathlib import Path

import bpy
from mathutils import Vector, noise

ROOT = Path(__file__).resolve().parents[2]
TEXTURES, MODELS = ROOT / "Assets/TestField/Landscape/Textures", ROOT / "Assets/TestField/Landscape/Models"
SIZE = 1024
# name: size in metres (long, deep, tall), triangles that ship, seed, planes that cut it
SETS = {
    "outcrop": [("Outcrop", (17.0, 5.4, 9.4), 11000, 4, 0)],
    "boulders": [("BoulderA", (2.7, 2.1, 1.9), 1500, 11, 17), ("BoulderB", (1.9, 1.5, 1.1), 900, 27, 15), ("StoneA", (0.85, 0.65, 0.5), 190, 31, 12), ("StoneB", (0.6, 0.55, 0.34), 140, 47, 11)],
}


def ridged(place, octaves):
    return noise.fractal(place, 1.0, 2.1, octaves, noise_basis="PERLIN_ORIGINAL")


def cut_by_planes(points, planes):
    for normal, reach in planes:
        for index, point in enumerate(points):
            over = point.dot(normal) - reach
            if over > 0:
                points[index] = point - normal * over * 0.94
    return points


def boulder(points, size, seed, cuts):
    dice = random.Random(seed)
    planes = []
    for _ in range(cuts):
        normal = Vector((dice.gauss(0, 1), dice.gauss(0, 1), dice.gauss(0, 0.8))).normalized()
        planes.append((normal, dice.uniform(0.62, 0.9)))
    # Cut square too, so no two planes can leave a spike between them.
    planes += [(Vector(axis), dice.uniform(0.80, 0.90)) for axis in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1))]
    shift = Vector((seed * 3.1, seed * 1.7, seed * 0.9))
    points = cut_by_planes(points, planes)
    shaped = []
    for point in points:
        rough = 0.055 * ridged(point * 1.6 + shift, 4) + 0.018 * ridged(point * 6 + shift, 4)
        near = noise.voronoi(point * 0.95 + shift * 0.7 + Vector((ridged(point * 2 + shift, 3), ridged(point * 2 - shift, 3), 0)) * 0.12)[0]
        crack = max(0.0, 1 - (near[1] - near[0]) / 0.035) * 0.014
        shaped.append(point * (1 + rough - crack))
    return [Vector((point.x * size[0] / 2, point.y * size[1] / 2, point.z * size[2] / 2)) for point in shaped]


def outcrop(points, size, seed):
    """Upright blocks of different depths and heights, broken by joints and level beds, all one surface."""
    shift = Vector((seed * 5.3, seed * 2.9, seed * 7.1))
    shaped = []
    for point in points:
        # Pushing the round shape toward a box gives an upright face with a rounded top and ends.
        largest = max(abs(point.x), abs(point.y), abs(point.z))
        boxy = point.lerp(point / largest, 0.62)
        place = Vector((boxy.x * size[0] / 2, boxy.y * size[1] / 2, boxy.z * size[2] / 2))
        outward = Vector((point.x * 0.35, point.y, point.z * 0.55)).normalized()
        warp = Vector((ridged(place * 0.35 + shift, 3), ridged(place * 0.35 - shift, 3), 0.35 * ridged(place * 0.3 + shift * 2, 3))) * 0.8
        joints = Vector((place.x * 0.42, place.y * 0.30, place.z * 0.30)) + warp * 0.36 + shift
        near, spots = noise.voronoi(joints)
        block = noise.cell(spots[0] * 7.3) if spots else 0
        small = Vector((place.x * 1.15, place.y * 0.9, place.z * 1.5)) + warp * 0.6 + shift
        small_near, small_spots = noise.voronoi(small)
        small_block = noise.cell(small_spots[0] * 5.1)
        gap = max(0.0, 1 - (near[1] - near[0]) / 0.10)
        # A block eases back to the common face at its joints; a sheer step would stretch into spikes.
        eased = min(1.0, (near[1] - near[0]) / 0.16)
        eased = eased * eased * (3 - 2 * eased)
        small_gap = max(0.0, 1 - (small_near[1] - small_near[0]) / 0.07)
        bed = place.z * 1.25 + 0.5 * ridged(place * 0.22 + shift, 3)
        ledge = (bed % 1.0) ** 5
        push = 1.0 * (block - 0.35) * eased + 0.34 * (small_block - 0.5) * min(1.0, (small_near[1] - small_near[0]) / 0.09) - 0.42 * gap ** 1.5 - 0.15 * small_gap - 0.20 * ledge
        push += 0.22 * ridged(place * 0.45 + shift, 4) + 0.055 * ridged(place * 2.3 + shift, 5)
        tall = 0.75 * ridged(Vector((place.x * 0.16, 3.7, seed)), 2) + 0.30 * (block - 0.5) * eased
        place = place + outward * push
        if point.z > 0:
            place.z += tall * point.z
        shaped.append(place)
    return shaped


def fine_mesh(name, size, seed, cuts, subdivisions):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=1)
    rock = bpy.context.object
    rock.name = name + "Fine"
    points = [vertex.co.copy() for vertex in rock.data.vertices]
    points = boulder(points, size, seed, cuts) if cuts else outcrop(points, size, seed)
    rock.data.vertices.foreach_set("co", [channel for point in points for channel in point])
    rock.data.shade_smooth()
    rock.data.update()
    return rock


def shipping_mesh(fine, name, triangles, keep_above):
    low = fine.copy()
    low.data = fine.data.copy()
    low.name = low.data.name = name
    bpy.context.collection.objects.link(low)
    bpy.ops.object.select_all(action="DESELECT")
    low.select_set(True)
    bpy.context.view_layer.objects.active = low
    reduce = low.modifiers.new("Reduce", "DECIMATE")
    reduce.ratio = triangles / len(low.data.polygons)
    bpy.ops.object.modifier_apply(modifier=reduce.name)
    if keep_above is not None:
        # The part that stays underground is never seen, so it takes neither triangles nor texture.
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.bisect(plane_co=(0, 0, keep_above), plane_no=(0, 0, 1), clear_inner=True)
        bpy.ops.object.mode_set(mode="OBJECT")
    low.data.shade_smooth()
    return low


def unwrap(rocks):
    bpy.ops.object.select_all(action="DESELECT")
    for rock in rocks:
        rock.select_set(True)
    bpy.context.view_layer.objects.active = rocks[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=0.8, island_margin=0.004)
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(margin=0.004)
    bpy.ops.object.mode_set(mode="OBJECT")


def stone_paint(scale):
    """A glowing material, so the bake writes exactly the painted colour: stone tones, dark cracks, moss where it lies flat."""
    material = bpy.data.materials.new("Paint")
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    nodes.clear()

    def add(kind, **values):
        node = nodes.new(kind)
        for key, value in values.items():
            node.inputs[key].default_value = value
        return node

    def ramp(source, stops):
        node = nodes.new("ShaderNodeValToRGB")
        while len(node.color_ramp.elements) < len(stops):
            node.color_ramp.elements.new(0.5)
        for element, (place, colour) in zip(node.color_ramp.elements, stops):
            element.position, element.color = place, (*colour, 1) if len(colour) == 3 else colour
        links.new(source, node.inputs[0])
        return node.outputs[0]

    def blend(kind, share, first, second):
        node = nodes.new("ShaderNodeMix")
        node.data_type, node.blend_type = "RGBA", kind
        for socket, value in ((node.inputs[0], share), (node.inputs[6], first), (node.inputs[7], second)):
            if hasattr(value, "links"):
                links.new(value, socket)
            else:
                socket.default_value = value
        return node.outputs[2]

    where = nodes.new("ShaderNodeNewGeometry")
    broad, fine = add("ShaderNodeTexNoise", Scale=0.55 * scale, Detail=6.0), add("ShaderNodeTexNoise", Scale=7.0 * scale, Detail=9.0, Roughness=0.68)
    for texture in (broad, fine):
        links.new(where.outputs["Position"], texture.inputs["Vector"])
    base = ramp(broad.outputs[0], [(0.32, (0.150, 0.140, 0.122)), (0.50, (0.230, 0.216, 0.190)), (0.62, (0.285, 0.255, 0.210)), (0.74, (0.200, 0.192, 0.175))])
    base = blend("MULTIPLY", 1.0, base, ramp(fine.outputs[0], [(0.30, (0.62, 0.62, 0.62)), (0.52, (1.0, 1.0, 1.0)), (0.72, (1.28, 1.26, 1.22))]))
    edges = ramp(where.outputs["Pointiness"], [(0.44, (0.40, 0.39, 0.37)), (0.495, (0.95, 0.95, 0.95)), (0.53, (1.18, 1.17, 1.14))])
    base = blend("MULTIPLY", 1.0, base, edges)
    for size, depth in ((0.9, 0.35), (2.6, 0.55)):
        bend = nodes.new("ShaderNodeVectorMath")
        bend.operation = "MULTIPLY_ADD"
        links.new(fine.outputs["Color"], bend.inputs[0])
        bend.inputs[1].default_value = (0.22 / size, 0.22 / size, 0.22 / size)
        links.new(where.outputs["Position"], bend.inputs[2])
        cracks = add("ShaderNodeTexVoronoi", Scale=size * scale)
        cracks.feature = "DISTANCE_TO_EDGE"
        links.new(bend.outputs[0], cracks.inputs["Vector"])
        base = blend("MULTIPLY", 1.0, base, ramp(cracks.outputs[0], [(0.0, (depth, depth, depth)), (0.035, (1.0, 1.0, 1.0))]))
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(where.outputs["Normal"], split.inputs[0])
    flat = ramp(split.outputs["Z"], [(0.62, (0, 0, 0)), (0.88, (1, 1, 1))])
    patches = ramp(broad.outputs[0], [(0.44, (0, 0, 0)), (0.58, (0.85, 0.85, 0.85))])
    base = blend("MIX", blend("MULTIPLY", 1.0, flat, patches), base, blend("MULTIPLY", 1.0, (0.085, 0.108, 0.034, 1), ramp(fine.outputs[0], [(0.3, (0.6, 0.6, 0.6)), (0.7, (1.4, 1.4, 1.4))])))
    for reach in (0.16, 0.9):
        hollow = nodes.new("ShaderNodeAmbientOcclusion")
        hollow.samples, hollow.only_local = 8, True
        hollow.inputs["Distance"].default_value = reach / scale ** 0.5
        base = blend("MULTIPLY", 1.0, base, ramp(hollow.outputs["AO"], [(0.15, (0.30, 0.30, 0.32)), (0.80, (1.0, 1.0, 1.0))]))
    glow, finish = nodes.new("ShaderNodeEmission"), nodes.new("ShaderNodeOutputMaterial")
    links.new(base, glow.inputs["Color"])
    links.new(glow.outputs[0], finish.inputs["Surface"])
    return material


def bake(pairs, texture):
    image = bpy.data.images.new(texture, SIZE, SIZE)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    settings = bpy.context.preferences.addons["cycles"].preferences
    settings.compute_device_type = "OPTIX"
    settings.get_devices()
    for device in settings.devices:
        device.use = device.type == "OPTIX"
    if any(device.use for device in settings.devices):
        scene.cycles.device = "GPU"
    scene.cycles.samples = 24
    scene.render.bake.margin = 10
    for index, (fine, low, reach) in enumerate(pairs):
        low.data.materials.clear()
        holder = bpy.data.materials.new(low.name)
        holder.use_nodes = True
        node = holder.node_tree.nodes.new("ShaderNodeTexImage")
        node.image = image
        holder.node_tree.nodes.active = node
        low.data.materials.append(holder)
        for other in bpy.context.scene.objects:
            other.hide_render = other not in (fine, low)
        bpy.ops.object.select_all(action="DESELECT")
        fine.select_set(True)
        low.select_set(True)
        bpy.context.view_layer.objects.active = low
        bpy.ops.object.bake(type="EMIT", use_selected_to_active=True, cage_extrusion=reach, max_ray_distance=reach * 2.5, use_clear=index == 0, margin=10)
    image.filepath_raw, image.file_format = str(TEXTURES / f"{texture}.png"), "PNG"
    image.save()


def main():
    which = sys.argv[sys.argv.index("--") + 1]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    large = which == "outcrop"
    pairs = []
    for name, size, triangles, seed, cuts in SETS[which]:
        fine = fine_mesh(name, size, seed, cuts, 7)
        fine.data.materials.append(stone_paint(1.0 if large else 2.2))
        low = shipping_mesh(fine, name, triangles, -1.4 if large else -size[2] * 0.36)
        pairs.append((fine, low, 0.16 if large else 0.05 * size[2]))
    rocks = [low for _, low, _ in pairs]
    unwrap(rocks)
    bake(pairs, "Outcrop" if large else "Boulders")
    shared = bpy.data.materials.new("Outcrop" if large else "Boulders")
    for low in rocks:
        low.data.materials.clear()
        low.data.materials.append(shared)
        bpy.ops.object.select_all(action="DESELECT")
        low.select_set(True)
        bpy.context.view_layer.objects.active = low
        bpy.ops.object.modifier_add(type="TRIANGULATE")
        bpy.ops.export_scene.fbx(filepath=str(MODELS / f"{low.name}.fbx"), use_selection=True, apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True, mesh_smooth_type="OFF", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False)
        print("ROCK", low.name, sum(len(face.vertices) - 2 for face in low.data.polygons), "triangles,", [round(side, 2) for side in low.dimensions], "m")


main()
