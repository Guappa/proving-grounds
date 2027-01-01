"""The one-seat test boat: a pod on two floats, 2.5 m long. Zero is the middle of the hull in still water's surface, as in TestBoat.cs."""
import math

from mathutils import Matrix, Vector

import fittings
from shapes import Model, Shell, curve, on_side, spread

NAME = "TestBoat"
HAND = (0.22, 0.965, 0.24)
TRIANGLES = 21000
FAR_PARTS = {"TestBoatFar": [("TestBoatBody", (0, 0, 0))]}
FAR_TRIANGLES = 4000
FLOOR = 0.28
DASH = (0, 0.76, 0.45)
SILL, CUT_BACK, CUT_FRONT = 27, -0.6, 0.57
FLOAT_ACROSS = 0.5
# Drawn through the panels on purpose; joints.py names whatever else comes out of one.
THROUGH = ("boat.draw_deck", "boat.draw_fin", "boat.draw_windscreen", "fittings.seat", "fittings.lamp", "fittings.antenna", "fittings.rim", "fittings.beacon", "fittings.grab_rail")
PLATE = 0.011

POD = Shell(
    half_width=curve([(-1.13, 0.15), (-1.08, 0.24), (-0.92, 0.35), (-0.5, 0.42), (0.1, 0.42), (0.6, 0.36), (0.95, 0.22), (1.13, 0.095), (1.18, 0.035)]),
    middle=curve([(-1.08, 0.44), (-0.5, 0.42), (0.1, 0.42), (0.7, 0.385), (1.15, 0.31)]),
    above=curve([(-1.13, 0.12), (-1.08, 0.2), (-0.88, 0.39), (-0.62, 0.53), (-0.1, 0.46), (0.55, 0.42), (0.8, 0.28), (1.0, 0.15), (1.13, 0.07), (1.18, 0.025)]),
    below=curve([(-1.13, 0.09), (-1.08, 0.14), (-0.5, 0.25), (0.5, 0.25), (0.9, 0.16), (1.13, 0.06), (1.18, 0.025)]))


def float_shell(across):
    return Shell(
        half_width=curve([(-1.22, 0.12), (-1.08, 0.175), (-0.6, 0.198), (0.4, 0.195), (0.85, 0.14), (1.1, 0.075), (1.235, 0.025)]),
        middle=curve([(-1.22, 0.05), (0.4, 0.04), (0.9, 0.07), (1.235, 0.13)]),
        above=curve([(-1.22, 0.09), (-0.95, 0.15), (0.6, 0.16), (1.0, 0.11), (1.235, 0.035)]),
        below=curve([(-1.22, 0.13), (-0.9, 0.235), (0.35, 0.235), (0.85, 0.18), (1.235, 0.04)]),
        power=2.2, across=across)


def mirrored(low, high):
    """The same stretch round the hull on the right and on the left."""
    return ((low, high), (180 - high, 180 - low))


def spots():
    return {"grips": [((hand * HAND[0], *HAND[1:]), (0, 0, 1), fittings.GRIP_RADIUS) for hand in (-1, 1)]}


def draw(font):
    model, glass = Model("TestBoatBody"), Model("TestBoatGlass")
    for hand in (-1, 1):
        draw_float(model, hand, font)
        draw_deck(model, hand)
        draw_jet(model, hand)
        fittings.lamp(model, POD.at(0.83, 90 - hand * 57, 0.028) + Vector((0, 0.0, 0.085)), (hand * 0.08, -0.03, 1), 0.052, 0.13)
        draw_fin(model, hand)
    draw_pod(model, font)
    draw_cockpit(model)
    draw_windscreen(model, glass)
    return [model], glass


def draw_float(model, hand, font):
    shell = float_shell(hand * FLOAT_ACROSS)
    around = spread(0, 360, 16)
    stops = [-1.22, -1.14, -0.95, -0.6, -0.1, 0.4, 0.65, 0.85, 1.0, 1.12, 1.2, 1.235]
    model.cover(shell, stops, around, "frame")
    for z, way in ((-1.22, -1), (1.235, 1)):
        model.skin([shell.on(z, angle) for angle in around[:-1]], [list(range(16))], "frame", [Vector((0, 0, way))])
    for start, end, steps in ((-1.2, -0.62, 4), (-0.62, 0.36, 4), (0.36, 0.93, 5)):
        model.panel(shell, start, end, 22, 158, "shell", thick=PLATE, corner=0.035, steps=(steps, 5))
        for angles in mirrored(8, 21):
            model.panel(shell, start, end, *angles, "accent", thick=0.006, corner=0.012, chamfer=0.002, steps=(steps, 1))
    # A rubber nose takes the knocks, and a rub rail runs back from it along the outside.
    model.panel(shell, 0.935, 1.2, 18, 162, "rubber", thick=0.02, corner=0.05, chamfer=0.007, steps=(4, 4))
    outside = 0 if hand > 0 else 180
    model.panel(shell, -1.12, 1.16, outside - 7, outside + 7, "rubber", thick=0.022, corner=0.018, chamfer=0.007, steps=(9, 1))
    strip = mirrored(40, 62)[0 if hand > 0 else 1]
    model.panel(shell, 0.5, 0.8, *strip, "hidden", lift=PLATE, thick=0.005, corner=0.02, chamfer=0.0015, steps=(4, 1))
    model.panel(shell, 0.515, 0.785, strip[0] + 5, strip[1] - 5, "glow", lift=PLATE + 0.003, thick=0.005, corner=0.012, chamfer=0.0015, steps=(4, 1))
    fittings.bolts(model, shell, [(z, angle) for z in (-1.15, -0.67, 0.31, 0.41) for angle in (34, 146)], PLATE)
    cleat = shell.at(0.88, 90, PLATE)
    model.box(cleat + Vector((0, 0.01, 0)), (0.022, 0.022, 0.05), "steel", 0.004)
    model.tube([cleat + Vector((0, 0.024, -0.055)), cleat + Vector((0, 0.028, 0)), cleat + Vector((0, 0.024, 0.055))], 0.008, "steel", 8)


def draw_deck(model, hand):
    """The step beside the seat, on two struts between the pod and the float."""
    def edge(z):
        past = min(max(0, abs(z) - 0.66) / 0.201, 1)
        return 0.655 - 0.17 * (1 - math.sqrt(1 - past ** 2))

    def plate(inner, trim, low, high, paint, reach, chamfer):
        stops = [reach * part for part in (-1, -0.985, -0.94, -0.87, -0.77, 0, 0.77, 0.87, 0.94, 0.985, 1)]
        outline = [Vector((hand * min(inner, POD.half_width(z) - 0.07), 0, z)) for z in stops] + [Vector((hand * (edge(z) - trim), 0, z)) for z in reversed(stops)]
        rings = [[point + Vector((0, height, 0)) for point in outline] for height in (low, high - chamfer)]
        middle = Vector((hand * 0.5, 0, 0))
        rings.append([point + (middle - point).normalized() * chamfer * 1.4 + Vector((0, high, 0)) for point in outline])
        model.loft(rings, paint)
    plate(0.30, 0.0, FLOOR - 0.034, FLOOR - 0.004, "shell", 0.86, 0.006)
    plate(0.36, -0.004, FLOOR - 0.027, FLOOR - 0.017, "accent", 0.855, 0.001)
    plate(0.395, 0.035, FLOOR - 0.006, FLOOR + 0.002, "rubber", 0.8, 0.003)
    for row in range(9):
        z = -0.64 + row * 0.16
        model.box((hand * (0.41 + edge(z) - 0.05) / 2, FLOOR + 0.003, z), (edge(z) - 0.05 - 0.41, 0.005, 0.022), "liner", 0)
    for z in (-0.62, 0.5):
        rings = []
        for x, y, long, thick in ((0.26, 0.225, 0.17, 0.035), (0.4, 0.2, 0.14, 0.035), (0.5, 0.15, 0.2, 0.04)):
            rings.append([Vector((hand * x, y, z)) + Vector((hand * math.sin(math.tau * i / 12) * thick * 0.5, math.sin(math.tau * i / 12) * thick, math.cos(math.tau * i / 12) * long / 2)) for i in range(12)])
        model.loft(rings, "frame")
    fittings.grab_rail(model, (hand * 0.62, FLOOR, -0.78), (hand * 0.63, FLOOR, -0.3), (0, 0.17, 0))


def draw_jet(model, hand):
    """Water leaves through a nozzle under the motor housing."""
    origin = Vector((hand * 0.15, 0.235, -1.0))
    back = (0, 0.0, -1)
    model.turned([(-0.34, 0.03), (-0.26, 0.07), (-0.1, 0.092), (0.114, 0.095), (0.118, 0.09)], origin, back, "frame", 16)
    model.turned([(0.02, 0.099), (0.10, 0.099), (0.10, 0.09), (0.02, 0.09)], origin, back, "accent", 16, closed=True)
    model.turned([(0.11, 0.094), (0.205, 0.08), (0.212, 0.074), (0.205, 0.066), (0.125, 0.07)], origin, back, "steel", 16, closed=True)
    model.turned([(0.12, 0.072), (0.123, 0.0)], origin, back, "hole", 16)
    model.turned([(0.122, 0.0695), (0.142, 0.069), (0.142, 0.06), (0.122, 0.06)], origin, back, "glow", 16, closed=True)
    model.turned([(0.121, 0.022), (0.16, 0.02), (0.19, 0.004)], origin, back, "steel", 10)
    for blade in range(5):
        turn = Matrix.Rotation(math.tau * blade / 5, 3, "Z")
        model.box(origin + Vector((0, 0, -0.148)) + turn @ Vector((0, 0.04, 0)), (0.004, 0.05, 0.03), "steel", 0, turn @ Matrix.Rotation(math.radians(25), 3, "Y"))


def draw_fin(model, hand):
    foot, tip = Vector((hand * 0.24, 0.6, -0.95)), Vector((hand * 0.36, 0.86, -1.1))

    def section(centre, chord, thick):
        profile = ((0.5, 0), (0.3, 0.8), (0, 1), (-0.35, 0.6), (-0.5, 0.08), (-0.5, -0.08), (-0.35, -0.6), (0, -1), (0.3, -0.8))
        return [centre + Vector((side * thick, 0, along * chord)) for along, side in profile]
    model.loft([section(foot.lerp(tip, t), 0.24 - 0.11 * t, 0.018 - 0.008 * t) for t in (0, 0.72)], "shell")
    model.loft([section(foot.lerp(tip, t), 0.24 - 0.11 * t, 0.018 - 0.008 * t) for t in (0.735, 0.97)], "accent")
    model.loft([section(foot.lerp(tip, t), 0.23 - 0.11 * t, 0.013 - 0.006 * t) for t in (0.7, 0.75)], "hidden")


def draw_pod(model, font):
    around = spread(0, 360, 28)
    hull = spread(180 - SILL, 360 + SILL, 20)
    rear, middle, front = [-1.13, -1.08, -1.0, -0.86, -0.72, CUT_BACK], [CUT_BACK, -0.4, -0.15, 0.1, 0.35, CUT_FRONT], [CUT_FRONT, 0.68, 0.8, 0.92, 1.03, 1.13, 1.18]
    for stops, angles in ((rear, around), (middle, hull), (front, around)):
        model.cover(POD, stops, angles, "hidden")
    for z, way in ((-1.13, -1), (1.18, 1)):
        model.skin([POD.on(z, angle) for angle in around[:-1]], [list(range(28))], "frame", [Vector((0, 0, way))])

    # The nose: a hatch in the deck between two cheeks, and a rubber tip.
    model.panel(POD, CUT_FRONT, 1.0, 59, 121, "shell", thick=PLATE, corner=0.012, steps=(7, 5))
    for cheek in mirrored(-2, 59):
        model.panel(POD, CUT_FRONT, 1.0, *cheek, "shell", thick=PLATE, corner=0.012, steps=(7, 5))
    for low in mirrored(-9.5, -2):
        model.panel(POD, -0.6, 1.0, *low, "accent", thick=0.007, corner=0.01, chamfer=0.002, steps=(12, 1))
    model.panel(POD, 1.003, 1.13, 5, 175, "rubber", thick=0.018, corner=0.03, chamfer=0.006, steps=(4, 8))
    model.panel(POD, 0.685, 0.93, 69, 111, "shell", lift=PLATE, thick=0.008, corner=0.03, steps=(5, 4))
    for angle in (76, 104):
        fittings.latch(model, POD.at(0.722, angle, PLATE), POD.outward(0.722, angle), (0, 0, -1))
        fittings.hinge(model, POD.at(0.936, angle, PLATE), POD.outward(0.936, angle), 0.045, 0.014)
    fittings.bolts(model, POD, [(z, angle) for z in (0.6, 0.965) for angle in (5, 52, 65, 115, 128, 175)], PLATE)

    # Along the sides, below the sill: one long plate with the plaque that says what the boat does.
    for hand, side in ((1, (-2, SILL - 1)), (-1, (181 - SILL, 182))):
        model.panel(POD, CUT_BACK, CUT_FRONT, *side, "shell", thick=PLATE, corner=0.012, steps=(8, 3))
        angle = 0 if hand > 0 else 180
        plaque = (angle + 1.5, angle + 18) if hand > 0 else (angle - 18, angle - 1.5)
        model.panel(POD, -0.36, 0.2, *plaque, "frame", lift=PLATE, thick=0.005, corner=0.016, chamfer=0.0015, steps=(6, 2))
        fittings.bolts(model, POD, [(z, plaque[1 if hand > 0 else 0] - hand * 2) for z in (-0.56, 0.53)], PLATE)
    model.words("PG-10", 0.085, "letters", on_side(POD, -0.08, 7.5, PLATE + 0.0062), font)

    # The motor housing behind the seat: covers with a perforated vent on each side and a lit slot across the back.
    model.panel(POD, -0.96, CUT_BACK, 60, 120, "shell", thick=PLATE, corner=0.03, steps=(6, 5))
    for side in mirrored(-2, 60):
        model.panel(POD, -0.96, CUT_BACK, *side, "shell", thick=PLATE, corner=0.03, steps=(6, 5))
    for side in mirrored(14, 44):
        fittings.vent(model, POD, -0.84, -0.635, *side, PLATE, 6, 4, 0.0095)
    model.panel(POD, -1.07, -0.963, 12, 168, "frame", thick=PLATE, corner=0.02, steps=(3, 9))
    model.panel(POD, -1.04, -1.0, 48, 132, "glow", lift=PLATE - 0.001, thick=0.004, corner=0.016, chamfer=0.0015, steps=(2, 8))
    model.panel(POD, -0.9, -0.67, 74, 106, "shell", lift=PLATE, thick=0.007, corner=0.025, steps=(4, 3))
    for angle in (79, 101):
        fittings.latch(model, POD.at(-0.864, angle, PLATE), POD.outward(-0.864, angle), (0, 0, -1))
    fittings.bolts(model, POD, [(z, angle) for z in (-0.92, -0.64) for angle in (4, 54, 66, 114, 126, 176)], PLATE)
    for side in (52, 128):
        model.words("NO STEP", 0.028, "ink", on_side(POD, -0.76, side, PLATE + 0.0008), font)
    fittings.antenna(model, POD.at(-0.8, 64, PLATE), POD.at(-0.8, 64, PLATE) + Vector((0.05, 0.52, -0.12)))
    fittings.beacon(model, POD.at(-0.8, 116, PLATE), 0.02)
    # The stern's round end cap is the motor's air outlet.
    middle = Vector((0, POD.middle(-1.13) + 0.01, -1.13))
    model.turned([(-0.01, 0.1), (0.012, 0.1), (0.018, 0.092), (0.018, 0.082), (0.004, 0.078), (0.004, 0)], middle, (0, 0, -1), "frame", 20)
    model.turned([(0.013, 0.1005), (0.019, 0.0925), (0.0195, 0.0815), (0.012, 0.0815)], middle, (0, 0, -1), "steel", 20, closed=True)
    for ring, count in ((0.0, 1), (0.026, 6), (0.054, 12)):
        for index in range(count):
            angle = math.tau * index / count
            model.disc(middle + Vector((math.sin(angle) * ring, math.cos(angle) * ring, -0.0046)), (0, 0, -1), 0.0085, "hole", 6)
    fittings.grab_rail(model, POD.at(0.99, 72, PLATE), POD.at(0.99, 108, PLATE), (0, 0.05, 0.03), 0.009)


def draw_cockpit(model):
    stops = [CUT_BACK, -0.4, -0.15, 0.1, 0.35, CUT_FRONT]
    inside = -0.03
    foot = -24
    for low, high in ((foot, SILL), (180 - SILL, 180 - foot)):
        model.cover(POD, stops, spread(low, high, 6), "liner", lift=inside, inside=True)
    rows = [[POD.at(z, foot, inside), POD.at(z, 180 - foot, inside)] for z in stops]
    model.sheet(rows, "rubber", lambda row, column: Vector((0, 1, 0)))
    level = POD.at(0, foot, inside).y
    for row in range(5):
        rib = model.land((0, level, -0.02 + row * 0.08), (0, 1, 0))[0]
        model.box(rib + Vector((0, 0.002, 0)), (0.42, 0.012, 0.018), "liner", 0)
    for z, way in ((CUT_FRONT, -1), (CUT_BACK, 1)):
        ring = [POD.at(z, angle, -0.004) for angle in spread(0, 360, 28)[:-1]]
        model.skin(ring, [list(range(28))], "liner", [Vector((0, 0, way))])

    fittings.rim(model, POD, stops, SILL, 0.023, inside, front_steps=8, bend=0.028)
    fittings.seat(model, FLOOR, -0.12, -0.52, True)
    fittings.dash(model, DASH, 0.54, narrowing=(CUT_FRONT - 0.019, 0.22))
    model.box((0, 0.5, 0.53), (0.34, 0.42, 0.06), "frame", 0.012)
    fittings.control_sticks(model, (0.235, 0.7, 0.375), HAND)


def draw_windscreen(model, glass):
    angles = spread(SILL + 3, 177 - SILL, 18)

    def foot(angle):
        turn = math.sin(math.pi * (angle - angles[0]) / (angles[-1] - angles[0]))
        return POD.at(0.47 + 0.19 * turn ** 0.5, angle, PLATE + 0.004), turn

    def row(share):
        made = []
        for angle in angles:
            base, turn = foot(angle)
            made.append(base + Vector((-base.x * 0.1 * share * turn, (0.055 + 0.29 * turn) * share, -(0.05 + 0.2 * turn) * share ** 1.4)))
        return made
    rows = [row(share) for share in (0, 0.33, 0.67, 1)]

    def outward(row_index, column):
        point = rows[row_index][column]
        return Vector((point.x, 0.25, 0.4))
    glass.sheet(rows, "CraftGlass", outward)
    glass.sheet(rows, "CraftGlass", lambda row_index, column: -outward(row_index, column))
    model.tube(rows[0], 0.012, "rubber", 6)
    model.tube(rows[-1], 0.009, "frame", 8)
    for column in (0, -1):
        model.tube([row_points[column] for row_points in rows], 0.009, "frame", 6)
