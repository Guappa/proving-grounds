"""The toy train's four cars. Drawn at its shrunken riders' own scale and made a quarter as big at the end; zero is on the rails under each car's middle, as in ToyTrain.cs."""
import math

from mathutils import Matrix, Vector

import fittings
from shapes import Model, spread

NAME = "ToyTrain"
TRIANGLES = 33000
CAR_NAMES = ("Engine", "OpenWagon", "TableWagon", "LookoutWagon")
FAR_PARTS = {f"{NAME}{name}Far": [(f"{NAME}{name}", (0, 0, 0))] for name in CAR_NAMES}
FAR_TRIANGLES = 1200
SCALE = 0.25
HALF_LONG, HALF_WIDE, COUPLED = 1.4, 0.8, 1.6
DECK_FOOT, FLOOR, SEAT = 0.48, 0.56, 0.96
WHEEL_RADIUS, WHEEL_ACROSS, AXLE_ALONG = 0.235, 0.608, 0.82
WALL, ROOF_EDGE, ROOF_CROWN = 0.06, 2.2, 2.4
BOILER, BOILER_HEIGHT = 0.46, 1.03
# Lifts thin layers off each other: the shrunken train needs 2 mm between them, or Quest mixes them from a distance.
APART = 0.008
AHEAD, UP = Vector((0, 0, 1)), Vector((0, 1, 0))
# Where each rider sits, along the car and to its right; ToyTrain.cs has the same places.
CAB_SEAT, ROWS, TABLE_SEATS, LOOKOUT, ABREAST = -0.92, (0.45, -0.75), 0.82, -0.3, 0.34


def draw(font):
    cars = []
    for name, draw_car in zip(CAR_NAMES, (draw_engine, draw_open_wagon, draw_table_wagon, draw_lookout_wagon)):
        car = Model(f"{NAME}{name}")
        draw_chassis(car, name != "Engine")
        draw_car(car, font)
        cars.append(car)
    return cars, None


def placed(model, along, draw_part, backward=False):
    """A part drawn round its own zero, set down along the car and turned to face back if asked."""
    part = Model("Part")
    draw_part(part)
    sign = -1 if backward else 1
    # Blender's y runs against Unity's z.
    model._take([Vector((point.x * sign, point.y * sign - along, point.z)) for point in part.points], part.faces, "")
    model.paints[-len(part.paints):] = part.paints


def outline(half_wide, front, back, corner, bend=4):
    """A rectangle with round corners, seen from above."""
    points = []
    for middle_x, middle_z, start in ((half_wide - corner, front - corner, 0), (-half_wide + corner, front - corner, 90), (-half_wide + corner, back + corner, 180), (half_wide - corner, back + corner, 270)):
        for angle in spread(start, start + 90, bend):
            turn = math.radians(angle)
            points.append((middle_x + corner * math.cos(turn), middle_z + corner * math.sin(turn)))
    return points


def tub(model, low, high, half_wide, front, back, paint, thick=WALL, corner=0.2, flare=0.0):
    """A wall all the way round, with a softened top edge."""
    soft = min(0.014, thick / 3)
    rings = []
    for height, inset in ((low, 0), (high - soft, 0), (high, soft), (high, thick - soft), (high - soft, thick), (low, thick)):
        grown = flare * (height - low) / (high - low) - inset
        rings.append([(x, height, z) for x, z in outline(half_wide + grown, front + grown, back - grown, corner + grown)])
    count = len(rings[0])
    faces = [[ring * count + i, ring * count + (i + 1) % count, (ring + 1) % 6 * count + (i + 1) % count, (ring + 1) % 6 * count + i] for ring in range(6) for i in range(count)]
    model.solid([point for ring in rings for point in ring], faces, paint)


def roof(model, front, back, half_wide, paint, thick=0.07):
    """An arched roof with its edges cut back."""
    def ring(z, inset):
        wide = half_wide - inset
        arc = [(x, ROOF_EDGE + (ROOF_CROWN - ROOF_EDGE) * (1 - (x / half_wide) ** 2)) for x in spread(-wide, wide, 10)]
        return [(x, y + thick - inset, z) for x, y in arc] + [(x, y + inset, z) for x, y in reversed(arc)]
    model.loft([ring(back, 0.018), ring(back + 0.02, 0), ring(front - 0.02, 0), ring(front, 0.018)], paint)


def posts(model, half_wide, stops, foot, paint="frame"):
    for hand in (-1, 1):
        for z in stops:
            top = ROOF_EDGE + (ROOF_CROWN - ROOF_EDGE) * 0.12
            model.box((hand * half_wide, (foot + top) / 2, z), (0.07, top - foot, 0.09), paint, 0.014)


def lettered(model, text, font, height, along, half_wide, size=0.17, wide=0.78):
    """A dark plate on both sides with the car's number."""
    for hand in (-1, 1):
        model.box((hand * half_wide, height, along), (0.03, 0.27, wide), "frame", 0.008)
        face = hand * (half_wide + 0.019 + APART)
        model.words(text, size, "letters", lambda right, up, face=face, hand=hand: (Vector((face, height + up, along + hand * right)), Vector((hand, 0, 0))), font)


def bench(model, half_wide=0.66):
    """A bench for two round its own zero, which lies under the riders."""
    lean = Matrix.Rotation(math.radians(-8), 3, "X")
    model.box((0, (FLOOR + SEAT - 0.1) / 2, -0.02), (2 * half_wide - 0.1, SEAT - 0.1 - FLOOR + 0.02, 0.36), "frame", 0.012)
    model.box((0, SEAT + 0.24, -0.325), (2 * half_wide, 0.62, 0.05), "shell", 0.016, lean)
    for hand in (-1, 1):
        across = hand * half_wide / 2
        model.box((across, SEAT - 0.05, 0), (half_wide - 0.03, 0.11, 0.48), "cushion", 0.03, segments=2)
        model.box(Vector((across, SEAT + 0.26, -0.27)), (half_wide - 0.05, 0.44, 0.08), "cushion", 0.028, lean, 2)
        model.box((across, SEAT + 0.0035, 0.17), (half_wide - 0.14, 0.02, 0.014), "accent", 0)


def mat(model, back, front):
    model.box((0, FLOOR + 0.002, (back + front) / 2), (1.2, 0.02, front - back), "rubber", 0.004)


def draw_chassis(model, pulled):
    model.box((0, (DECK_FOOT + FLOOR) / 2, 0), (2 * HALF_WIDE, FLOOR - DECK_FOOT, 2 * HALF_LONG), "frame", 0.016)
    for hand in (-1, 1):
        model.box((hand * HALF_WIDE, (DECK_FOOT + FLOOR) / 2, 0), (0.024, 0.038, 2 * HALF_LONG - 0.12), "accent", 0.005)
        model.box((hand * 0.4, 0.35, 0), (0.09, 0.27, 2.34), "hidden", 0.012)
    for along in (-AXLE_ALONG, AXLE_ALONG):
        model.tube([(-0.56, WHEEL_RADIUS, along), (0.56, WHEEL_RADIUS, along)], 0.035, "steel", 8)
        for hand in (-1, 1):
            draw_wheel(model, hand, along)
    for way in (-1, 1):
        if way < 0 or pulled:
            model.box((0, 0.4, way * 1.34), (0.3, 0.17, 0.14), "frame", 0.014)
            model.tube([(0, 0.4, way * 1.36), (0, 0.4, way * (COUPLED - 0.055))], 0.034, "steel", 8)
        for hand in (-1, 1):
            model.turned([(0, 0.05), (0.04, 0.05), (0.045, 0.028), (0.07, 0.028)], (hand * 0.5, 0.52, way * (HALF_LONG - 0.012)), (0, 0, way), "steel", 8)
            model.turned([(0.066, 0.062), (0.088, 0.062), (0.098, 0)], (hand * 0.5, 0.52, way * (HALF_LONG - 0.012)), (0, 0, way), "rubber", 10)
    # The car behind reaches the same ball from its own side.
    model.turned([(-0.075, 0.02), (-0.055, 0.056), (0, 0.078), (0.055, 0.056), (0.075, 0.02)], (0, 0.4, -COUPLED), UP, "accent", 12)


def draw_wheel(model, hand, along):
    """Plain faces, as nothing turns them and spokes would show it."""
    middle, out = Vector((hand * WHEEL_ACROSS, WHEEL_RADIUS, along)), Vector((hand, 0, 0))
    model.turned([(-0.085, 0.05), (-0.085, 0.262), (-0.058, 0.262), (-0.05, WHEEL_RADIUS), (0.058, WHEEL_RADIUS), (0.058, 0.18), (0.044, 0.18), (0.044, 0.05)], middle, out, "steel", 18)
    model.turned([(0.044, 0.182), (0.053, 0.176), (0.053, 0.07)], middle, out, "shell", 18)
    model.turned([(0.053, 0.142), (0.062, 0.13), (0.053, 0.118)], middle, out, "accent", 18, closed=True)
    model.turned([(0.045, 0.075), (0.085, 0.07), (0.1, 0.045), (0.1, 0)], middle, out, "frame", 10)


def draw_engine(model, font):
    boiler = Vector((0, BOILER_HEIGHT, 0))
    model.turned([(-0.2, BOILER), (0.98, BOILER)], boiler, AHEAD, "shell", 28)
    model.turned([(0.97, BOILER + 0.014), (0.985, BOILER + 0.026), (1.24, BOILER + 0.026), (1.27, BOILER), (1.285, BOILER - 0.05), (1.285, 0)], boiler, AHEAD, "frame", 28)
    model.turned([(1.28, 0.33), (1.31, 0.32), (1.325, 0.27), (1.325, 0)], boiler, AHEAD, "shell", 24)
    for along in (0.02, 0.62):
        model.turned([(along, BOILER - 0.01), (along, BOILER + 0.014), (along + 0.05, BOILER + 0.014), (along + 0.05, BOILER - 0.01)], boiler, AHEAD, "accent", 28, closed=True)
    fittings.lamp(model, boiler + AHEAD * 1.4, (0, 0, 1), 0.15, 0.1)
    for index in range(8):
        turn = Matrix.Rotation(math.tau * (index + 0.5) / 8, 3, "Z")
        model.disc(boiler + AHEAD * 1.285 + turn @ Vector((0.385, 0, 0)), AHEAD, 0.02, "steel", 6, 0.012)
    model.box((0, 0.61, 0.45), (0.56, 0.13, 1.5), "frame", 0.014)

    funnel = Vector((0, BOILER_HEIGHT + BOILER, 1.07))
    model.turned([(-0.06, 0.19), (0.03, 0.19), (0.07, 0.135), (0.3, 0.125), (0.42, 0.2), (0.52, 0.225)], funnel, UP, "frame", 20)
    model.turned([(0.515, 0.15), (0.505, 0.24), (0.525, 0.25), (0.575, 0.25), (0.59, 0.235), (0.59, 0.165), (0.575, 0.15)], funnel, UP, "accent", 20, closed=True)
    model.turned([(0.5, 0.17), (0.53, 0.165), (0.532, 0)], funnel, UP, "hole", 16)
    dome = Vector((0, BOILER_HEIGHT + BOILER, 0.36))
    model.turned([(-0.06, 0.2), (0.02, 0.2), (0.045, 0.165), (0.1, 0.16), (0.145, 0.125), (0.165, 0.07), (0.17, 0)], dome, UP, "shell", 20)
    model.turned([(0.03, 0.16), (0.03, 0.182), (0.055, 0.182), (0.055, 0.16)], dome, UP, "accent", 20, closed=True)

    for hand in (-1, 1):
        # Side tanks, and the rail a driver would walk along them by.
        model.box((hand * 0.63, 0.76, 0.31), (0.3, 0.42, 1.02), "shell", 0.05, segments=2)
        model.box((hand * 0.782, 0.76, 0.33), (0.016, 0.05, 0.84), "accent", 0.003)
        fittings.grab_rail(model, (hand * 0.44, 1.18, -0.02), (hand * 0.44, 1.18, 0.92), (hand * 0.12, 0.06, 0), 0.016)
        fittings.lamp(model, (hand * 0.6, 0.72, 1.34), (hand * 0.04, -0.03, 1), 0.075, 0.13)
        model.box((hand * 0.6, 0.6, 1.24), (0.07, 0.12, 0.08), "frame", 0.01)
    # A guard of slats that leans out ahead of the wheels.
    for index in range(-4, 5):
        across = index * 0.145
        foot = 1.62 - 0.2 * abs(index) / 4
        model.tube([(across, 0.44, 1.39), (across * 1.06, 0.1, foot)], 0.026, "steel", 6)
    model.tube([(x * 0.1537, 0.1, 1.62 - 0.05 * abs(x)) for x in range(-4, 5)], 0.034, "accent", 8)
    draw_cab(model, font)


def draw_cab(model, font):
    back, front, side, top = -1.34, -0.2, 0.76, 1.42
    middle, long = (back + front) / 2, front - back
    for hand in (-1, 1):
        model.box((hand * side, (FLOOR + top) / 2, middle), (WALL, top - FLOOR + 0.01, long), "shell", 0.014)
        model.box((hand * side, top + 0.012, middle), (0.09, 0.045, long + 0.02), "rubber", 0.014)
        fittings.grab_rail(model, (hand * 0.79, 0.72, back + 0.07), (hand * 0.79, 1.3, back + 0.07), (hand * 0.06, 0, 0), 0.015)
        # The two steps up to the cab.
        for low, out in ((0.4, 0.8), (0.2, 0.83)):
            model.box((hand * out, low, -0.08), (0.17, 0.024, 0.3), "steel", 0.006)
        for z in (-0.21, 0.05):
            model.box((hand * 0.796, 0.3495, z), (0.03, 0.299, 0.022), "frame", 0.005)
    model.box((0, (FLOOR + top) / 2, front), (2 * side, top - FLOOR + 0.01, WALL), "shell", 0.014)
    model.box((0, top + 0.0125, front), (2 * side - 0.05, 0.044, 0.088), "rubber", 0.014)
    posts(model, side, (back + 0.045, front), top)
    roof(model, front + 0.16, back - 0.1, 0.9, "accent")
    lettered(model, "PG-11", font, 1.02, middle, side + 0.028)

    def driving(part):
        fittings.seat(part, SEAT - 0.375, -0.12, -0.52, False, APART)
    placed(model, CAB_SEAT + 0.31, driving)
    fittings.dash(model, (0, 1.17, -0.33), 0.72, apart=APART)
    fittings.control_sticks(model, (0.24, 1.13, -0.37), (0.24, 1.31, -0.45))


def draw_open_wagon(model, font):
    top = 1.3
    tub(model, FLOOR - 0.01, top, 0.72, 1.32, -1.32, "shell", flare=0.05)
    tub(model, top - 0.03, top + 0.035, 0.785, 1.385, -1.385, "rubber", 0.09, 0.26)
    tub(model, 0.68, 0.74, 0.745, 1.345, -1.345, "accent", 0.03, 0.22)
    lettered(model, "PG-12", font, 1.0, 0, 0.752)
    for row in ROWS:
        placed(model, row, lambda part: bench(part, 0.64))
    fittings.grab_rail(model, (-0.45, 1.1, 1.29), (0.45, 1.1, 1.29), (0, 0, -0.08), 0.018)
    draw_corner_lights(model, 0.95)
    mat(model, -1.2, 1.2)


def draw_corner_lights(model, height):
    for hand in (-1, 1):
        for way in (-1, 1):
            model.box((hand * 0.752, height, way * 1.0), (0.03, 0.1, 0.24), "frame", 0.008)
            model.box((hand * 0.77, height, way * 1.0), (0.012, 0.055, 0.19), "glow", 0.004)


def draw_table_wagon(model, font):
    top = 1.24
    tub(model, FLOOR - 0.01, top, 0.74, 1.34, -1.34, "shell", corner=0.12)
    tub(model, top - 0.03, top + 0.035, 0.76, 1.36, -1.36, "rubber", 0.09, 0.14)
    tub(model, 0.68, 0.74, 0.75, 1.35, -1.35, "accent", 0.03, 0.128)
    lettered(model, "PG-13", font, 0.98, 0, 0.744)
    posts(model, 0.715, (-1.25, 0, 1.25), top)
    roof(model, 1.42, -1.42, 0.86, "shell")
    for hand in (-1, 1):
        model.box((hand * 0.86, ROOF_EDGE + 0.036, 0), (0.024, 0.036, 2.72), "accent", 0.006)
    # A lamp down the middle of the ceiling, and a ridge over it.
    model.box((0, ROOF_CROWN - 0.012, 0), (0.2, 0.06, 1.7), "frame", 0.012)
    model.box((0, ROOF_CROWN - 0.046, 0), (0.12, 0.016, 1.6), "glow", 0.004)
    model.box((0, ROOF_CROWN + 0.085, 0), (0.42, 0.09, 1.9), "frame", 0.03, segments=2)
    for backward in (False, True):
        placed(model, TABLE_SEATS if backward else -TABLE_SEATS, lambda part: bench(part, 0.64), backward)
    model.box((0, 1.26, 0), (0.96, 0.045, 0.5), "shell", 0.016, segments=2)
    model.box((0, 1.232, 0), (0.9, 0.024, 0.44), "accent", 0.006)
    model.turned([(0, 0.17), (0.02, 0.17), (0.05, 0.05), (0.62, 0.045), (0.68, 0.14)], (0, FLOOR, 0), UP, "frame", 14)
    draw_corner_lights(model, 0.92)
    mat(model, -1.2, 1.2)


def draw_lookout_wagon(model, font):
    """A round tank ahead, and behind it a bench that looks back down the track."""
    middle, radius = Vector((0, 1.19, 0)), 0.56
    front, back = 1.27, 0.2
    model.turned([(back, 0), (back, 0.36), (back + 0.05, 0.5), (back + 0.12, radius), (front - 0.12, radius), (front - 0.05, 0.5), (front, 0.36), (front, 0)], middle, AHEAD, "shell", 28)
    for along in (0.36, 1.02):
        model.turned([(along, radius - 0.01), (along, radius + 0.018), (along + 0.07, radius + 0.018), (along + 0.07, radius - 0.01)], middle, AHEAD, "frame", 28, closed=True)
        model.box((0, 0.66, along + 0.035), (0.98, 0.24, 0.14), "frame", 0.02)
    model.turned([(0.67, radius - 0.01), (0.67, radius + 0.01), (0.79, radius + 0.01), (0.79, radius - 0.01)], middle, AHEAD, "glow", 28, closed=True)
    for along in (0.63, 0.8):
        model.turned([(along, radius - 0.01), (along, radius + 0.016), (along + 0.03, radius + 0.016), (along + 0.03, radius - 0.01)], middle, AHEAD, "accent", 28, closed=True)
    model.turned([(-0.05, 0.19), (0.07, 0.19), (0.1, 0.17), (0.1, 0)], middle + Vector((0, radius, 0.73)), UP, "frame", 18)
    model.turned([(0.095, 0.13), (0.12, 0.12), (0.13, 0.09), (0.13, 0)], middle + Vector((0, radius, 0.73)), UP, "accent", 18)

    end, top = -1.34, 0.98
    tub(model, FLOOR - 0.01, top, 0.74, 0.1, end, "shell", corner=0.12)
    tub(model, top - 0.03, top + 0.035, 0.757, 0.117, end - 0.017, "rubber", 0.09, 0.137)
    tub(model, 0.68, 0.74, 0.75, 0.11, end - 0.01, "accent", 0.03, 0.128)
    lettered(model, "PG-14", font, 0.855, -0.62, 0.752, 0.13, 0.6)
    placed(model, LOOKOUT, lambda part: bench(part, 0.64), True)
    # A rail to hold on to round the back.
    rail = [(-0.71, 1.0, -0.62), (-0.71, 1.26, -0.72), (-0.71, 1.29, -0.8), (-0.71, 1.29, -1.2), (-0.62, 1.29, -1.31)]
    model.tube([Vector(point) for point in rail] + [Vector((-x, y, z)) for x, y, z in reversed(rail)], 0.026, "steel", 8)
    for hand in (-1, 1):
        model.tube([(hand * 0.62, 1.0, -1.31), (hand * 0.62, 1.29, -1.31)], 0.02, "steel", 8)
        model.box((hand * 0.5, 0.86, end - 0.012), (0.24, 0.11, 0.04), "frame", 0.01)
        model.box((hand * 0.5, 0.86, end - 0.035), (0.18, 0.06, 0.014), "accent", 0.004)
    mat(model, -1.24, 0.0)
