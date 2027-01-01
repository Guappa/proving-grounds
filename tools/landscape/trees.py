"""Models the land's oaks and bush, each at three distances:
blender -b --factory-startup --python tools/landscape/trees.py -- <design>   (OakA, OakB, OakC or Bush)
or "far" for the oaks as seen from afar, after the three oaks.

An oak's wood is one grown form with its own page of bark (oak_wood.py), its crown leafy twigs on cut-out cards all through: a solid middle
shows between them from below.
"""
import math
import random
import sys
from pathlib import Path

import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
from oak_wood import PAGE, grow_wood, plain_wood

ROOT = Path(__file__).resolve().parents[2]
MODELS, TEXTURES = ROOT / "Assets/TestField/Landscape/Models", ROOT / "Assets/TestField/Landscape/Textures"
# Must match LEAF_FOOT and BARK_TOP in ground_textures.py.
LEAF_FOOT, BARK_TOP = 0.375, 0.34
CARPET_WIDE, CELL_WIDE = 0.625, 0.1875
BARK_METRES, CARPET_METRES = 2.6, 1.0
DESIGNS = {
    "OakA": dict(seed=3, tall=8.2, trunk=2.3, thick=0.25, limbs=7, spread=3.1, clumps=46, clump=0.86, leaves=4700, wood=(6500, 3250, 650)),
    "OakB": dict(seed=8, tall=7.0, trunk=1.9, thick=0.20, limbs=6, spread=2.6, clumps=38, clump=0.78, leaves=3900, wood=(6000, 3000, 600)),
    "OakC": dict(seed=14, tall=9.6, trunk=3.3, thick=0.29, limbs=8, spread=2.9, clumps=50, clump=0.88, leaves=4900, wood=(6150, 3080, 615)),
    "Bush": dict(seed=21, clump=0.33),
}


def skeleton(design, dice):
    """Joints and the bones between them: a bent trunk, limbs leaving it at different heights, twigs into the crown."""
    joints, bones, tips = [(Vector((0, 0, -0.35)), design["thick"] * 1.5)], [], []
    lean = Vector((dice.uniform(-0.12, 0.12), dice.uniform(-0.12, 0.12), 0))

    def grow(start, end, thickness, parts, bend):
        previous, foot = start, joints[start][0]
        first = joints[start][1]
        for part in range(1, parts + 1):
            share = part / parts
            swing = Vector((dice.uniform(-bend, bend), dice.uniform(-bend, bend), dice.uniform(-bend, bend) * 0.4)) * math.sin(share * math.pi)
            joints.append((foot.lerp(end, share) + swing, first * 0.0 + (first + (thickness - first) * share)))
            bones.append((previous, len(joints) - 1))
            previous = len(joints) - 1
        return previous

    joints.append((Vector((0, 0, 0.12)), design["thick"] * 1.18))
    bones.append((0, 1))
    top = grow(1, Vector((0, 0, design["trunk"])) + lean * design["trunk"], design["thick"] * 0.8, 3, 0.05 * design["thick"] / 0.25)
    crown_foot = joints[top][0]
    leader = grow(top, crown_foot + Vector((lean.x, lean.y, (design["tall"] - design["trunk"]) * 0.62)), design["thick"] * 0.26, 4, 0.16 * design["spread"] / 2.6)
    tips.append(joints[leader][0])
    stations = [top, top + 1, top + 2, top + 3]
    for limb in range(design["limbs"]):
        turn = limb * 2.399 + dice.uniform(-0.3, 0.3)
        station = stations[limb * len(stations) // design["limbs"]]
        foot, wide = joints[station]
        height = (foot.z - design["trunk"]) / max(0.01, design["tall"] - design["trunk"])
        reach = design["spread"] * dice.uniform(0.68, 0.95) * (1 - 0.45 * height)
        end = foot + Vector((math.cos(turn) * reach, math.sin(turn) * reach, reach * dice.uniform(0.35, 0.75)))
        joints.append((foot + (end - foot) * 0.10, wide * 0.55))
        bones.append((station, len(joints) - 1))
        far = grow(len(joints) - 1, end, design["thick"] * 0.13, 3, 0.10 * reach)
        tips.append(joints[far][0])
        for _ in range(2):
            fork = far - dice.randint(1, 2)
            twig_turn = turn + dice.choice((-1, 1)) * dice.uniform(0.6, 1.1)
            length = reach * dice.uniform(0.32, 0.5)
            twig = grow(fork, joints[fork][0] + Vector((math.cos(twig_turn) * length, math.sin(twig_turn) * length, length * dice.uniform(0.5, 1.0))), design["thick"] * 0.08, 2, 0.05 * reach)
            tips.append(joints[twig][0])
    return joints, bones, tips


def wear_strip(mesh, joints, bones):
    """The strip of bark on Tree.png, along each bone and mirrored round it: for wood seen from too far off to show its forks."""
    distance = {0: 0.0}
    for foot, head in bones:
        distance[head] = distance[foot] + (joints[head][0] - joints[foot][0]).length
    layer = mesh.uv_layers.new(name="UVMap")
    for face in mesh.polygons:
        middle = face.center
        best = None
        for foot, head in bones:
            start, along = joints[foot][0], joints[head][0] - joints[foot][0]
            share = min(1.0, max(0.0, (middle - start).dot(along) / along.length_squared))
            away = (middle - start - along * share).length / max(0.02, joints[foot][1])
            if best is None or away < best[0]:
                best = (away, foot, head)
        _, foot, head = best
        start, along = joints[foot][0], joints[head][0] - joints[foot][0]
        axis = along.normalized()
        side = axis.cross(Vector((0.31, 0.95, 0.05))).normalized()
        front = axis.cross(side)
        for corner in face.loop_indices:
            offset = mesh.vertices[mesh.loops[corner].vertex_index].co - start
            reach = offset.dot(axis)
            angle = abs(math.atan2(offset.dot(side), offset.dot(front))) / math.pi
            layer.data[corner].uv = ((distance[foot] + reach) / BARK_METRES, 0.012 + angle * (BARK_TOP - 0.024))


def crown(design, tips, dice):
    """Middle and size of each leaf clump: one on every limb's end, the rest filling the shape between them."""
    middle = Vector((0, 0, (design["trunk"] + design["tall"]) / 2 + 0.05 * design["tall"]))
    half = Vector((design["spread"] * 0.86, design["spread"] * 0.86, (design["tall"] - design["trunk"]) / 2 * 0.86))
    clumps = [(tip, design["clump"] * dice.uniform(0.78, 1.0)) for tip in tips]
    while len(clumps) < design["clumps"]:
        height = dice.uniform(-0.72, 0.95)
        turn, ring = dice.random() * math.tau, math.sqrt(1 - height * height) * dice.uniform(0.35, 0.95)
        place = middle + Vector((math.cos(turn) * ring * half.x, math.sin(turn) * ring * half.y, height * half.z))
        if min((place - other).length for other, _ in clumps) > design["clump"] * 0.72:
            clumps.append((place, design["clump"] * dice.uniform(0.75, 1.05)))
        elif dice.random() < 0.02:
            clumps.append((place, design["clump"] * 0.8))
    return middle, half, clumps[: design["clumps"]]


def clump_surface(place, size, direction, seed):
    return place + direction * size * (1 + 0.42 * noise.noise(direction * 1.7 + Vector((seed, 0, 0))) + 0.26 * noise.noise(direction * 3.9 + Vector((0, seed, 0)))) * (1 - 0.35 * max(0.0, -direction.z))


def light_at(place, middle, half):
    """0 deep under the crown to 1 on its sunny outside."""
    offset = place - middle
    out = Vector((offset.x / half.x, offset.y / half.y, offset.z / half.z))
    return min(1.0, max(0.0, 0.42 * min(1.0, out.length) + 0.34 * (out.z * 0.5 + 0.5) + 0.12))


def leaf_cell(light, dice):
    row = min(3, max(0, int(light * 4 + dice.uniform(-0.55, 0.45))))
    return row * 2 + dice.randrange(2)


def foliage(name, clumps, middle, half, detail, leaves, leaf_size, fold, dice, shrink):
    build = bmesh.new()
    layer = build.loops.layers.uv.new("UVMap")
    normals = []
    for seed, (place, size) in enumerate(clumps):
        ball = bmesh.new()
        bmesh.ops.create_icosphere(ball, subdivisions=detail, radius=1)
        spin = Matrix.Rotation(dice.random() * math.tau, 3, "Z") @ Matrix.Rotation(dice.random() * math.tau, 3, "X")
        table = {}
        for vertex in ball.verts:
            direction = (spin @ vertex.co).normalized()
            table[vertex] = (build.verts.new(clump_surface(place, size * shrink, direction, seed)), direction)
        slide = Vector((dice.random(), dice.random()))
        for face in ball.faces:
            made = build.faces.new([table[vertex][0] for vertex in face.verts])
            made.smooth = True
            way = max(range(3), key=lambda axis: abs((spin @ face.normal)[axis]))
            across, upward = [axis for axis in range(3) if axis != way]
            corners = [table[vertex][0].co for vertex in face.verts]
            flat = [Vector((corner[across], corner[upward])) / CARPET_METRES + slide for corner in corners]
            # The carpet fills only part of the picture, so a face is slid whole to where it fits inside it.
            low = Vector((min(point.x for point in flat), min(point.y for point in flat)))
            room = Vector((max(0.0, 1 - max(point.x for point in flat) + low.x), max(0.0, 1 - max(point.y for point in flat) + low.y)))
            begin = Vector(((low.x % 1) * room.x, (low.y % 1) * room.y))
            for loop, point in zip(made.loops, flat):
                spot = point - low + begin
                loop[layer].uv = (min(spot.x, 1) * (CARPET_WIDE - 0.01) + 0.005, LEAF_FOOT + 0.005 + min(spot.y, 1) * (1 - LEAF_FOOT - 0.01))
            for vertex in face.verts:
                normals.append(table[vertex][1])
        ball.free()

    weights = [size * size for _, size in clumps]
    made, tries = 0, 0
    while made < leaves and tries < leaves * 12:
        tries += 1
        seed = dice.choices(range(len(clumps)), weights)[0]
        place, size = clumps[seed]
        direction = Vector((dice.gauss(0, 1), dice.gauss(0, 1), dice.gauss(0.25, 1))).normalized()
        foot = clump_surface(place, size * (shrink - 0.03), direction, seed)
        if any((foot - other).length < reach * 0.80 for index, (other, reach) in enumerate(clumps) if index != seed):
            continue
        made += 1
        length = leaf_size * dice.uniform(0.75, 1.25)
        droop = Vector((dice.gauss(0, 0.7), dice.gauss(0, 0.7), dice.gauss(-0.35, 0.5)))
        along = (direction * 0.75 + droop).normalized()
        aside = along.cross(direction + Vector((0.01, 0.02, 0.03))).normalized()
        lift = aside.cross(along).normalized()
        wide = length * 0.29
        tip = foot + along * length
        belly = foot + along * length * 0.46 - lift * length * fold
        left, right = belly + aside * wide + lift * length * fold * 2, belly - aside * wide + lift * length * fold * 2
        points = [build.verts.new(point) for point in (foot, left, tip, right)]
        cell = leaf_cell(light_at(foot, middle, half), dice)
        begin_u, begin_v = CARPET_WIDE + (cell % 2) * CELL_WIDE, 1 - (cell // 2 + 1) * (1 - LEAF_FOOT) / 4
        high = (1 - LEAF_FOOT) / 4
        spots = [(0.03, 0.5), (0.46, 0.94), (0.97, 0.5), (0.46, 0.06)]
        for order in ((0, 1, 2), (0, 2, 3)):
            face = build.faces.new([points[index] for index in order])
            face.smooth = True
            for loop, index in zip(face.loops, order):
                loop[layer].uv = (begin_u + spots[index][0] * CELL_WIDE, begin_v + spots[index][1] * high)
                normals.append((direction * 0.8 + (foot - middle).normalized() * 0.5).normalized())
    mesh = bpy.data.meshes.new(name)
    build.to_mesh(mesh)
    build.free()
    mesh.normals_split_custom_set(normals)
    crown_object = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(crown_object)
    return crown_object


def leaf_cards(name, clumps, middle, half, per_clump, size, dice):
    """Leafy twigs on cards standing out of each clump, folded along the twig; no two of a clump lie nearly flat together."""
    build = bmesh.new()
    layer = build.loops.layers.uv.new("UVMap")
    normals = []
    for place, reach in clumps:
        facings = []
        for _ in range(per_clump):
            for _ in range(40):
                direction = Vector((dice.gauss(0, 1), dice.gauss(0, 1), dice.gauss(0.2, 1))).normalized()
                up = (direction * 0.8 + Vector((dice.gauss(0, 0.5), dice.gauss(0, 0.5), dice.gauss(0, 0.5)))).normalized()
                aside = up.cross(Vector((dice.gauss(0, 1), dice.gauss(0, 1), dice.gauss(0, 1)))).normalized()
                facing = aside.cross(up)
                if all(abs(facing.dot(other)) < 0.93 for other in facings):
                    break
            facings.append(facing)
            long = size * dice.uniform(0.85, 1.15) * reach / 0.86
            foot = place + direction * reach * 0.12 - up * long * 0.12
            bend = facing * long * 0.10
            cell = dice.randrange(4)
            begin = Vector((cell % 2 * 0.5, 0.5 - cell // 2 * 0.5))
            low = [build.verts.new(foot + aside * long * across - (bend if across else Vector())) for across in (-0.5, 0, 0.5)]
            top = [build.verts.new(foot + up * long + aside * long * across - bend * (1 if across else 0.4)) for across in (-0.5, 0, 0.5)]
            for part in (0, 1):
                corners = [(low[part], part / 2, 0), (low[part + 1], (part + 1) / 2, 0), (top[part + 1], (part + 1) / 2, 1), (top[part], part / 2, 1)]
                face = build.faces.new([corner for corner, _, _ in corners])
                face.smooth = True
                for loop, (corner, across, high) in zip(face.loops, corners):
                    loop[layer].uv = begin + Vector((0.004 + across * 0.492, 0.004 + high * 0.492))
                    normals.append(((corner.co - place).normalized() * 0.5 + (corner.co - middle).normalized() * 0.7).normalized())
    mesh = bpy.data.meshes.new(name)
    build.to_mesh(mesh)
    build.free()
    mesh.normals_split_custom_set(normals)
    cards = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(cards)
    return cards


def join(name, parts, materials):
    bpy.ops.object.select_all(action="DESELECT")
    for part, material in zip(parts, materials):
        part.data.materials.clear()
        part.data.materials.append(material)
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    parts[0].name = parts[0].data.name = name
    return parts[0]


def loose_leaves(tree, crown_normals, clumps, middle, dice):
    """Single leaves out of the finished crown, coloured by the faces they stand on, so its outline is leafy without a cut-out."""
    build = bmesh.new()
    build.from_mesh(tree.data)
    layer = build.loops.layers.uv.active
    skin = BVHTree.FromBMesh(build)
    pictures = [[loop[layer].uv.copy() for loop in face.loops][:3] for face in build.faces]
    weights = [size * size for _, size in clumps]
    made = 0
    while made < FAR_LEAVES:
        seed = dice.choices(range(len(clumps)), weights)[0]
        place, size = clumps[seed]
        direction = Vector((dice.gauss(0, 1), dice.gauss(0, 1), dice.gauss(0.25, 1))).normalized()
        foot = clump_surface(place, size * FAR_CROWN, direction, seed)
        if any((foot - other).length < reach * 0.85 for index, (other, reach) in enumerate(clumps) if index != seed):
            continue
        made += 1
        foot, _, under, _ = skin.find_nearest(foot)
        outward = (foot - middle).normalized()
        along = (outward + direction * 0.6 + Vector((dice.gauss(0, 0.5), dice.gauss(0, 0.5), dice.gauss(0, 0.5)))).normalized()
        aside = along.cross(Vector((dice.gauss(0, 1), dice.gauss(0, 1), dice.gauss(0, 1)))).normalized()
        long = 0.75 * dice.uniform(0.7, 1.25)
        points = [foot - along * long * 0.35 - aside * long * 0.42, foot - along * long * 0.35 + aside * long * 0.42, foot + along * long * 0.65]
        spots = pictures[under]
        centre = sum(spots, Vector((0, 0))) / 3
        face = build.faces.new([build.verts.new(point) for point in points])
        face.smooth = True
        for loop, spot in zip(face.loops, spots):
            loop[layer].uv = centre.lerp(spot, 0.6)
        crown_normals += [outward] * 3
    build.verts.index_update()
    build.to_mesh(tree.data)
    build.free()
    tree.data.normals_split_custom_set_from_vertices(crown_normals)


def far_oak(name, design, triangles, tile):
    """The oak's own outline in few faces, wearing a picture taken of the full tree. Returns the tree and its picture."""
    dice = random.Random(design["seed"])
    joints, bones, tips = skeleton(design, dice)
    middle, half, clumps = crown(design, tips, dice)
    dice = random.Random(design["seed"] + 100)
    bark = bpy.data.materials["Tree"]
    # The leaves go on last and by themselves, or a limb behind a gap paints the crown brown.
    trunk = plain_wood("Wood", joints, bones, design["thick"], 4000)
    wear_strip(trunk.data, joints, bones)
    layers = [join("Bark", [trunk], [bark]), join("Foliage", [foliage("Leaves", clumps, middle, half, 1, design["leaves"], 0.13, 0.025, dice, 0.84)], [bark])]

    build = bmesh.new()
    for seed, (place, size) in enumerate(clumps):
        ball = bmesh.ops.create_icosphere(build, subdivisions=2, radius=1)
        for vertex in ball["verts"]:
            vertex.co = clump_surface(place, size * FAR_CROWN, vertex.co.normalized(), seed)
    mesh = bpy.data.meshes.new(name)
    build.to_mesh(mesh)
    build.free()
    tree = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(tree)
    bpy.ops.object.select_all(action="DESELECT")
    tree.select_set(True)
    bpy.context.view_layer.objects.active = tree
    skin = tree.modifiers.new("Wrap", "REMESH")
    skin.mode, skin.voxel_size = "VOXEL", 0.4
    bpy.ops.object.modifier_apply(modifier="Wrap")
    count = sum(len(face.vertices) - 2 for face in tree.data.polygons)
    tree.modifiers.new("Reduce", "DECIMATE").ratio = triangles / count
    bpy.ops.object.modifier_apply(modifier="Reduce")
    crown_normals = [(vertex.co - middle).normalized() for vertex in tree.data.vertices]

    build = bmesh.new()
    build.from_mesh(tree.data)
    top = joints[4][0]
    sides = 5
    rings = []
    for height, wide in ((-0.6, 1.5), (design["trunk"] * 0.4, 1.0), (design["trunk"] + 1.2, 0.7)):
        centre = Vector((top.x, top.y, 0)) * max(0.0, height / design["trunk"]) + Vector((0, 0, height))
        rings.append([build.verts.new(centre + Vector((math.cos(math.tau * side / sides), math.sin(math.tau * side / sides), 0)) * design["thick"] * wide) for side in range(sides)])
        crown_normals += [Vector((math.cos(math.tau * side / sides), math.sin(math.tau * side / sides), 0)) for side in range(sides)]
    for low, high in zip(rings, rings[1:]):
        for side in range(sides):
            build.faces.new((low[side], low[(side + 1) % sides], high[(side + 1) % sides], high[side]))
    build.verts.index_update()
    build.to_mesh(tree.data)
    build.free()
    tree.data.shade_smooth()
    tree.data.normals_split_custom_set_from_vertices(crown_normals)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.015)
    bpy.ops.object.mode_set(mode="OBJECT")

    picture = bpy.data.images.new(name, FAR_TILE, FAR_TILE, alpha=False)
    picture.generated_color = (*NOTHING, 1)
    paper = bpy.data.materials.new(name)
    paper.use_nodes = True
    target = paper.node_tree.nodes.new("ShaderNodeTexImage")
    target.image = picture
    paper.node_tree.nodes.active = target
    tree.data.materials.clear()
    tree.data.materials.append(paper)
    for layer, others in (layers, reversed(layers)):
        others.hide_render = True
        layer.hide_render = False
        bpy.ops.object.select_all(action="DESELECT")
        layer.select_set(True)
        tree.select_set(True)
        bpy.context.view_layer.objects.active = tree
        bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}, use_selected_to_active=True, cage_extrusion=0.7, max_ray_distance=2.5, margin=0 if layer is layers[0] else 12, use_clear=False)
    for layer in layers:
        bpy.data.objects.remove(layer)
    loose_leaves(tree, crown_normals, clumps, middle, dice)
    for loop in tree.data.uv_layers.active.data:
        loop.uv = ((loop.uv.x + tile % 2) / 2, (loop.uv.y + tile // 2) / 2)
    return tree, picture


FAR_TILE = 512
# The solid crown keeps inside the leaves that stand out of it.
FAR_CROWN, FAR_LEAVES = 0.88, 64
NOTHING = (0.13, 0.17, 0.05)


def far_oaks():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device, scene.cycles.samples = "CPU", 8
    material = bpy.data.materials.new("Tree")
    material.use_nodes = True
    leaves = material.node_tree.nodes.new("ShaderNodeTexImage")
    leaves.image = bpy.data.images.load(str(TEXTURES / "Tree.png"))
    material.node_tree.links.new(leaves.outputs["Color"], material.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    sheet = np.zeros((2 * FAR_TILE, 2 * FAR_TILE, 4), dtype=np.float32)
    trees = []
    for tile, (name, design, triangles) in enumerate((("OakA_Far", "OakA", 76), ("OakB_Far", "OakB", 72), ("OakC_Far", "OakC", 80))):
        pixels_of_nothing = np.array((*NOTHING, 1), dtype=np.float32)
        tree, picture = far_oak(name, DESIGNS[design], triangles, tile)
        pixels = np.array(picture.pixels[:], dtype=np.float32).reshape(FAR_TILE, FAR_TILE, 4)
        # What no leaf fills takes their colour, or smaller copies of the picture draw it as dark holes.
        bare = np.abs(pixels - pixels_of_nothing).max(2) < 0.012
        pixels[bare] = pixels[~bare].mean(0)
        sheet[tile // 2 * FAR_TILE:(tile // 2 + 1) * FAR_TILE, tile % 2 * FAR_TILE:(tile % 2 + 1) * FAR_TILE] = pixels
        trees.append(tree)
        print("TREE", name, sum(len(face.vertices) - 2 for face in tree.data.polygons), "triangles")
    sheet[..., 3] = 1
    page = bpy.data.images.new("FarOaks", 2 * FAR_TILE, 2 * FAR_TILE, alpha=False)
    page.pixels = sheet.ravel()
    page.filepath_raw, page.file_format = str(TEXTURES / "FarOaks.png"), "PNG"
    page.save()
    bpy.ops.object.select_all(action="DESELECT")
    for tree in trees:
        tree.select_set(True)
    export("OakFar")


def export(name):
    bpy.ops.export_scene.fbx(filepath=str(MODELS / f"{name}.fbx"), use_selection=True, apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True, mesh_smooth_type="OFF", add_leaf_bones=False, bake_anim=False)


def save_page(name, page):
    picture = bpy.data.images.new(name, PAGE, PAGE, alpha=False)
    picture.pixels = np.dstack([page, np.ones((PAGE, PAGE))]).astype(np.float32).ravel()
    picture.filepath_raw, picture.file_format = str(TEXTURES / f"{name}.png"), "PNG"
    picture.save()


def oak(name, design):
    joints, bones, middle, half, clumps = plan(design)
    bark, tree, cut = (bpy.data.materials.new(material) for material in (f"{name}Bark", "Tree", "LeafCards"))
    wood, page = grow_wood(name, joints, bones, design, design["wood"])
    save_page(f"{name}Bark", page)
    made = []
    for number, (per_clump, size) in enumerate(((20, 0.95), (11, 1.2))):
        dice = random.Random(design["seed"] + 100)
        made.append(join(f"{name}_LOD{number}", [wood[number], leaf_cards(f"Cards{number}", clumps, middle, half, per_clump, size, dice)], (bark, cut)))
    wear_strip(wood[2].data, joints, bones)
    leaves = foliage("Leaves2", clumps, middle, half, 1, design["leaves"] // 13, 0.13 * 3.2, 0.03, random.Random(design["seed"] + 100), 0.97)
    made.append(join(f"{name}_LOD2", [wood[2], leaves], (tree, tree)))
    return made


def bush(name, design):
    # A bush is twigs all through: a solid middle shows between them as flat faces.
    middle, half, clumps = mound(design)
    cut = bpy.data.materials.new("LeafCards")
    return [join(f"{name}_LOD{number}", [leaf_cards(f"Cards{number}", clumps, middle, half, per_clump, size, random.Random(design["seed"] + 100))], (cut,))
            for number, (per_clump, size) in enumerate(((22, 1.05), (11, 1.25), (5, 1.6)))]


def mound(design):
    """Clumps standing on the ground all the way round, fewer above them and one on top."""
    dice = random.Random(design["seed"])
    clumps = []
    for count, ring, height in ((7, 0.40, 0.14), (4, 0.22, 0.46), (1, 0.0, 0.72)):
        for place in range(count):
            turn = (place + dice.uniform(-0.25, 0.25)) / count * math.tau + height * 5
            away = ring * dice.uniform(0.85, 1.2)
            clumps.append((Vector((math.cos(turn) * away, math.sin(turn) * away, height * dice.uniform(0.85, 1.15))), design["clump"] * dice.uniform(0.85, 1.15)))
    return Vector((0, 0, 0.3)), Vector((0.7, 0.7, 0.7)), clumps


def plan(design):
    dice = random.Random(design["seed"])
    joints, bones, tips = skeleton(design, dice)
    return (joints, bones, *crown(design, tips, dice))


def main():
    name = sys.argv[sys.argv.index("--") + 1]
    if name == "far":
        far_oaks()
        return
    bpy.ops.wm.read_factory_settings(use_empty=True)
    made = (bush if name == "Bush" else oak)(name, DESIGNS[name])
    for part in made:
        print("TREE", part.name, sum(len(face.vertices) - 2 for face in part.data.polygons), "triangles")
    bpy.ops.object.select_all(action="DESELECT")
    for part in made:
        part.select_set(True)
    export(name + "Cards")


main()
