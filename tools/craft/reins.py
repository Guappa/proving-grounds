"""The frost gun's shell, named after the reins it was drawn for: one upright handle with an ice core in its nose, 0.2 m long, built like the boat and the cart. Zero is the middle of the grip, z the way of the ride; it mirrors itself, so either hand fits."""
import math
import random
from pathlib import Path

import bpy
import numpy
from mathutils import Matrix, Vector, noise

import paints
from shapes import Model, Shell, curve, spread, to_blender

NAME = "FrostReins"
TRIANGLES = 9000
# How the grip leans, and its size; Assets/TestField/Editor/Experiments/FrostGun.cs places the hand by the same figures.
GRIP_LEAN, GRIP_LENGTH, GRIP_RADIUS = Vector((0, 0.94, 0.342)).normalized(), 0.118, 0.0172
BACK, SPLIT, FRONT = -0.046, 0.026, 0.074
PLATE, SILL = 0.0022, -24
# Where the lettering stands, on the flat of the rear cover. The logo has the rest: Assets/TestField/Editor/Experiments/FrostGun.cs
# paints it at the left of the lettering, whichever side is seen.
COVER_MIDDLE, LETTERS_ALONG = -0.0065, 0.0131
POD = Shell(curve([(BACK, 0.0225), (-0.02, 0.0285), (0.03, 0.031), (0.055, 0.0295), (FRONT, 0.0245)]),
            curve([(BACK, 0.098), (0.02, 0.1), (FRONT, 0.1)]),
            curve([(BACK, 0.017), (-0.02, 0.0255), (0.03, 0.03), (0.055, 0.028), (FRONT, 0.0235)]),
            curve([(BACK, 0.0165), (-0.01, 0.0215), (0.03, 0.0235), (0.055, 0.0228), (FRONT, 0.0205)]), 2.5)
NOSE = Vector((0, 0.1, FRONT))
AHEAD, UP, RIGHT = Vector((0, 0, 1)), Vector((0, 1, 0)), Vector((1, 0, 0))
FROST, FROST_SIDE = "FrostCreep", 512
FROST_LIFT = 0.0006


def draw(font):
    model, ice, trigger = Model(NAME + "Body"), Model(NAME + "Ice"), Model(NAME + "Trigger")
    draw_grip(model)
    draw_guard(model)
    draw_pod(model, font)
    draw_screen(model)
    draw_nose(model)
    draw_trigger(trigger)
    draw_ice(ice)
    return [model, ice, trigger], FrostCreep()


def draw_grip(model):
    half = GRIP_LENGTH / 2

    def turned(profile, paint, sides=18):
        model.turned(profile, (0, 0, 0), GRIP_LEAN, paint, sides)
    ribs = []
    for along in spread(-half + 0.014, half - 0.015, 5):
        ribs += [(along - 0.0058, GRIP_RADIUS), (along - 0.0036, GRIP_RADIUS + 0.0014), (along + 0.0036, GRIP_RADIUS + 0.0014), (along + 0.0058, GRIP_RADIUS)]
    turned([(-half, GRIP_RADIUS - 0.001), (-half + 0.004, GRIP_RADIUS)] + ribs + [(half - 0.003, GRIP_RADIUS), (half, GRIP_RADIUS - 0.001)], "rubber")
    # The neck runs up into the housing.
    turned([(half - 0.0005, 0.0165), (half + 0.0015, 0.0197), (half + 0.009, 0.0197), (half + 0.013, 0.0175), (half + 0.034, 0.0175)], "frame")
    turned([(-half - 0.012, 0.0185), (-half - 0.01, 0.0208), (-half - 0.001, 0.0208), (-half + 0.001, 0.0185)], "accent")
    turned([(-half - 0.023, 0.0), (-half - 0.0225, 0.0115), (-half - 0.0195, 0.0168), (-half - 0.0135, 0.0195), (-half - 0.0118, 0.0185)], "frame")


def draw_guard(model):
    """A bow ahead of the fingers, from under the nose to the foot of the grip."""
    foot = -GRIP_LEAN * (GRIP_LENGTH / 2 + 0.016)
    path = smooth([(0, 0.086, 0.06), (0, 0.062, 0.0685), (0, 0.022, 0.0705), (0, -0.02, 0.059), (0, -0.052, 0.036), foot + Vector((0, 0, 0.012))], 5)
    rings = []
    for index, point in enumerate(path):
        way = (path[min(index + 1, len(path) - 1)] - path[max(index - 1, 0)]).normalized()
        out = way.cross(RIGHT)
        rings.append([point + RIGHT * math.cos(math.tau * i / 12) * 0.0068 + out * math.sin(math.tau * i / 12) * 0.0042 for i in range(12)])
    model.loft(rings, "frame")
    rows, ways = [], []
    for index in range(6, 14):
        way = (path[index + 1] - path[index - 1]).normalized()
        out = way.cross(RIGHT)
        out = out if out.z > 0 else -out
        rows.append([path[index] + out * 0.0042 + RIGHT * side * 0.0024 for side in (-1, 1)])
        ways.append(out)
    model.sheet(rows, "accent", lambda row, column: ways[row])


def smooth(points, steps):
    """A Catmull-Rom line through the points."""
    points = [Vector(point) for point in points]
    ends = [points[0] * 2 - points[1]] + points + [points[-1] * 2 - points[-2]]
    made = []
    for a, b, c, d in zip(ends, ends[1:], ends[2:], ends[3:]):
        for t in spread(0, 1, steps)[:-1]:
            made.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return made + [points[-1]]


def draw_trigger(model):
    """A lever for the index finger, high on the front of the grip."""
    ahead = (AHEAD - GRIP_LEAN * GRIP_LEAN.z).normalized()
    foot = GRIP_LEAN * (GRIP_LENGTH / 2 + 0.003)
    rings = []
    for down, out, wide, thick in ((0.0, 0.0125, 0.0055, 0.004), (0.005, 0.021, 0.006, 0.0042), (0.013, 0.0275, 0.0066, 0.0036), (0.022, 0.0285, 0.007, 0.0032),
                                   (0.031, 0.0285, 0.0066, 0.003), (0.038, 0.031, 0.0052, 0.0026)):
        centre = foot - GRIP_LEAN * down + ahead * out
        rings.append([centre + RIGHT * math.cos(math.tau * i / 12) * wide + ahead * math.sin(math.tau * i / 12) * thick for i in range(12)])
    model.loft(rings, "accent")


def draw_pod(model, font):
    """White plates over a dark hull, as on the boat."""
    around = spread(0, 360, 32)
    model.cover(POD, [BACK, -0.03, -0.01, 0.01, SPLIT, 0.045, 0.06, FRONT], around, "frame")
    for z, way in ((BACK, -1), (FRONT, 1)):
        model.skin([POD.on(z, angle) for angle in around[:-1]], [list(range(32))], "frame", [Vector((0, 0, way))])

    def plate(start, end, low, high, paint="shell", lift=0.0, thick=PLATE, corner=0.007, steps=(6, 10), gap=0.0006):
        model.panel(POD, start, end, low, high, paint, lift=lift, thick=thick, corner=corner, gap=gap, chamfer=min(0.0008, thick * 0.4), steps=steps)
    plate(BACK + 0.007, SPLIT, SILL, 180 - SILL, steps=(7, 14))
    plate(SPLIT + 0.0045, FRONT - 0.002, SILL, 180 - SILL, steps=(5, 14))
    # Amber shows in the joint between the two covers and in a line under each.
    model.cover(POD, [SPLIT + 0.0006, SPLIT + 0.0039], spread(SILL, 180 - SILL, 20), "accent", 0.0009)
    for low, high in ((SILL - 9, SILL - 1), (181 - SILL, 189 - SILL)):
        plate(BACK + 0.008, FRONT - 0.006, low, high, "accent", thick=0.0014, corner=0.001, steps=(8, 1), gap=0.0003)
    for low, high in ((14, 23), (157, 166)):
        plate(SPLIT + 0.01, FRONT - 0.008, low, high, "glow", lift=PLATE - 0.0003, thick=0.0008, corner=0.0018, steps=(5, 1), gap=0.0002)
    for z in (BACK + 0.013, SPLIT - 0.005):
        for angle in (48, 132):
            model.disc(POD.at(z, angle, PLATE - 0.0002), POD.outward(z, angle), 0.0017, "steel", 6, 0.0009)
    for side in (1, -1):
        along = COVER_MIDDLE + side * LETTERS_ALONG
        model.words("PG-05", 0.0096, "ink", on_flat(along, 0.1072, side), font)
        model.words("1.2 KG", 0.0072, "ink", on_flat(along, 0.0978, side), font)


def on_flat(along, height, side):
    """Lettering on the cover's side, true to its proportions when seen straight from that side."""
    def place(right, up):
        z, tall = along + side * right, height + up - POD.middle(along)
        reach = POD.above(z) if tall > 0 else POD.below(z)
        angle = math.copysign(math.degrees(math.asin((abs(tall) / reach) ** (POD.power / 2))), tall)
        angle = angle if side > 0 else 180 - angle
        return POD.at(z, angle, PLATE + 0.0003), POD.outward(z, angle)
    return place


def draw_screen(model):
    """A small screen on the back of the housing, facing the rider like the ones on the boat's dash."""
    turn = Matrix.Rotation(math.radians(-52), 3, "X")
    face, high = turn @ UP, turn @ AHEAD
    centre = Vector((0, 0.111, BACK - 0.001))
    model.box(centre - face * 0.005, (0.046, 0.013, 0.038), "frame", 0.003, turn)
    model.box(centre + face * 0.0018, (0.037, 0.001, 0.028), "screen", 0.0003, turn)
    for index, tall in enumerate((0.006, 0.010, 0.014, 0.018, 0.012)):
        middle = centre + face * 0.0026 + RIGHT * (index - 2) * 0.0062 + high * (-0.0105 + tall / 2)
        model.skin([middle + RIGHT * x * 0.0019 + high * y * tall / 2 for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [[0, 1, 2, 3]], "glow", [face])


def draw_nose(model):
    model.turned([(-0.004, 0.0262), (-0.002, 0.0288), (0.009, 0.0288), (0.0125, 0.0262), (0.0125, 0.0212), (0.001, 0.0195), (0.001, 0.0)], NOSE, AHEAD, "frame", 32)
    model.turned([(0.0025, 0.0286), (0.0025, 0.0296), (0.006, 0.0296), (0.006, 0.0286)], NOSE, AHEAD, "accent", 32, closed=True)
    # Four claws hold the core.
    for index in range(4):
        angle = math.radians(45 + 90 * index)
        spoke = RIGHT * math.sin(angle) + UP * math.cos(angle)
        about = spoke.cross(AHEAD)
        rings = []
        for out, along, wide, thick in ((0.0236, 0.009, 0.0052, 0.0026), (0.0232, 0.017, 0.0044, 0.0025), (0.0196, 0.026, 0.0032, 0.002), (0.0158, 0.032, 0.0018, 0.0012)):
            centre = NOSE + spoke * out + AHEAD * along
            rings.append([centre + about * x * wide + spoke * y * thick for x, y in ((1, -0.6), (1, 0.6), (0.6, 1), (-0.6, 1), (-1, 0.6), (-1, -0.6), (-0.6, -1), (0.6, -1))])
        model.loft(rings, "steel")


def crystal(model, foot, way, length, radius, paint, seed, sides=6, shoulder=0.68, tail=0.0):
    """A six-sided ice crystal with an uneven point; every face stays flat."""
    pick = random.Random(seed)
    way, foot = Vector(way).normalized(), Vector(foot)
    side = way.orthogonal().normalized()
    other = way.cross(side)
    turn = pick.uniform(0, math.tau)

    def ring(along, size, uneven):
        return [foot + way * (along + pick.uniform(-uneven, uneven) * length)
                + (side * math.cos(turn + math.tau * i / sides) + other * math.sin(turn + math.tau * i / sides)) * size * factors[i] for i in range(sides)]
    factors = [pick.uniform(0.82, 1.12) for _ in range(sides)]
    rings = [ring(0, radius * 0.8, 0), ring(length * 0.3, radius, 0.01), ring(length * shoulder, radius * 0.8, 0.06)]
    tip = foot + way * length + side * pick.uniform(-0.25, 0.25) * radius
    end = foot - way * tail
    faces = [[ring_a[i], ring_a[(i + 1) % sides], ring_b[(i + 1) % sides], ring_b[i]] for ring_a, ring_b in zip(rings, rings[1:]) for i in range(sides)]
    faces += [[rings[-1][i], rings[-1][(i + 1) % sides], tip] for i in range(sides)]
    faces += [[rings[0][(i + 1) % sides], rings[0][i], end] for i in range(sides)]
    for face in faces:
        middle = sum(face, Vector()) / len(face)
        axis = foot + way * (middle - foot).dot(way)
        model.skin(face, [list(range(len(face)))], paint, [middle - axis + way * 1e-5])


def draw_ice(model):
    crystal(model, NOSE + AHEAD * 0.001, AHEAD, 0.076, 0.0165, "core", 3)
    for index in range(4):
        angle = math.radians(90 * index)
        spoke = RIGHT * math.sin(angle) + UP * math.cos(angle)
        crystal(model, NOSE + AHEAD * 0.004 + spoke * 0.0165, AHEAD + spoke * 0.42, 0.036 + 0.007 * (index % 2), 0.0062, "ice", 20 + index)


def frost_picture(path):
    """Colour in RGB; in alpha when each spot freezes, so a falling cutoff lets the frost creep out from the hub."""
    side = FROST_SIDE
    across_map, along_map = numpy.meshgrid(numpy.arange(side) / side, numpy.arange(side) / side)
    pick = numpy.random.default_rng(5)
    ferns = numpy.zeros((side, side), dtype=numpy.float32)
    for scale, weight in ((22, 0.42), (60, 0.34), (150, 0.24)):
        seeds = pick.random((scale * 3, 2)).astype(numpy.float32)
        nearest = numpy.full((2, side, side), 9.0, dtype=numpy.float32)
        for u, v in seeds:
            off_u, off_v = numpy.abs(across_map - u), numpy.abs(along_map - v)
            reach = numpy.sqrt(numpy.minimum(off_u, 1 - off_u) ** 2 + numpy.minimum(off_v, 1 - off_v) ** 2)
            nearest[1] = numpy.minimum(nearest[1], numpy.maximum(nearest[0], reach))
            nearest[0] = numpy.minimum(nearest[0], reach)
        edge = (nearest[1] - nearest[0]) * math.sqrt(scale * 3)
        ferns += weight * (1 - numpy.clip(edge * 1.5, 0, 1))
    ferns = (ferns - ferns.min()) / (ferns.max() - ferns.min())
    order = 0.9 - 0.62 * across_map + 0.5 * (ferns - 0.4)
    white, blue = numpy.array((0.95, 0.985, 1.0)), numpy.array((0.42, 0.74, 0.89))
    colour = blue + (white - blue) * numpy.clip(0.1 + 1.5 * ferns, 0, 1)[:, :, None]
    paints.save(path, colour, numpy.clip(order, 0.02, 0.98))


class FrostCreep:
    """A crust over the housing, with small icicles, mapped by how far from the core each spot lies."""

    def __init__(self):
        self.faces, self.maps = [], []

    def _face(self, corners, outward):
        normal = (corners[1][0] - corners[0][0]).cross(corners[2][0] - corners[0][0])
        ordered = corners if normal.dot(outward) >= 0 else corners[::-1]
        self.faces.append([to_blender(point) for point, _ in ordered][::-1])
        self.maps.append([place for _, place in ordered][::-1])

    @staticmethod
    def _place(z, angle):
        return 0.04 + 0.92 * (FRONT - z) / (FRONT - BACK), angle / 360

    def _crust(self):
        stops, angles = spread(BACK + 0.005, FRONT - 0.003, 26), spread(SILL + 2, 178 - SILL, 34)

        def corner(row, column):
            z, angle = stops[row], angles[column]
            inward = min(1, row, len(stops) - 1 - row, column, len(angles) - 1 - column)
            rough = max(noise.noise(POD.on(z, angle) * 130) + 0.35, 0) * 0.0013 * inward
            return POD.at(z, angle, PLATE + FROST_LIFT + rough), self._place(z, angle)
        for row in range(len(stops) - 1):
            for column in range(len(angles) - 1):
                corners = [corner(row, column), corner(row, column + 1), corner(row + 1, column + 1), corner(row + 1, column)]
                self._face(corners, POD.outward((stops[row] + stops[row + 1]) / 2, (angles[column] + angles[column + 1]) / 2))

    def _needles(self):
        pick = random.Random(11)
        for _ in range(26):
            z, angle = pick.uniform(BACK + 0.03, FRONT - 0.006), pick.choice((SILL + 1, 179 - SILL)) + pick.uniform(-3, 3)
            foot, grows = POD.at(z, angle, PLATE * 0.6), (POD.outward(z, angle) * 0.35 - UP).normalized()
            length, wide = pick.uniform(0.005, 0.014), pick.uniform(0.0013, 0.0023)
            first = grows.orthogonal().normalized()
            second = grows.cross(first)
            base = [foot + (first * math.cos(math.tau * i / 4) + second * math.sin(math.tau * i / 4)) * wide for i in range(4)]
            u, _ = self._place(z, angle)
            v = pick.random()
            for i in range(4):
                corners = [(base[i], (u, v)), (base[(i + 1) % 4], (u, v + 0.02)), (foot + grows * length, (min(u + 0.12, 0.99), v + 0.01))]
                self._face(corners, sum((point for point, _ in corners), Vector()) / 3 - foot - grows * length * 0.3)

    def finish(self, looks):
        self._crust()
        self._needles()
        points = [point for face in self.faces for point in face]
        starts = numpy.cumsum([0] + [len(face) for face in self.faces])
        mesh = bpy.data.meshes.new(NAME + "Frost")
        mesh.from_pydata(points, [], [list(range(a, b)) for a, b in zip(starts, starts[1:])])
        layer = mesh.uv_layers.new(name=paints.ATLAS_UV).uv
        for corner, place in enumerate(place for face in self.maps for place in face):
            layer[corner].vector = place
        made = bpy.data.objects.new(mesh.name, mesh)
        bpy.context.collection.objects.link(made)
        bpy.context.view_layer.objects.active = made
        weld = made.modifiers.new("Weld", "WELD")
        weld.merge_threshold = 1e-5
        triangulate = made.modifiers.new("Triangulate", "TRIANGULATE")
        for modifier in (weld, triangulate):
            bpy.ops.object.modifier_apply(modifier=modifier.name)
        mesh.shade_smooth()
        mesh.set_sharp_from_angle(angle=math.radians(38))
        picture = Path(__file__).resolve().parents[2] / f"Assets/TestField/Textures/Vehicles/{NAME}Frost.png"
        frost_picture(picture)
        mesh.materials.append(self._look(picture))
        return made

    @staticmethod
    def _look(picture):
        made = bpy.data.materials.new(FROST)
        made.use_nodes = True
        tree = made.node_tree
        surface = tree.nodes["Principled BSDF"]
        surface.inputs["Roughness"].default_value = 0.45
        shown = tree.nodes.new("ShaderNodeTexImage")
        shown.image = bpy.data.images.load(str(picture))
        shown.image.alpha_mode = "CHANNEL_PACKED"
        cut = tree.nodes.new("ShaderNodeMath")
        cut.name, cut.operation = "Cutoff", "GREATER_THAN"
        cut.inputs[1].default_value = 1
        tree.links.new(shown.outputs["Color"], surface.inputs["Base Color"])
        tree.links.new(shown.outputs["Alpha"], cut.inputs[0])
        tree.links.new(cut.outputs[0], surface.inputs["Alpha"])
        return made
