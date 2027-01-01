"""The Resizer: a one-handed tool that makes players bigger or smaller, 0.23 m long, built like the Latchkey. Zero is the middle of the grip, z the way it shoots; it mirrors itself, so either hand fits.
Its horn is three cups that slide into each other: open it makes players grow, folded it makes them shrink."""
import math

from mathutils import Matrix, Vector

from shapes import Model, Shell, curve, spread

NAME = "Resizer"
TRIANGLES = 9000
GRIP_LEAN, GRIP_LENGTH, GRIP_RADIUS = Vector((0, 0.966, 0.259)).normalized(), 0.112, 0.0168
AHEAD, UP, RIGHT = Vector((0, 0, 1)), Vector((0, 1, 0)), Vector((1, 0, 0))
MIDDLE = 0.099
BACK, FRONT = -0.056, 0.042
PLATE = 0.0022
BODY = Shell(curve([(BACK, 0.0225), (-0.028, 0.0285), (0.012, 0.0295), (FRONT, 0.0255)]),
             curve([(BACK, MIDDLE), (FRONT, MIDDLE)]),
             curve([(BACK, 0.0215), (-0.028, 0.0275), (0.012, 0.0285), (FRONT, 0.0250)]),
             curve([(BACK, 0.0205), (-0.028, 0.0255), (0.012, 0.0265), (FRONT, 0.0245)]), 2.5)
SIDES = 36
CUP_LENGTH, CUP_WALL, CUP_STEP, CUP_FLARE = 0.024, 0.0022, 0.0072, 0.0045
CUP_START, CUP_SLIDE, FIRST_CUP = 0.0535, 0.0205, 0.0215
# How far each sliding cup goes back when the gun is set to shrink.
FOLDED = {NAME + "CupTwo": -CUP_SLIDE, NAME + "CupThree": -2 * CUP_SLIDE}
BADGE_AT = -0.012


def draw(font):
    model, trigger = Model(NAME + "Body"), Model(NAME + "Trigger")
    cups = [Model(name) for name in FOLDED]
    lamps = {"grow": Model(NAME + "LampGrow"), "shrink": Model(NAME + "LampShrink")}
    draw_grip(model)
    draw_body(model, font)
    draw_collar(model)
    draw_cup(model, 0)
    for index, cup in enumerate(cups, 1):
        draw_cup(cup, index)
    draw_trigger(trigger)
    draw_screen(model, lamps)
    draw_top(model, lamps)
    draw_emitter(model, lamps)
    for side in (1, -1):
        draw_badge(model, side)
    return [model, trigger, *cups, *lamps.values()], None


def draw_grip(model):
    half = GRIP_LENGTH / 2

    def turned(profile, paint):
        model.turned(profile, (0, 0, 0), GRIP_LEAN, paint, 18)
    ribs = []
    for along in spread(-half + 0.014, half - 0.015, 5):
        ribs += [(along - 0.0056, GRIP_RADIUS), (along - 0.0034, GRIP_RADIUS + 0.0013), (along + 0.0034, GRIP_RADIUS + 0.0013), (along + 0.0056, GRIP_RADIUS)]
    turned([(-half, GRIP_RADIUS - 0.001), (-half + 0.004, GRIP_RADIUS)] + ribs + [(half - 0.003, GRIP_RADIUS), (half, GRIP_RADIUS - 0.001)], "rubber")
    turned([(half - 0.0005, 0.016), (half + 0.0015, 0.019), (half + 0.008, 0.019), (half + 0.012, 0.017), (half + 0.03, 0.017)], "frame")
    turned([(-half - 0.011, 0.018), (-half - 0.009, 0.0203), (-half - 0.001, 0.0203), (-half + 0.001, 0.018)], "accent")
    turned([(-half - 0.021, 0.0), (-half - 0.0205, 0.011), (-half - 0.0175, 0.0163), (-half - 0.0125, 0.019), (-half - 0.0108, 0.018)], "frame")


def draw_trigger(model):
    """No guard: the index lies right behind the collar and under the folded horn, where a bow would run through it."""
    rings = []
    for up, along, wide, thick in ((0.076, 0.030, 0.005, 0.0042), (0.064, 0.0335, 0.0058, 0.0042), (0.054, 0.0345, 0.0062, 0.0034), (0.049, 0.036, 0.0056, 0.003), (0.0425, 0.0395, 0.0044, 0.0024)):
        rings.append([Vector((math.cos(math.tau * i / 12) * wide, up, along + math.sin(math.tau * i / 12) * thick)) for i in range(12)])
    model.loft(rings, "accent")


def draw_body(model, font):
    """Two white half shells over a dark hull, open along the top for the lamps."""
    around = spread(0, 360, 36)
    model.cover(BODY, [BACK, -0.042, -0.02, 0.005, 0.025, FRONT + 0.004], around, "frame")
    model.skin([BODY.on(BACK, angle) for angle in around[:-1]], [list(range(36))], "frame", [-AHEAD])

    def plate(start, end, low, high, paint="shell", thick=PLATE, corner=0.006, steps=(8, 9), gap=0.0006):
        model.panel(BODY, start, end, low, high, paint, thick=thick, corner=corner, gap=gap, chamfer=min(0.0008, thick * 0.4), steps=steps)
    for low, high in ((-38, 66), (114, 218)):
        plate(BACK + 0.007, FRONT - 0.004, low, high)
    for low, high in ((-47, -39), (219, 227)):
        plate(BACK + 0.009, FRONT - 0.006, low, high, "accent", thick=0.0014, corner=0.001, steps=(8, 1), gap=0.0003)
    for z in (BACK + 0.013, FRONT - 0.010):
        for angle in (56, 124):
            model.disc(BODY.at(z, angle, PLATE - 0.0002), BODY.outward(z, angle), 0.0016, "steel", 6, 0.0009)
    for side in (1, -1):
        model.words("PG-07", 0.0062, "ink", on_side_of(side, 0.0245, MIDDLE + 0.001), font)


def on_side_of(side, along, height):
    def place(right, up):
        z, tall = along + side * right, height + up - MIDDLE
        reach = BODY.above(z) if tall > 0 else BODY.below(z)
        angle = math.copysign(math.degrees(math.asin((abs(tall) / reach) ** (BODY.power / 2))), tall)
        angle = angle if side > 0 else 180 - angle
        return BODY.at(z, angle, PLATE + 0.0003), BODY.outward(z, angle)
    return place


def draw_badge(model, side):
    """A round plate on each cheek with a small and a large person, so it says what it does as it stands in its dock."""
    way = RIGHT * side
    centre = Vector((side * (BODY.half_width(BADGE_AT) + 0.0002), MIDDLE, BADGE_AT))
    model.turned([(-0.004, 0.0190), (0.0032, 0.0190), (0.0042, 0.0180), (0.0042, 0.0164), (0.0032, 0.0159), (-0.004, 0.0159)], centre, way, "frame", 32, closed=True)
    model.disc(centre + way * 0.0030, way, 0.0161, "screen", 32)
    # The large one stands toward the muzzle on both sides.
    for along, tall in ((-0.0075, 0.0085), (0.0040, 0.0210)):
        figure(model, centre + way * 0.0040 + AHEAD * along - UP * 0.0098, UP, way, tall, "letters")


def draw_collar(model):
    """The plate the horn folds back onto."""
    model.turned([(FRONT - 0.004, 0.0), (FRONT - 0.004, 0.0245), (FRONT + 0.004, 0.0245), (FRONT + 0.0045, 0.0365), (FRONT + 0.0055, 0.0375), (FRONT + 0.0085, 0.0375), (FRONT + 0.0095, 0.0365), (FRONT + 0.0095, 0.0)],
                 (0, MIDDLE, 0), AHEAD, "frame", SIDES)


def draw_cup(model, index):
    start, inner = CUP_START - 0.003 + CUP_SLIDE * index, FIRST_CUP + CUP_STEP * index
    outer, end = inner + CUP_WALL, start + CUP_LENGTH
    # The first one is fixed and reaches into the collar.
    foot = start - (0.002 if index == 0 else 0)
    lip = end - 0.0042

    def flare(along):
        return CUP_FLARE * ((along - start) / CUP_LENGTH) ** 1.6 if along > start else 0.0
    out = [(along, outer + flare(along)) for along in spread(foot, lip, 3)]
    back = [(along, inner + flare(along)) for along in reversed(spread(foot, end, 3))]
    model.turned(out + [(end - 0.0008, outer + flare(lip)), (end, outer + flare(lip) - 0.0008)] + back, (0, MIDDLE, 0), AHEAD, "shell", SIDES, closed=True)
    edge = outer + flare(lip)
    model.turned([(lip - 0.0026, edge - 0.0012), (lip - 0.0022, edge + 0.0005), (lip + 0.0004, edge + 0.0008), (lip + 0.0008, edge - 0.0008)], (0, MIDDLE, 0), AHEAD, "accent", SIDES, closed=True)


def draw_emitter(model, lamps):
    """Deep in the horn: a wide ring for growing, a small dot for shrinking."""
    base = FRONT + 0.0092
    model.turned([(base, 0.0), (base, 0.0212), (base + 0.004, 0.0205), (base + 0.004, 0.0)], (0, MIDDLE, 0), AHEAD, "liner", SIDES)
    face = base + 0.0035
    lamps["grow"].turned([(face, 0.0125), (face, 0.0180), (face + 0.0022, 0.0172), (face + 0.0022, 0.0133)], (0, MIDDLE, 0), AHEAD, "grow", SIDES, closed=True)
    lamps["shrink"].turned([(face, 0.0), (face, 0.0068), (face + 0.004, 0.0052), (face + 0.0062, 0.0)], (0, MIDDLE, 0), AHEAD, "shrink", 20)


def draw_screen(model, lamps):
    """On the back, facing whoever holds it: a small figure and a large one, the set one lit."""
    turn = Matrix.Rotation(math.radians(-62), 3, "X")
    face, high = turn @ UP, turn @ AHEAD
    centre = Vector((0, 0.107, BACK - 0.0065))
    model.box(centre - face * 0.0065, (0.050, 0.016, 0.042), "frame", 0.003, turn)
    model.box(centre + face * 0.0018, (0.042, 0.001, 0.034), "screen", 0.0003, turn)
    floor = centre - high * 0.0125
    for mode, across, tall in (("shrink", -0.0118, 0.0105), ("grow", 0.0072, 0.0265)):
        foot = floor + RIGHT * across
        figure(model, foot + face * 0.0033, high, face, tall, "unlit")
        figure(lamps[mode], foot + face * 0.0043, high, face, tall, mode)


def figure(model, foot, high, face, tall, paint):
    """A standing person as flat shapes: a round head over a body with two legs."""
    across = high.cross(face)

    def flat(points):
        model.skin([foot + across * x * tall + high * y * tall for x, y in points], [list(range(len(points)))], paint, [face])
    model.disc(foot + high * tall * 0.87, face, tall * 0.13, paint, 16)
    flat([(-0.15, 0.42), (0.15, 0.42), (0.215, 0.62), (0.17, 0.70), (-0.17, 0.70), (-0.215, 0.62)])
    for side in (-1, 1):
        flat([(side * 0.025, 0.0), (side * 0.13, 0.0), (side * 0.15, 0.42), (side * 0.025, 0.42)])


def draw_top(model, lamps):
    """Along the top: arrowheads that get larger the way they point to grow, and smaller to shrink."""
    height = MIDDLE + BODY.above(-0.007) - 0.0006
    model.box((0, height, -0.007), (0.0185, 0.006, 0.074), "frame", 0.0018)
    top = height + 0.0030
    for mode, middle, way in (("grow", 0.012, 1), ("shrink", -0.026, -1)):
        for index in range(3):
            share = index / 2
            half = 0.0036 + 0.0034 * share
            arrow(lamps[mode], Vector((0, top, middle + (index - 1) * 0.0098)), half, way, mode)


def arrow(model, centre, half, way, paint):
    """A chevron on the top, pointing out of the gun or back at its holder."""
    low, high, thick = -0.0008, 0.0008, 0.0032
    outline = [(-half, -half * 0.5), (0, half * 0.5), (half, -half * 0.5), (half, -half * 0.5 - thick), (0, half * 0.5 - thick), (-half, -half * 0.5 - thick)]
    points = [centre + RIGHT * x + AHEAD * way * (z + thick / 2) + UP * up for up in (low, high) for x, z in outline]
    count = len(outline)
    sides = [[i, (i + 1) % count, count + (i + 1) % count, count + i] for i in range(count)]
    ends = [[level + corner for corner in quad] for level in (0, count) for quad in ((0, 1, 4, 5), (1, 2, 3, 4))]
    model.solid(points, sides + ends, paint)
