"""The oaks' wood for trees.py: one grown form for roots, trunk and limbs, and bark that grows on that form.

The bark is long plates laid out on the surface itself along the way the wood runs, so they go round every fork without a
join. It is grown on a fine copy of the form and baked onto the few faces a player sees, one picture for each oak.
"""
import math

import bmesh
import bpy
import numpy as np
import openvdb
from mathutils import Vector

from bark_colour import bark_colour

GRID = 0.02
PAGE = 1024
# A long branch is cut into lengths that fill the page better.
PIECE_METRES = 1.0
# Bark above this is never within a player's arm's reach, and gets less of the page.
SHARP_BELOW = 2.5
ROOTS = 5
# A plate of bark: its width in metres, and its width by its length.
PLATE_WIDE, PLATE_SHAPE = 0.044, 0.20
CRACK_HALF = 0.0052
WANDER = 0.13
# How thick the bark is drawn when it is lit.
RELIEF_METRES = 0.009
GROUND_CUT = -0.22


class Branch:
    """A bent line of points with a thickness at each; `soft` is how wide it melts into what it grows from."""

    def __init__(self, places, radii, soft, runs_inward=False):
        self.places, self.radii, self.soft = np.array(places, dtype=np.float32), np.array(radii, dtype=np.float32), soft
        self.way = -1.0 if runs_inward else 1.0


def bent(places, radii, steps=5):
    """The same line with its corners rounded."""
    places, radii = np.array(places, dtype=float), np.array(radii, dtype=float)
    line = np.column_stack([places, radii])
    line = np.vstack([2 * line[0] - line[1], line, 2 * line[-1] - line[-2]])
    shares = np.linspace(0, 1, steps, endpoint=False)[:, None]
    parts = []
    for before, start, end, after in zip(line, line[1:], line[2:], line[3:]):
        parts.append(0.5 * (2 * start + (end - before) * shares + (2 * before - 5 * start + 4 * end - after) * shares ** 2 + (3 * start - before - 3 * end + after) * shares ** 3))
    smooth = np.vstack(parts + [line[-2]])
    return smooth[:, :3], smooth[:, 3]


def branches_of(joints, bones, thick):
    lines, last = [], None
    for foot, head in bones:
        if foot != last:
            lines.append([foot])
        lines[-1].append(head)
        last = head
    branches = []
    for number, line in enumerate(lines):
        places, radii = [joints[index][0] for index in line], [joints[index][1] for index in line]
        if number:
            radii[0] = min(radii[0], radii[1] * 1.15)
        branches.append(Branch(*bent(places, radii), 0.0 if number == 0 else 1.5 * radii[0]))
    trunk = branches[0].places

    def trunk_middle(height):
        return Vector((np.interp(height, trunk[:, 2], trunk[:, 0]), np.interp(height, trunk[:, 2], trunk[:, 1]), height))

    for root in range(ROOTS):
        turn = math.tau * root / ROOTS + 0.35 * math.sin(2.1 * root + thick * 40)
        reach = thick * (2.1 + 0.45 * math.sin(3.7 * root + 1))
        away = Vector((math.cos(turn), math.sin(turn), 0))
        places = [away * thick * 0.12 + trunk_middle(1.15), away * thick * 0.55 + trunk_middle(0.36), away * reach * 0.66 + Vector((0, 0, -0.02)), away * reach * 1.15 + Vector((0, 0, -0.26))]
        branches.append(Branch(*bent(places, [thick * 0.15, thick * 0.52, thick * 0.44, thick * 0.34]), thick * 0.9, runs_inward=True))
    return branches


def nearest_on(branch, points):
    """Distance from the branch's skin, the way it runs there and its thickness there."""
    best = np.full(points.shape[:-1], 9.0, dtype=np.float32)
    way = np.zeros(points.shape, dtype=np.float32)
    thickness = np.zeros(points.shape[:-1], dtype=np.float32)
    for start, end, low, high in zip(branch.places, branch.places[1:], branch.radii, branch.radii[1:]):
        along = end - start
        share = np.clip(((points - start) @ along) / (along @ along), 0, 1)
        wide = low + (high - low) * share
        away = np.linalg.norm(points - start - share[..., None] * along, axis=-1) - wide
        closer = away < best
        best = np.where(closer, away, best)
        way[closer] = branch.way * along / np.linalg.norm(along)
        thickness = np.where(closer, wide, thickness)
    return best, way, thickness


def lumps(points, thick):
    """Slow swells, so no trunk is a turned post."""
    x, y, z = points[..., 0], points[..., 1], points[..., 2]
    return thick * 0.022 * (np.sin(5.1 * x + 3.3 * z + 1.0) + np.sin(6.7 * y - 2.9 * z + 2.0) + 0.7 * np.sin(11 * x + 9 * y + 5.3 * z))


def grown_form(name, branches, thick):
    """One closed skin round all branches, each melting into the one it leaves with a rounded collar."""
    low = np.min([branch.places.min(0) for branch in branches], axis=0) - 0.6
    high = np.max([branch.places.max(0) for branch in branches], axis=0) + 0.6
    counts = np.ceil((high - low) / GRID).astype(int)
    field = np.full(counts, 0.5, dtype=np.float32)
    for branch in branches:
        reach = branch.radii.max() + branch.soft + 0.1
        first = np.maximum(0, ((branch.places.min(0) - reach - low) / GRID).astype(int))
        last = np.minimum(counts, ((branch.places.max(0) + reach - low) / GRID).astype(int) + 1)
        box = tuple(slice(a, b) for a, b in zip(first, last))
        for start in range(first[2], last[2], 40):
            part = (box[0], box[1], slice(start, min(start + 40, last[2])))
            points = np.stack(np.meshgrid(*[low[axis] + GRID * np.arange(part[axis].start, part[axis].stop) for axis in range(3)], indexing="ij"), -1).astype(np.float32)
            away = nearest_on(branch, points)[0]
            old = field[part]
            if branch.soft:
                melt = np.maximum(branch.soft - np.abs(away - old), 0) / branch.soft
                field[part] = np.minimum(away, old) - melt * melt * branch.soft / 4
            else:
                field[part] = np.minimum(away, old) + lumps(points, thick)
    grid = openvdb.FloatGrid(0.1)
    grid.copyFromArray(np.clip(field, -0.1, 0.1))
    points, faces = grid.convertToQuads(isovalue=0.0)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata((points * GRID + low).tolist(), [], faces.tolist())
    build = bmesh.new()
    build.from_mesh(mesh)
    bmesh.ops.smooth_vert(build, verts=build.verts, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bmesh.ops.delete(build, geom=[vertex for vertex in build.verts if vertex.co.z < GROUND_CUT], context="VERTS")
    bmesh.ops.recalc_face_normals(build, faces=build.faces)
    build.to_mesh(mesh)
    build.free()
    form = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(form)
    return form


def read(items, name, width, kind=np.float32):
    values = np.empty(len(items) * width, dtype=kind)
    items.foreach_get(name, values)
    return values.reshape(-1, width) if width > 1 else values


class Surface:
    """The fine form's points with who is next to whom, to spread values over it along or across the grain."""

    def __init__(self, mesh, branches):
        self.places, self.normals = read(mesh.vertices, "co", 3), read(mesh.vertices, "normal", 3)
        corners = read(mesh.loops, "vertex_index", 1, np.int32).reshape(-1, 4)
        pairs = np.vstack([corners[:, [a, b]] for a, b in ((0, 1), (1, 2), (2, 3), (3, 0), (0, 2), (1, 3))])
        pairs = np.unique(np.sort(pairs, axis=1), axis=0)
        pairs = np.vstack([pairs, pairs[:, ::-1]])
        pairs = pairs[np.argsort(pairs[:, 0], kind="stable")]
        count = len(self.places)
        begins = np.searchsorted(pairs[:, 0], np.arange(count))
        order = np.arange(len(pairs)) - begins[pairs[:, 0]]
        kept = order < 12
        self.beside = np.repeat(np.arange(count)[:, None], 12, axis=1).astype(np.int32)
        self.beside[pairs[kept, 0], order[kept]] = pairs[kept, 1]
        steps = self.places[self.beside] - self.places[:, None]
        self.lengths = np.maximum(np.linalg.norm(steps, axis=2), 1e-6)
        self.steps = steps / self.lengths[..., None]
        self.real = self.lengths > 1e-5
        self.grain, self.thickness = self._grain(branches)

    def _grain(self, branches):
        total, wide, sums = np.zeros_like(self.places), np.zeros(len(self.places), np.float32), np.zeros(len(self.places), np.float32)
        for branch in branches:
            near = np.all((self.places > branch.places.min(0) - 0.8) & (self.places < branch.places.max(0) + 0.8), axis=1)
            away, way, thickness = nearest_on(branch, self.places[near])
            pull = np.exp(-np.maximum(away, 0) / (0.12 * branch.radii.max() + 0.006))
            total[near] += way * pull[:, None]
            wide[near] += thickness * pull
            sums[near] += pull
        for _ in range(25):
            total -= self.normals * np.sum(total * self.normals, axis=1, keepdims=True)
            total /= np.maximum(np.linalg.norm(total, axis=1, keepdims=True), 1e-6)
            total = 0.4 * total + 0.6 * total[self.beside].mean(axis=1)
        total -= self.normals * np.sum(total * self.normals, axis=1, keepdims=True)
        return total / np.maximum(np.linalg.norm(total, axis=1, keepdims=True), 1e-6), wide / np.maximum(sums, 1e-6)

    def spreader(self, along, across):
        """Weights for one small step: variances in square metres along and across the grain."""
        lean = np.einsum("nki,ni->nk", self.steps, self.grain) ** 2
        weights = np.where(self.real, (along * lean + across * (1 - lean)) / self.lengths ** 2, 0)
        weights *= 2 / np.maximum(self.real.sum(1, keepdims=True), 1)
        return (weights * np.minimum(1, 0.9 / np.maximum(weights.sum(1, keepdims=True), 1e-9))).astype(np.float32)

    def wander(self, turn):
        aside = np.cross(self.normals, self.grain)
        self.grain = self.grain * np.cos(turn)[:, None] + aside * np.sin(turn)[:, None]

    def follow(self, hops, stride, reach):
        """For each point, the points met when walking the grain both ways, `stride` steps apart, and how much each counts."""
        everyone = np.arange(len(self.places), dtype=np.int32)
        spacing = float(np.median(self.lengths))
        met, shares = [everyone], [1.0]
        for way in (1, -1):
            at, ideal = everyone, self.places.copy()
            for hop in range(1, hops * stride + 1):
                ideal += way * spacing * self.grain[at]
                ideal -= self.normals[at] * np.sum((ideal - self.places[at]) * self.normals[at], axis=1, keepdims=True)
                choices = np.column_stack([at, self.beside[at]])
                gaps = np.sum((self.places[choices] - ideal[:, None]) ** 2, axis=2)
                at = choices[everyone, np.argmin(gaps, axis=1)]
                if hop % stride == 0:
                    met.append(at)
                    shares.append(math.exp(-0.5 * (hop * spacing / reach) ** 2))
        return met, np.array(shares, dtype=np.float32) / sum(shares)

    @staticmethod
    def along(values, walk):
        return sum(share * values[at] for at, share in zip(*walk))

    def spread(self, values, weights, times):
        rest = 1 - weights.sum(1)
        for _ in range(times):
            values = rest * values + np.einsum("nk,nk->n", weights, values[self.beside])
        return values


def even(values):
    values = values - values.mean()
    return values / max(values.std(), 1e-9)


def step(low, high, value):
    share = np.clip((value - low) / (high - low), 0, 1)
    return share * share * (3 - 2 * share)


def cracks_between_plates(surface, places, seeds, walk):
    """Distance in metres to the nearest crack between two long plates, how far that crack runs across the grain, and its own number.

    A plate is every point nearer to its own seed than to any other, with the grain counted shorter than it is.
    """
    everyone = np.arange(len(places), dtype=np.int32)
    first = np.full(len(places), -1, dtype=np.int32)
    first[seeds] = np.arange(len(seeds))
    second = np.full(len(places), -1, dtype=np.int32)
    middles = places[seeds]

    def reach(plate):
        away = places - middles[plate]
        along = np.sum(away * surface.grain, axis=1)
        return np.where(plate < 0, 9.0, np.sqrt(np.maximum(np.sum(away * away, axis=1) - along ** 2 * (1 - PLATE_SHAPE ** 2), 0))).astype(np.float32)

    nearest, next_nearest = reach(first), reach(second)
    # Asking points further along the grain too carries a long plate to its ends in a few rounds.
    asked = [*surface.beside.T, *(walk[0][index] for index in (3, 7, 10, 14))]
    unsettled = len(places)
    while unsettled:
        old_first, old_second = first.copy(), second.copy()
        for others in asked:
            for offered in (old_first[others], old_second[others]):
                away = reach(offered)
                known = (offered == first) | (offered == second)
                wins, places_second = ~known & (away < nearest), ~known & (away >= nearest) & (away < next_nearest)
                second = np.where(wins, first, np.where(places_second, offered, second))
                next_nearest = np.where(wins, nearest, np.where(places_second, away, next_nearest))
                first, nearest = np.where(wins, offered, first), np.where(wins, away, nearest)
        unsettled = np.count_nonzero((first != old_first) | (second != old_second))
    apart = middles[second] - middles[first]
    along = np.sum(apart * surface.grain, axis=1)
    across = np.sqrt(np.maximum(np.sum(apart * apart, axis=1) - along ** 2, 1e-9))
    # How fast the difference between the two reaches grows, a metre along and a metre across.
    slope = np.sqrt((along * PLATE_SHAPE ** 2) ** 2 + across ** 2)
    crosswise = (along * PLATE_SHAPE ** 2) ** 2 / slope ** 2
    number = np.minimum(first, second) * 7919 + np.maximum(first, second)
    return (next_nearest ** 2 - nearest ** 2) / (2 * slope), crosswise, np.modf(np.abs(np.sin(number * 12.9898)) * 43758.5453)[0]


def grow_bark(surface, seed):
    """Height of the bark from 0 in the deepest crack to 1 on a ridge: long plates that meet, with fine cracks across them."""
    random = np.random.default_rng(seed)
    count, spacing = len(surface.places), float(np.median(surface.lengths))
    small = spacing ** 2 * 0.45
    even_ways = surface.spreader(small * 2, small * 2)

    def soft_noise(times):
        return even(surface.spread(random.standard_normal(count).astype(np.float32), even_ways, times))

    surface.wander(WANDER * soft_noise(45))
    walk = surface.follow(7, 3, 0.03)
    aside = np.cross(surface.normals, surface.grain)
    uneven = surface.places + aside * (0.0055 * soft_noise(30) + 0.0022 * soft_noise(5))[:, None] + surface.grain * (0.014 * soft_noise(12))[:, None]
    skin = count * spacing ** 2
    seeds = random.choice(count, int(skin / (PLATE_WIDE * PLATE_WIDE / PLATE_SHAPE)), replace=False)
    away, crosswise, number = cracks_between_plates(surface, uneven, seeds, walk)

    tone, rough = soft_noise(40), soft_noise(3)
    fibre = even(surface.along(random.standard_normal(count).astype(np.float32), walk))
    swell = even(surface.along(soft_noise(25), walk))
    # A crack narrows and grows shallow toward its ends, and few reach the dark.
    open_wide = np.clip(0.75 + 0.33 * swell, 0.15, 1.5) * (1 - 0.6 * crosswise)
    depth = (0.34 + 0.34 * number + 0.30 * step(0.86, 0.97, number)) * np.clip(0.80 + 0.28 * swell, 0.2, 1.15) * (1 - 0.45 * crosswise)
    crack = np.exp(-(np.maximum(away, 0) / (CRACK_HALF * open_wide)) ** 1.6)
    shoulder = 0.20 * np.exp(-np.maximum(away, 0) / 0.010) * (1 - 0.5 * crosswise)

    splits = surface.spreader(small, small * 5)
    broken = surface.spread(random.standard_normal(count).astype(np.float32), splits, 14)
    broken = even(broken - surface.spread(broken, splits, 45))
    split = (1 - step(0.02, 0.22, np.abs(broken))) * step(-0.3, 0.9, soft_noise(12))
    height = 0.90 - shoulder - depth * crack - 0.17 * split * (1 - crack) + 0.055 * fibre + 0.035 * rough
    # Young wood is smoother.
    young = 1 - step(0.025, 0.09, surface.thickness)
    return np.clip(height * (1 - 0.55 * young) + 0.42 * young, 0, 1), tone, young


def drift(places):
    """Slow changes of tone along the wood, about a metre from light to dark, from -1 to 1."""
    x, y, z = places.T
    return (np.sin(4.3 * x + 2.1 * z + 0.7) + np.sin(3.7 * y - 3.1 * z + 2.2) + 0.8 * np.sin(5.9 * x - 4.7 * y + 4.4 * z)) / 2.8


def paint_bark(surface, seed):
    height, tone, young = grow_bark(surface, seed)
    even_ways = surface.spreader(float(np.median(surface.lengths)) ** 2, float(np.median(surface.lengths)) ** 2)
    hollow = np.maximum(surface.spread(height, even_ways, 10) - height, 0)
    # Lit from above and one side, as a skin raised by the bark's own height would be.
    aside = np.cross(surface.normals, (0, 0, 1))
    light = np.array((0, 0, 0.55), dtype=np.float32) + 0.85 * aside / np.maximum(np.linalg.norm(aside, axis=1, keepdims=True), 0.3)
    climb = np.einsum("nki,ni->nk", surface.steps, light) / surface.lengths * surface.real
    rise = 2 * np.sum((height[surface.beside] - height[:, None]) * climb, axis=1) / np.maximum(surface.real.sum(1), 1)
    lit = np.clip(-rise * RELIEF_METRES, -1, 1)
    random = np.random.default_rng(seed + 1)
    patches = even(surface.spread(random.standard_normal(len(surface.places)).astype(np.float32), even_ways, 220))
    low, north = np.exp(-np.maximum(surface.places[:, 2], 0) / 0.9), 0.5 + 0.5 * surface.normals[:, 1]
    moss = step(0.25, 0.95, 0.85 * low * north + 0.22 * patches + 0.18 * north) * (0.35 + 0.65 * height)
    # Damp by the ground, and shaded where limbs lean out over the trunk.
    overhung = step(0.12, 0.75, -surface.normals[:, 2])
    weather = 1.04 + 0.09 * drift(surface.places) + 0.025 * np.clip(patches, -2, 2) - 0.17 * np.exp(-np.maximum(surface.places[:, 2], 0) / 0.35) - 0.16 * overhung
    return bark_colour(height, hollow, lit, tone, moss, young) * weather[:, None]


def triangles_of(mesh):
    return sum(len(face.vertices) - 2 for face in mesh.polygons)


def simpler(form, name, triangles):
    """A copy of the form in fewer faces that keeps the form's own shading."""
    few = form.copy()
    few.data = form.data.copy()
    few.name = few.data.name = name
    bpy.context.collection.objects.link(few)
    use(few)
    few.modifiers.new("Reduce", "DECIMATE").ratio = triangles / triangles_of(few.data)
    bpy.ops.object.modifier_apply(modifier="Reduce")
    few.data.shade_smooth()
    return few


def shade_like(few, form):
    use(few)
    shading = few.modifiers.new("Shade", "DATA_TRANSFER")
    shading.object, shading.use_loop_data, shading.data_types_loops, shading.loop_mapping = form, True, {"CUSTOM_NORMAL"}, "POLYINTERP_NEAREST"
    bpy.ops.object.modifier_apply(modifier="Shade")


def use(*things):
    bpy.ops.object.select_all(action="DESELECT")
    for thing in things:
        thing.select_set(True)
    bpy.context.view_layer.objects.active = things[-1]


def cut_open(build, branches):
    """Marks the cuts: round each branch where it leaves, and along the side of it that is seen least."""
    middles = np.array([face.calc_center_median() for face in build.faces], dtype=np.float32)
    away = np.array([nearest_on(branch, middles)[0] / (1 + 2 * branch.radii.max()) for branch in branches])
    owner = away.argmin(0)
    for _ in range(4):
        for face in build.faces:
            around = [owner[other.index] for edge in face.edges for other in edge.link_faces if other is not face]
            if around and around.count(owner[face.index]) <= 1:
                owner[face.index] = max(set(around), key=around.count)
    angles, pieces = np.zeros(len(middles)), owner * 100
    for number, branch in enumerate(branches):
        mine = owner == number
        if not mine.any():
            continue
        way = nearest_on(branch, middles[mine])[1]
        closest = np.argmin(np.linalg.norm(middles[mine][:, None] - branch.places[None], axis=2), axis=1)
        nearest = branch.places[closest]
        run = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(branch.places, axis=0), axis=1))])
        share = np.sum((middles[mine] - nearest) * way, axis=1) * branch.way
        pieces[mine] += np.clip((run[closest] + share) / PIECE_METRES, 0, 99).astype(int)
        level = np.linalg.norm(np.diff(branch.places[[0, -1]], axis=0)[0][:2]) > 0.5 * np.ptp(branch.places[:, 2])
        hidden = np.array((0, 0, 1.0) if level else (0, 1.0, 0))
        front = -(hidden - way * (way @ hidden)[:, None])
        side = np.cross(way, front)
        out = middles[mine] - nearest
        angles[mine] = np.arctan2(np.sum(out * side, axis=1), np.sum(out * front, axis=1))
    for edge in build.edges:
        faces = edge.link_faces
        edge.seam = len(faces) == 2 and bool(pieces[faces[0].index] != pieces[faces[1].index] or abs(angles[faces[0].index] - angles[faces[1].index]) > math.pi)


def unfold(few, branches, sharp_below):
    """Lays the skin out flat on one page, finest where players stand beside it."""
    build = bmesh.new()
    build.from_mesh(few.data)
    build.faces.ensure_lookup_table()
    cut_open(build, branches)
    build.to_mesh(few.data)
    build.free()
    few.data.uv_layers.new(name="UVMap")
    use(few)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.unwrap(method="ANGLE_BASED", fill_holes=True, margin=0)
    bpy.ops.object.mode_set(mode="OBJECT")

    build = bmesh.new()
    build.from_mesh(few.data)
    layer = build.loops.layers.uv.active
    seen = set()
    for first in build.faces:
        if first in seen:
            continue
        seen.add(first)
        island, waiting = [], [first]
        while waiting:
            face = waiting.pop()
            island.append(face)
            for edge in face.edges:
                if not edge.seam:
                    for other in edge.link_faces:
                        if other not in seen:
                            seen.add(other)
                            waiting.append(other)
        real = sum(face.calc_area() for face in island)
        flat = sum(abs(sum(a[layer].uv.cross(b[layer].uv) for a, b in zip(face.loops, face.loops[1:] + face.loops[:1]))) / 2 for face in island)
        height = sum(face.calc_center_median().z * face.calc_area() for face in island) / real
        size = math.sqrt(real / max(flat, 1e-9)) * (1.0 if height < sharp_below else max(0.33, 1 - 0.8 * (height - sharp_below)))
        for face in island:
            for loop in face.loops:
                loop[layer].uv *= size
    build.to_mesh(few.data)
    build.free()
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, rotate_method="ANY", scale=True, margin_method="FRACTION", margin=0.005, shape_method="CONCAVE")
    bpy.ops.object.mode_set(mode="OBJECT")


def bake_page(form, few, name):
    """Takes the fine form's colours over to the page. Returns its pixels, the paint running on past every edge."""
    picture = bpy.data.images.new(name, PAGE * 2, PAGE * 2, alpha=False)
    paper, skin = bpy.data.materials.new(name + " page"), bpy.data.materials.new(name + " skin")
    paper.use_nodes = skin.use_nodes = True
    target = paper.node_tree.nodes.new("ShaderNodeTexImage")
    target.image = picture
    paper.node_tree.nodes.active = target
    nodes = skin.node_tree.nodes
    colour, glow = nodes.new("ShaderNodeAttribute"), nodes.new("ShaderNodeEmission")
    colour.attribute_name = "bark"
    skin.node_tree.links.new(colour.outputs["Color"], glow.inputs["Color"])
    skin.node_tree.links.new(glow.outputs["Emission"], nodes["Material Output"].inputs["Surface"])
    for thing, material in ((form, skin), (few, paper)):
        thing.data.materials.clear()
        thing.data.materials.append(material)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device, scene.cycles.samples = "CPU", 4
    use(form, few)
    bpy.ops.object.bake(type="EMIT", use_selected_to_active=True, cage_extrusion=0.05, max_ray_distance=0.12, margin=400, margin_type="EXTEND")
    pixels = np.array(picture.pixels[:], dtype=np.float32).reshape(PAGE, 2, PAGE, 2, 4).mean((1, 3))[..., :3]
    bare = pixels.max(2) <= 0.004
    pixels[bare] = pixels[~bare].mean(0)
    return pixels


def plain_wood(name, joints, bones, thick, triangles):
    """The same form without a page of its own."""
    form = grown_form(name + " form", branches_of(joints, bones, thick), thick)
    wood = simpler(form, name, triangles)
    bpy.data.objects.remove(form)
    return wood


def grow_wood(name, joints, bones, design, triangles):
    """The oak's wood at each number of triangles, the first two on a page of their own. Returns them and the page."""
    branches = branches_of(joints, bones, design["thick"])
    form = grown_form(name + " form", branches, design["thick"])
    levels = [simpler(form, f"{name} wood {level}", count) for level, count in enumerate(triangles)]
    unfold(levels[0], branches, min(design["trunk"] + 0.3, SHARP_BELOW))
    bpy.data.objects.remove(levels[1])
    levels[1] = simpler(levels[0], f"{name} wood 1", triangles[1])
    for level in levels:
        shade_like(level, form)
    use(form)
    form.modifiers.new("Fine", "SUBSURF").levels = 2
    bpy.ops.object.modifier_apply(modifier="Fine")
    colours = paint_bark(Surface(form.data, branches), design["seed"])
    attribute = form.data.color_attributes.new("bark", "FLOAT_COLOR", "POINT")
    attribute.data.foreach_set("color", np.column_stack([(colours / 255) ** 2.2, np.ones(len(colours))]).astype(np.float32).ravel())
    page = bake_page(form, levels[0], name)
    bpy.data.objects.remove(form)
    return levels, page
