"""Fittings the boat and the cart share, so both read as one maker's work."""
import math

from mathutils import Matrix, Vector

from shapes import spread

DASH_TILT = 33.7
UP, AHEAD = Vector((0, 1, 0)), Vector((0, 0, 1))


def lamp(model, origin, way, radius, length=0.1):
    """A lens set back in a housing."""
    model.turned([(-length, radius * 0.7), (-length * 0.6, radius * 1.05), (0.0, radius * 1.12), (0.008, radius * 1.06), (0.008, radius * 0.9), (-0.022, radius * 0.82), (-0.022, 0)],
                 origin, way, "frame", 18)
    model.turned([(-0.024, radius * 0.8), (-0.016, radius * 0.8), (-0.013, radius * 0.6)], origin, way, "halo", 18)
    model.turned([(-0.014, radius * 0.62), (-0.01, radius * 0.58), (-0.007, radius * 0.3), (-0.006, 0)], origin, way, "glow", 18)
    model.turned([(0.0065, radius * 1.13), (0.0085, radius * 1.13), (0.0095, radius * 1.02), (0.0065, radius * 1.0)], origin, way, "accent", 18, closed=True)


def rim(model, shell, stops, sill, radius, inside, front_steps=5, bend=0.045, ahead=None):
    """A padded roll round the whole opening of a cockpit, and under it a lip from the hull's edge to the liner's. `ahead(angle)` leads it off the hull along the front."""
    back_end, front_end = stops[0], stops[-1]
    for angle in (sill, 180 - sill):
        model.sheet([[shell.at(z, angle), shell.at(z, angle, inside)] for z in stops], "liner", lambda row, column: Vector((0, 1, 0)))
    # The corner turns through fewer degrees as it gets tighter.
    part = bend / 0.045
    right = [(z, sill) for z in spread(back_end + bend, front_end - bend, 6)]
    front = [(front_end - bend * 0.3, sill + 2 * part)] + [(front_end, angle) for angle in spread(sill + 6.5 * part, 90, front_steps)]
    back = [(back_end, angle) for angle in spread(90, sill + 6.5 * part, 5)][1:] + [(back_end + bend * 0.3, sill + 2 * part)]
    half = back + right + front
    fronts = {angle for _, angle in front[1:]} if ahead else set()
    path = [ahead(angle) if z == front_end and angle in fronts else shell.at(z, angle, 0.004) for z, angle in half]
    model.tube(path + [Vector((-point.x, point.y, point.z)) for point in reversed(path[:-1])], radius, "rubber", 8, loop=True)


def bolts(model, shell, spots, lift, radius=0.0065):
    for z, angle in spots:
        model.disc(*model.land(shell.at(z, angle, lift), shell.outward(z, angle)), radius, "steel", 6, 0.003)


def vent(model, shell, start, end, low, high, lift, columns, rows, radius):
    """A dark plate with rows of round holes."""
    model.panel(shell, start, end, low, high, "frame", lift=lift, thick=0.006, corner=0.018, chamfer=0.0015, steps=(4, 2))
    for column in range(columns):
        for row in range(rows):
            z = start + (end - start) * (column + 1 - 0.25 * (row % 2) + 0.125) / (columns + 1)
            angle = low + (high - low) * (row + 1) / (rows + 1)
            spot, way = model.land(shell.at(z, angle, lift), shell.outward(z, angle))
            model.disc(spot + way * 0.0006, way, radius, "hole", 8)


def flat_on(way, along):
    """How a block is turned to lie on a surface that faces `way`, as near along `along` as the surface goes."""
    along = (Vector(along) - way * way.dot(along)).normalized()
    return Matrix((way.cross(along), way, along)).transposed()


def latch(model, point, way, along):
    """A small over-centre catch: base and lever, flat on what is drawn under it."""
    spot, way = model.land(point, way)
    turn = flat_on(way, along)
    model.box(spot + way * 0.001, (0.026, 0.012, 0.05), "frame", 0.002, turn)
    model.box(spot + way * 0.0095 + turn @ AHEAD * 0.004, (0.016, 0.006, 0.036), "steel", 0.002, turn)


def hinge(model, point, way, width, thick):
    """A knuckle across the craft, half sunk into what is drawn under it."""
    spot, way = model.land(point, way)
    model.box(spot + way * thick * 0.15, (width, thick, thick), "frame", 0.003, flat_on(way, AHEAD))


def beacon(model, foot, depth):
    """A small lamp on a round foot that goes `depth` into its holder."""
    model.turned([(-depth, 0.028), (0.03, 0.026), (0.034, 0.02)], foot, UP, "frame", 12)
    model.turned([(0.03, 0.021), (0.052, 0.021), (0.066, 0.012), (0.068, 0)], foot, UP, "glow", 12)


def grab_rail(model, start, end, out, radius=0.011, paint="steel"):
    """A bent bar between two feet, standing off by `out`."""
    start, end, out = Vector(start), Vector(end), Vector(out)
    run = (end - start) * min(0.5 / 1.6, out.length / (end - start).length)
    model.tube([start, start + out * 0.55 + run * 0.08, start + out * 0.9 + run * 0.35, start + out + run, end + out - run, end + out * 0.9 - run * 0.35, end + out * 0.55 - run * 0.08, end], radius, paint, 8)
    for foot in (start, end):
        model.turned([(-0.004, radius * 2), (0.006, radius * 2), (0.009, radius * 1.5)], foot, out, "frame", 10)


def seat(model, floor, base_front, base_back, high_back, apart=0.0):
    """Bucket seat: a hard shell, a cushion between bolsters and a headrest. The cushion's top lies where the rider's seat is.
    `apart` lifts thin layers further off each other, for a craft made smaller at the end."""
    top, middle = floor + 0.375, -0.31
    lean = Matrix.Rotation(math.radians(-10), 3, "X")
    model.box((0, top - 0.045, middle), (0.33, 0.085, 0.44), "cushion", 0.026, segments=2)
    for hand in (-1, 1):
        model.box((hand * 0.205, top - 0.028, middle - 0.01), (0.085, 0.115, 0.45), "liner", 0.03, segments=2)
        model.box((hand * 0.2055, top + 0.0305 + apart / 2, middle - 0.01), (0.012, 0.003 + apart, 0.33), "accent", 0.001)
    for line in (-0.09, 0.03):
        model.box((0, top - 0.0025 + apart / 2, middle + line), (0.3, 0.006 + apart, 0.008), "hidden", 0)
    model.box((0, (floor + top - 0.085) / 2, (base_front + base_back) / 2), (0.36, top - 0.085 - floor, base_front - base_back), "frame", 0.012)
    back = Vector((0, top + 0.245, -0.565))
    model.box(back, (0.31, 0.47, 0.075), "cushion", 0.028, lean, 2)
    # The hard back narrows upwards.
    rings = []
    for up, wide in ((-0.27, 0.235), (0.1, 0.235), (0.22, 0.19), (0.27, 0.15)):
        rings.append([back + lean @ Vector((x * wide, up, -0.045 + z)) for x, z in ((1, 0.012), (0.93, 0.02), (-0.93, 0.02), (-1, 0.012), (-1, -0.012), (-0.9, -0.024), (0.9, -0.024), (1, -0.012))])
    model.loft(rings, "shell")
    for hand in (-1, 1):
        model.box(back + lean @ Vector((hand * 0.195, -0.01, 0.015)), (0.085, 0.42, 0.1), "liner", 0.03, lean, 2)
    for line in (-0.08, 0.05):
        model.box(back + lean @ Vector((0, line, 0.036 + apart / 2)), (0.28, 0.008, 0.005 + apart), "hidden", 0, lean)
    if high_back:
        head = Vector((0, top + 0.565, -0.62))
        model.box(head, (0.25, 0.13, 0.075), "cushion", 0.028, lean, 2)
        for hand in (-1, 1):
            model.tube([head + Vector((hand * 0.07, -0.12, -0.0)), head + Vector((hand * 0.07, -0.03, -0.012))], 0.009, "steel", 8)


def dash_ways():
    """How the dash is turned: out of its face, up along it and to the right."""
    turn = Matrix.Rotation(math.radians(-DASH_TILT), 3, "X")
    return turn, turn @ UP, turn @ AHEAD, Vector((1, 0, 0))


def screens(centre, width):
    """The middle of each screen's glass, the way it faces and half its width."""
    _, face, back, right = dash_ways()
    return [(Vector(centre) + right * hand * width / 4 + back * 0.02 + face * 0.0025, face, width / 4 - 0.03) for hand in (-1, 1)]


def narrowing_housing(model, centre, width, front, half_foot):
    """The dash's housing for a narrow body: it ends at `front`, before the opening's edge, and its sides run in to `half_foot` below, clear of the body."""
    _, face, back, right = dash_ways()
    rings = []
    for depth, inset, half in ((0.01, 0.012, width / 2), (0.022, 0, width / 2), (0.05, 0, width / 2 - 0.02), (0.1, 0, half_foot)):
        across, along, cut, shoulder = half - inset, 0.1 - inset, 0.012, 0.03
        ring = [centre - face * depth + right * x + back * z for x, z in
                ((across, along - shoulder), (across - shoulder, along), (shoulder - across, along), (-across, along - shoulder), (-across, cut - along), (cut - across, -along), (across - cut, -along), (across, cut - along))]
        rings.append([Vector((point.x, point.y, min(point.z, front - inset / 4))) for point in ring])
    model.loft(rings, "frame")


def dash(model, centre, width, live_font=None, apart=0.0, narrowing=None):
    """The panel ahead of the rider: two screens side by side. With a font they stay dark but for the unit, for an engine to draw on. `apart` as in `seat`; with it the thin tray under the screens is left out. `narrowing` holds what `narrowing_housing` needs."""
    turn, face, back, right = dash_ways()
    centre = Vector(centre)
    if narrowing:
        narrowing_housing(model, centre, width, *narrowing)
    else:
        model.box(centre - face * 0.055, (width, 0.09, 0.2), "frame", 0.012, turn)
    if not apart:
        model.box(centre - face * 0.0085, (width - 0.03, 0.006, 0.172), "liner", 0.002, turn)
    for hand in (-1, 1):
        middle = centre + right * hand * width / 4 - face * 0.005
        wide = width / 2 - 0.06
        model.box(middle + back * 0.02, (wide + 0.02, 0.012, 0.104), "frame", 0.004, turn)
        model.box(middle + back * 0.02 + face * (0.0055 + apart / 2), (wide, 0.004 + apart, 0.084), "screen", 0.001, turn)
        plate = middle + back * 0.02 + face * (0.008 + 2 * apart)

        def bar(right_by, up_by, size_right, size_up):
            corners = [plate + right * (right_by + x * size_right / 2) + back * (up_by + y * size_up / 2) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            model.skin(corners, [[0, 1, 2, 3]], "glow", [face])
        if live_font:
            if hand < 0:
                model.words("km/h", 0.024, "glow", lambda across, up: (plate + right * (0.066 + across) + back * (up - 0.018), face), live_font)
        elif hand < 0:
            for index, tall in enumerate((0.016, 0.028, 0.04, 0.052, 0.034)):
                bar((index - 2) * wide / 6, -0.03 + tall / 2, wide / 11, tall)
        else:
            bar(0, 0.026, wide * 0.74, 0.004)
            bar(-wide * 0.12, 0.008, wide * 0.5, 0.011)
            bar(-wide * 0.2, -0.013, wide * 0.34, 0.011)
            bar(wide * 0.28, -0.022, wide * 0.18, 0.03)
        for index in range(3):
            spot = middle - back * 0.062 + right * (index - 1) * 0.03 - face * (0.006 if apart else 0.0015)
            model.disc(spot, face, 0.008, "steel", 8, 0.004)
            model.tube([spot, spot + face * 0.02 + back * 0.006], 0.003, "steel", 6)


def control_sticks(model, foot, hand_spot):
    """One stick for each hand; the grips lie where the rider's hands are held."""
    for hand in (-1, 1):
        low, high = Vector((hand * foot[0], foot[1], foot[2])), Vector((hand * hand_spot[0], hand_spot[1], hand_spot[2]))
        rise = (high - low).normalized()
        model.turned([(-0.03, 0.042), (0.012, 0.042), (0.022, 0.032), (0.034, 0.034), (0.052, 0.019)], low, rise, "rubber", 12)
        model.tube([low, high], 0.0125, "steel", 10)
        grip(model, high, hand)


GRIP_RADIUS = 0.0185


def grip(model, middle_of_hand, hand):
    """A ribbed handle across the craft, for one hand."""
    inner, outer = middle_of_hand - Vector((hand * 0.058, 0, 0)), middle_of_hand + Vector((hand * 0.062, 0, 0))
    model.tube([inner, outer], GRIP_RADIUS, "rubber", 12)
    for along in (-0.035, 0.0, 0.035):
        middle = middle_of_hand + Vector((hand * along, 0, 0))
        model.turned([(-0.006, 0.018), (-0.003, 0.0212), (0.003, 0.0212), (0.006, 0.018)], middle, (1, 0, 0), "rubber", 10)
    model.turned([(0, 0.0215), (0.01, 0.0215), (0.014, 0.017)], outer, (hand, 0, 0), "accent", 12)
    model.turned([(0, 0.0205), (0.012, 0.0205), (0.02, 0.015)], inner, (-hand, 0, 0), "frame", 12)
    model.disc(inner + Vector((hand * 0.01, 0.0158, -0.0063)), (0, 1, -0.4), 0.007, "glow", 8, 0.0045)


def antenna(model, foot, tip):
    foot, tip = Vector(foot), Vector(tip)
    model.turned([(-0.01, 0.018), (0.018, 0.016), (0.035, 0.008)], foot, tip - foot, "frame", 10)
    model.tube([foot, foot.lerp(tip, 0.55)], 0.0055, "rubber", 6)
    model.tube([foot.lerp(tip, 0.5), tip], 0.0032, "rubber", 6)
    model.turned([(-0.012, 0.004), (-0.006, 0.009), (0.006, 0.009), (0.012, 0.004)], tip, tip - foot, "accent", 8)
