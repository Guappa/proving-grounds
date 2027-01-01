"""The one-seat hill cart: a body on four sprung wheels, 1.8 m long. Zero is on the ground under its middle, as in HillCart.cs."""
import math

from mathutils import Matrix, Vector

import fittings
from shapes import Model, Shell, curve, on_side, spread

NAME = "HillCart"
TRIANGLES = 21500
FLOOR = 0.3
DASH, DASH_WIDTH = (0, 0.78, 0.45), 0.54
WHEEL_RADIUS, WHEEL_WIDTH, WHEEL_ACROSS, AXLE_ALONG = 0.16, 0.13, 0.415, 0.42
AXLES = (AXLE_ALONG, -AXLE_ALONG)
SILL, CUT_BACK, CUT_FRONT = 27, -0.6, 0.55
COWL_FROM = SILL + 6.5 * 0.028 / 0.045
PLATE = 0.011
BEAM = 0.62
# Where HillCart.cs puts each part, for the far model.
FAR_PARTS = {"HillCartFar": [("HillCartBody", (0, 0, 0)), ("HillCartAxle", (0, 0.16, 0.42)), ("HillCartAxle", (0, 0.16, -0.42))]}
FAR_TRIANGLES = 5000
CAGE_TOP, CAGE_ALONG = 1.63, -0.66
# The right rail under the body, from the rear bumper to the front one: across, up and along.
RAIL = [(0.17, 0.3, -0.835), (0.178, 0.29, -0.76), (0.2, 0.25, -0.62), (0.21, 0.225, -0.3), (0.21, 0.225, 0.4), (0.17, 0.27, 0.86)]
# Drawn through the panels on purpose; joints.py names whatever else comes out of one.
THROUGH = ("cart.draw_cage", "fittings.lamp", "fittings.antenna", "fittings.rim", "fittings.beacon", "fittings.seat")

BODY = Shell(
    half_width=curve([(-0.86, 0.13), (-0.8, 0.22), (-0.6, 0.31), (-0.2, 0.335), (0.35, 0.33), (0.62, 0.28), (0.82, 0.19), (0.9, 0.09)]),
    middle=curve([(-0.86, 0.48), (-0.5, 0.46), (0.3, 0.46), (0.9, 0.38)]),
    above=curve([(-0.86, 0.12), (-0.8, 0.22), (-0.62, 0.44), (-0.1, 0.42), (0.55, 0.41), (0.72, 0.27), (0.84, 0.15), (0.9, 0.06)]),
    below=curve([(-0.86, 0.1), (-0.8, 0.16), (-0.55, 0.25), (0.5, 0.25), (0.8, 0.14), (0.9, 0.05)]))


class Arch(Shell):
    """A mudguard round a wheel: the first number runs across the cart, the angle round the axle."""

    def __init__(self, hand, along, radius):
        self.hand, self.along, self.radius = hand, along, radius

    def on(self, side, angle):
        turn = math.radians(angle)
        return Vector((self.hand * WHEEL_ACROSS + side, WHEEL_RADIUS + math.sin(turn) * self.radius, self.along + math.cos(turn) * self.radius))

    def outward(self, side, angle):
        turn = math.radians(angle)
        return Vector((0, math.sin(turn), math.cos(turn)))


def lamps():
    """Where each lamp stands, the way it shines and its radius: two on the body, two on the light bar."""
    low = [(BODY.at(0.7, 90 - hand * 62, 0.02) + Vector((0, 0, 0.1)), (hand * 0.06, -0.05, 1), 0.05) for hand in (-1, 1)]
    high = [(Vector((hand * 0.105, CAGE_TOP + 0.045, CAGE_ALONG + 0.035)), (hand * 0.05, -0.06, 1), 0.036) for hand in (-1, 1)]
    return low, high


def grips():
    return [Vector((hand * 0.22, 0.985, 0.24)) for hand in (-1, 1)]


def spots():
    low, high = lamps()
    return {"lamps": low + high, "grips": [(grip, (0, 0, 1), fittings.GRIP_RADIUS) for grip in grips()], "screens": fittings.screens(DASH, DASH_WIDTH)}


def on_rail(hand, along):
    start, end = next(pair for pair in zip(RAIL, RAIL[1:]) if pair[0][2] <= along <= pair[1][2])
    point = Vector(start).lerp(Vector(end), (along - start[2]) / (end[2] - start[2]))
    return Vector((hand * point.x, point.y, point.z))


def mirrored(low, high):
    return ((low, high), (180 - high, 180 - low))


def draw(font):
    body, axle = Model("HillCartBody"), Model("HillCartAxle")
    draw_shell(body, font)
    draw_cockpit(body, font)
    draw_frame(body)
    draw_cage(body)
    for hand, lamp in zip((-1, 1), lamps()[0]):
        fittings.lamp(body, *lamp, 0.13)
        for along in (AXLE_ALONG, -AXLE_ALONG):
            draw_corner(body, hand, along)
        draw_wheel(axle, hand)
    axle.tube([(-WHEEL_ACROSS, 0, 0), (WHEEL_ACROSS, 0, 0)], 0.016, "steel", 10)
    return [body, axle], None


def draw_shell(model, font):
    around = spread(0, 360, 24)
    hull = spread(180 - SILL, 360 + SILL, 16)
    rear, middle, front = [-0.86, -0.8, -0.7, CUT_BACK], [CUT_BACK, -0.3, 0.0, 0.3, CUT_FRONT], [CUT_FRONT, 0.66, 0.76, 0.84, 0.9]
    for stops, angles in ((rear, around), (middle, hull), (front, around)):
        model.cover(BODY, stops, angles, "hidden")
    for z, way in ((-0.86, -1), (0.9, 1)):
        model.skin([BODY.on(z, angle) for angle in around[:-1]], [list(range(24))], "frame", [Vector((0, 0, way))])

    model.panel(BODY, CUT_FRONT, 0.82, 57, 123, "shell", thick=PLATE, corner=0.012, steps=(5, 5))
    for cheek in mirrored(-4, 57):
        model.panel(BODY, CUT_FRONT, 0.82, *cheek, "shell", thick=PLATE, corner=0.012, steps=(5, 5))
    for low in mirrored(-13, -4):
        model.panel(BODY, -0.68, 0.8, *low, "accent", thick=0.007, corner=0.01, chamfer=0.002, steps=(9, 1))
    # The grille takes in air for the motor; the bumper stands before it.
    model.panel(BODY, 0.823, 0.885, 10, 170, "frame", thick=0.012, corner=0.02, chamfer=0.003, steps=(2, 7))
    for angle in spread(34, 146, 8):
        model.panel(BODY, 0.832, 0.876, angle - 3.4, angle + 3.4, "hole", lift=0.0085, thick=0.004, corner=0.005, chamfer=0.0005, steps=(1, 1))
    model.panel(BODY, 0.6, 0.77, 66, 114, "shell", lift=PLATE, thick=0.007, corner=0.022, steps=(4, 3))
    for angle in (74, 106):
        fittings.latch(model, BODY.at(0.636, angle, PLATE), BODY.outward(0.636, angle), (0, 0, -1))
        fittings.hinge(model, BODY.at(0.775, angle, PLATE), BODY.outward(0.775, angle), 0.04, 0.012)
    fittings.bolts(model, BODY, [(z, angle) for z, angles in ((0.592, (4, 176)), (0.665, (50, 62, 118, 130)), (0.795, (4, 50, 62, 118, 130, 176))) for angle in angles], PLATE)

    for hand, side in ((1, (-4, SILL - 1)), (-1, (181 - SILL, 184))):
        model.panel(BODY, CUT_BACK, CUT_FRONT, *side, "shell", thick=PLATE, corner=0.012, steps=(7, 3))
        angle = 0 if hand > 0 else 180
        plaque = (angle + 1, angle + 17.5) if hand > 0 else (angle - 17.5, angle - 1)
        model.panel(BODY, -0.3, 0.26, *plaque, "frame", lift=PLATE, thick=0.005, corner=0.016, chamfer=0.0015, steps=(5, 2))
        fittings.bolts(model, BODY, [(z, plaque[1 if hand > 0 else 0] - hand * 2) for z in (-0.56, 0.51)], PLATE)
    model.words("PG-09", 0.08, "letters", on_side(BODY, -0.02, 7, PLATE + 0.0062), font)

    for side in mirrored(-4, 60):
        model.panel(BODY, -0.77, CUT_BACK, *side, "shell", thick=PLATE, corner=0.028, steps=(4, 5))
    model.panel(BODY, -0.77, CUT_BACK, 60, 120, "shell", thick=PLATE, corner=0.028, steps=(4, 4))
    for side in mirrored(8, 44):
        fittings.vent(model, BODY, -0.745, -0.625, *side, PLATE, 4, 5, 0.008)
    model.panel(BODY, -0.845, -0.773, 15, 165, "frame", thick=PLATE, corner=0.018, steps=(2, 8))
    model.panel(BODY, -0.825, -0.793, 45, 135, "glow", lift=PLATE - 0.001, thick=0.004, corner=0.012, chamfer=0.0015, steps=(2, 7))
    # Spare cell in a round housing, held by two clips.
    middle = Vector((0, BODY.middle(-0.86) + 0.01, -0.86))
    model.turned([(-0.02, 0.1), (0.05, 0.1), (0.062, 0.088), (0.062, 0.05), (0.056, 0.045), (0.056, 0)], middle, (0, 0, -1), "frame", 18)
    model.turned([(0.02, 0.1005), (0.02, 0.1035), (0.034, 0.1035), (0.034, 0.1005)], middle, (0, 0, -1), "accent", 18, closed=True)
    model.turned([(0.0565, 0.03), (0.06, 0.03), (0.064, 0.018), (0.065, 0)], middle, (0, 0, -1), "glow", 12)
    for index in range(6):
        turn = Matrix.Rotation(math.tau * index / 6, 3, "Z")
        model.disc(middle + turn @ Vector((0, 0.069, -0.0625)), (0, 0, -1), 0.0065, "steel", 6, 0.003)


def draw_cockpit(model, font):
    stops = [CUT_BACK, -0.3, 0.0, 0.3, CUT_FRONT]
    inside, foot = -0.026, -44
    for low, high in ((foot, SILL), (180 - SILL, 180 - foot)):
        model.cover(BODY, stops, spread(low, high, 5), "liner", lift=inside, inside=True)
    model.sheet([[BODY.at(z, foot, inside), BODY.at(z, 180 - foot, inside)] for z in stops], "rubber", lambda row, column: Vector((0, 1, 0)))
    level = BODY.at(0, foot, inside).y
    for row in range(5):
        model.box((0, level + 0.004, -0.02 + row * 0.075), (0.38, 0.008, 0.018), "liner", 0)
    for z, way in ((CUT_FRONT, -1), (CUT_BACK, 1)):
        model.skin([BODY.at(z, angle, -0.004) for angle in spread(0, 360, 24)[:-1]], [list(range(24))], "liner", [Vector((0, 0, way))])
    fittings.rim(model, BODY, stops, SILL, 0.021, inside, front_steps=10, bend=0.028, ahead=cowl_edge)
    draw_cowl(model)
    fittings.seat(model, FLOOR, -0.12, -0.52, False)
    fittings.dash(model, DASH, DASH_WIDTH, font, narrowing=(CUT_FRONT - 0.017, 0.2))
    model.box((0, 0.53, 0.52), (0.3, 0.42, 0.06), "frame", 0.012)
    draw_steering(model)
    for hand in (-1, 1):
        turn = Matrix.Rotation(math.radians(-55), 3, "X")
        pedal = model.land((hand * 0.13, level, 0.35), (0, 1, 0))[0] + Vector((0, 0.045, 0))
        model.box(pedal, (0.075, 0.012, 0.12), "steel", 0.003, turn)
        for line in (-0.03, 0, 0.03):
            model.box(pedal + turn @ Vector((0, 0.008, line)), (0.06, 0.005, 0.012), "rubber", 0, turn)


def cowl_edge(angle):
    """The right half of the arc the rim follows ahead of the dash: wider than the body, so the screens' corners stay behind it."""
    start, top = BODY.at(CUT_FRONT, COWL_FROM, 0.004), Vector((0, 0.863, CUT_FRONT))
    along = (angle - COWL_FROM) / (90 - COWL_FROM)
    points = [start, Vector((0.312, 0.8, CUT_FRONT)), Vector((0.275, 0.877, CUT_FRONT)), top]
    return sum((point * weight for point, weight in zip(points, ((1 - along) ** 3, 3 * along * (1 - along) ** 2, 3 * along ** 2 * (1 - along), along ** 3))), Vector())


def draw_cowl(model):
    """A collar on the bonnet that swells out to the rim's arc: its raised edge runs straight across, and its back closes on the body behind the dash."""
    front = []
    for angle in spread(COWL_FROM, 90, 11):
        edge = cowl_edge(angle)
        # At its ends the collar slides in under the rim.
        shown = min((angle - COWL_FROM) / 14, 1)
        z, lip = CUT_FRONT + 0.012 + 0.034 * shown * (2 - shown), PLATE + 0.006 * shown
        low, high = BODY.at(z, angle, PLATE - 0.004), BODY.at(z - 0.002, angle, lip)
        out = BODY.at(CUT_FRONT + 0.02, angle, lip)
        front.append([low, high, high.lerp(edge, 0.5).lerp(out, 0.25), edge])
    back = [[BODY.at(CUT_FRONT - 0.001, angle, -0.006), cowl_edge(angle) - Vector((0, 0, 0.001))] for angle in spread(COWL_FROM, 90, 7)]

    def whole(rows):
        return rows + [[Vector((-point.x, point.y, point.z)) for point in row] for row in reversed(rows[:-1])]
    model.sheet(whole(front), "shell", lambda row, column: Vector((0, 0.4, 1)))
    model.lay_flat(whole(front))
    model.sheet(whole(back), "liner", lambda row, column: Vector((0, 0, -1)))


def draw_steering(model):
    """A yoke on a column; its grips lie where the rider's hands are held and its middle stays under the view of the screens."""
    foot, hub = Vector((0, 0.66, 0.42)), Vector((0, 0.815, 0.335))
    way = (hub - foot).normalized()
    model.turned([(-0.02, 0.045), (0.02, 0.045), (0.035, 0.032), (0.05, 0.03)], foot, way, "rubber", 12)
    model.tube([foot, hub], 0.02, "steel", 12)
    model.turned([(-0.018, 0.05), (0.006, 0.054), (0.018, 0.046), (0.022, 0.03), (0.022, 0)], hub, way, "frame", 18)
    for hand, grip in zip((-1, 1), grips()):
        model.tube([hub, hub + Vector((hand * 0.09, 0.05, -0.022)), Vector((hand * 0.15, 0.94, 0.262)), grip - Vector((hand * 0.05, 0, 0))], 0.0135, "frame", 8)
        fittings.grip(model, grip, hand)


def draw_frame(model):
    """Bumpers, side steps and the rails they hang on."""
    for hand in (-1, 1):
        model.tube([on_rail(hand, stop[2]) for stop in RAIL], 0.022, "frame", 8)
        outer = hand * 0.445
        model.tube([(hand * 0.21, 0.225, -0.15), (outer, 0.215, -0.17), (outer, 0.215, 0.17), (hand * 0.21, 0.225, 0.15)], 0.0155, "steel", 8)
        model.box((hand * 0.375, 0.228, 0), (0.105, 0.012, 0.32), "frame", 0.003)
        for row in range(4):
            model.box((hand * 0.375, 0.2355, -0.105 + row * 0.07), (0.085, 0.005, 0.022), "rubber", 0)
    for z, way in ((0.93, 1), (-0.9, -1)):
        low = 0.27 if way > 0 else 0.3
        model.tube([(-0.17, low, z - way * 0.08), (-0.26, low, z - way * 0.03), (-0.2, low, z + way * 0.025), (0, low, z + way * 0.045), (0.2, low, z + way * 0.025), (0.26, low, z - way * 0.03), (0.17, low, z - way * 0.08)], 0.024, "rubber", 10)
        for hand in (-1, 1):
            model.tube([(hand * 0.17, low, z - way * 0.1), (hand * 0.17, low, z + way * 0.02)], 0.014, "steel", 8)
            # A clamp joins the rail, the strut and the bar's turned-in end.
            clamp = Vector((hand * 0.17, low, z - way * 0.075))
            model.turned([(-0.017, 0.028), (-0.015, 0.0305), (0.015, 0.0305), (0.017, 0.028)], clamp, (0, 0, way), "frame", 12)
            for side in (-1, 1):
                model.disc(clamp + Vector((side * hand * 0.0285, 0, 0)), (side * hand, 0, 0), 0.0065, "steel", 6, 0.005)
    model.tube([(-0.17, 0.29, 0.945), (-0.15, 0.42, 0.95), (0.15, 0.42, 0.95), (0.17, 0.29, 0.945)], 0.0135, "steel", 8)
    model.turned([(-0.008, 0.03), (-0.008, 0.018), (0.008, 0.018), (0.008, 0.03)], (0.1, 0.27, 0.98), (1, 0, 0), "accent", 14, closed=True)


def draw_cage(model):
    """The roll bar stands over the rider's head and carries the light bar."""
    top, z = CAGE_TOP, CAGE_ALONG
    hoop = [(0.27, 0.52, z + 0.03), (0.275, 0.9, z), (0.27, top - 0.13, z - 0.015), (0.245, top - 0.045, z - 0.018), (0.17, top, z - 0.02)]
    path = [Vector(point) for point in hoop] + [Vector((-x, y, depth)) for x, y, depth in reversed(hoop)]
    model.tube(path, 0.021, "frame", 10)
    model.tube([(-0.265, 1.33, z - 0.012), (0.265, 1.33, z - 0.012)], 0.0135, "frame", 8)
    model.box((0, 1.36, z + 0.025), (0.26, 0.15, 0.07), "cushion", 0.026, Matrix.Rotation(math.radians(-6), 3, "X"), 2)
    for hand, lamp in zip((-1, 1), lamps()[1]):
        model.tube([(hand * 0.262, 1.25, z - 0.01), (hand * 0.2, 0.86, z - 0.135), (hand * 0.18, 0.62, z - 0.15)], 0.015, "frame", 8)
        model.turned([(-0.035, 0.0245), (0.035, 0.0245)], (hand * 0.2745, 0.98, z - 0.002), (0, 1, 0), "accent", 12)
        fittings.lamp(model, *lamp, 0.075)
        model.box((hand * 0.105, top + 0.015, z - 0.01), (0.022, 0.03, 0.03), "frame", 0.004)
    fittings.beacon(model, (0, top, z - 0.02), -0.018)
    fittings.antenna(model, BODY.at(-0.74, 66, PLATE), BODY.at(-0.74, 66, PLATE) + Vector((0.06, 0.72, -0.14)))


def draw_corner(model, hand, along):
    """Two arms and a sprung damper to the wheel's hub, under a mudguard."""
    hub = Vector((hand * (WHEEL_ACROSS - WHEEL_WIDTH / 2 - 0.022), WHEEL_RADIUS, along))
    for fore in (-1, 1):
        model.tube([on_rail(hand, along + fore * 0.12), hub + Vector((-hand * 0.012, -0.03, fore * 0.012))], 0.011, "steel", 8)
        model.tube([BODY.at(along + fore * 0.1, 90 - hand * 128, -0.013), hub + Vector((-hand * 0.012, 0.05, fore * 0.01))], 0.009, "steel", 8)
    model.box(hub, (0.026, 0.14, 0.05), "frame", 0.006)
    low, high = hub + Vector((-hand * 0.045, 0.0, 0.0)), Vector((hand * 0.318, 0.405, along))
    way = high - low
    model.turned([(0, 0.013), (way.length, 0.013)], low, way, "steel", 8)
    coil = []
    for turn in range(6):
        start = way.length * (0.28 + turn * 0.095)
        coil += [(start, 0.018), (start + 0.008, 0.031), (start + 0.016, 0.031), (start + 0.024, 0.018)]
    model.turned(coil, low, way, "accent", 8)

    arch = Arch(hand, along, WHEEL_RADIUS + 0.052)
    low_angle, high_angle = (12, 142) if along > 0 else (38, 168)
    model.panel(arch, -0.082, 0.082, low_angle, high_angle, "shell", thick=PLATE, corner=0.03, steps=(2, 9), back="hidden")
    middle = arch.at(hand * 0.03, 90, PLATE)
    for fore in (-0.055, 0.055):
        model.disc(arch.at(hand * 0.045, 90 + fore * 500, PLATE), arch.outward(0, 90 + fore * 500), 0.0065, "steel", 6, 0.003)
    model.box((hand * 0.325, middle.y - 0.02, along), (0.09, 0.012, 0.05), "frame", 0.003)
    strip = (low_angle + 3, low_angle + 11) if along > 0 else (high_angle - 11, high_angle - 3)
    model.panel(arch, -0.05, 0.05, *strip, "glow", lift=PLATE - 0.001, thick=0.004, corner=0.01, chamfer=0.001, steps=(1, 1))


def draw_wheel(model, hand):
    """Drawn round the axle's own middle: the axle turns it."""
    middle, out = Vector((hand * WHEEL_ACROSS, 0, 0)), Vector((hand, 0, 0))
    half, rim = WHEEL_WIDTH / 2, 0.1
    wall = WHEEL_RADIUS - 0.008
    model.turned([(-half + 0.012, rim), (-half, rim + 0.015), (-half + 0.001, wall - 0.014), (-half + 0.006, wall), (half - 0.006, wall), (half - 0.001, wall - 0.014), (half, rim + 0.015), (half - 0.012, rim)],
                 middle, out, "rubber", 24, closed=True)
    for index in range(20):
        turn = Matrix.Rotation(math.tau * index / 20, 3, "X")
        side = 1 if index % 2 else -1
        model.box(middle + turn @ Vector((side * 0.024, WHEEL_RADIUS - 0.006, 0)), (0.07, 0.012, 0.026), "rubber", 0, turn)
        model.box(middle + turn @ Vector((-side * 0.043, WHEEL_RADIUS - 0.007, 0)), (0.026, 0.01, 0.018), "rubber", 0, turn)
    model.turned([(-half + 0.01, 0.102), (half - 0.006, 0.102), (half - 0.002, 0.096), (half - 0.012, 0.088), (-half + 0.01, 0.088)], middle, out, "shell", 20, closed=True)
    model.turned([(half - 0.004, 0.0985), (half - 0.0005, 0.097), (half - 0.001, 0.0925), (half - 0.006, 0.091)], middle, out, "accent", 20, closed=True)
    model.turned([(-0.01, 0.09), (0.012, 0.09), (0.014, 0)], middle, out, "hidden", 16)
    for index in range(5):
        turn = Matrix.Rotation(math.tau * index / 5, 3, "X")
        model.box(middle + turn @ Vector((hand * (half - 0.026), 0.06, 0)), (0.018, 0.07, 0.03), "frame", 0.004, turn)
        model.disc(middle + turn @ Vector((hand * (half - 0.0125), 0.021, 0)), out, 0.0055, "steel", 6, 0.005)
    model.turned([(half - 0.045, 0.036), (half - 0.016, 0.036), (half - 0.012, 0.031), (half - 0.012, 0.013), (half - 0.004, 0.012), (half - 0.002, 0)], middle, out, "steel", 16)
    model.turned([(-half + 0.004, 0.05), (-half - 0.012, 0.05), (-half - 0.012, 0)], middle, out, "steel", 16)
