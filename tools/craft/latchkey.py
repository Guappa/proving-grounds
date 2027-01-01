"""The Latchkey: a one-handed tool that shoots two linked doorways, 0.25 m long, built like the boat and the cart. Zero is the middle of the grip, z the way it shoots; it mirrors itself, so either hand fits."""
import math

from mathutils import Matrix, Vector

from rounds import Round
from shapes import Model, Shell, curve, spread

NAME = "Latchkey"
TRIANGLES = 9000
GRIP_LEAN, GRIP_LENGTH, GRIP_RADIUS = Vector((0, 0.966, 0.259)).normalized(), 0.112, 0.0168
BACK, SPLIT, FRONT = -0.062, 0.028, 0.098
PLATE, SILL = 0.0022, -30
AHEAD, UP, RIGHT = Vector((0, 0, 1)), Vector((0, 1, 0)), Vector((1, 0, 0))
MIDDLE = 0.094
BODY = Shell(curve([(BACK, 0.0165), (-0.03, 0.0215), (0.04, 0.0225), (FRONT, 0.0185)]),
             curve([(BACK, MIDDLE), (FRONT, MIDDLE)]),
             curve([(BACK, 0.0165), (-0.03, 0.0225), (0.04, 0.0235), (FRONT, 0.019)]),
             curve([(BACK, 0.0155), (-0.03, 0.0205), (0.04, 0.0205), (FRONT, 0.0175)]), 3.6)
GATE = Round(0.0265, (0, MIDDLE, FRONT), 40)


def draw(font):
    model, trigger = Model(NAME + "Body"), Model(NAME + "Trigger")
    lamps = [Model(NAME + "LampOne"), Model(NAME + "LampTwo")]
    draw_grip(model)
    draw_guard(model)
    draw_body(model, font)
    draw_gate(model)
    draw_bit(model)
    draw_screen(model)
    draw_trigger(trigger)
    draw_lamps(model, lamps)
    return [model, trigger, *lamps], None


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


def draw_guard(model):
    """A square bow round the trigger, from the body down and back to the grip."""
    path = [Vector((0, up, along)) for up, along in ((0.08, 0.076), (0.056, 0.076), (0.044, 0.072), (0.0365, 0.061), (0.0345, 0.038), (0.0345, 0.018))]
    rings = []
    for index, point in enumerate(path):
        way = (path[min(index + 1, len(path) - 1)] - path[max(index - 1, 0)]).normalized()
        out = way.cross(RIGHT)
        rings.append([point + RIGHT * x * 0.0068 + out * y * 0.0034 for x, y in ((1, -0.4), (1, 0.4), (0.7, 1), (-0.7, 1), (-1, 0.4), (-1, -0.4), (-0.7, -1), (0.7, -1))])
    model.loft(rings, "frame")


def draw_trigger(model):
    rings = []
    for up, along, wide, thick in ((0.074, 0.030, 0.005, 0.0042), (0.064, 0.0335, 0.0058, 0.0042), (0.054, 0.0345, 0.0062, 0.0034), (0.049, 0.036, 0.0056, 0.003), (0.0425, 0.0395, 0.0044, 0.0024)):
        rings.append([Vector((math.cos(math.tau * i / 12) * wide, up, along + math.sin(math.tau * i / 12) * thick)) for i in range(12)])
    model.loft(rings, "accent")


def draw_body(model, font):
    """White plates over a dark hull, as on the boat."""
    around = spread(0, 360, 36)
    model.cover(BODY, [BACK, -0.045, -0.02, 0.005, SPLIT, 0.055, 0.08, FRONT + 0.004], around, "frame")
    model.skin([BODY.on(BACK, angle) for angle in around[:-1]], [list(range(36))], "frame", [-AHEAD])

    def plate(start, end, low, high, paint="shell", thick=PLATE, corner=0.006, steps=(6, 12), gap=0.0006, lift=0.0):
        model.panel(BODY, start, end, low, high, paint, lift=lift, thick=thick, corner=corner, gap=gap, chamfer=min(0.0008, thick * 0.4), steps=steps)
    plate(BACK + 0.008, SPLIT, SILL, 180 - SILL, steps=(7, 16))
    plate(SPLIT + 0.0045, FRONT - 0.011, SILL, 180 - SILL, steps=(5, 16))
    model.cover(BODY, [SPLIT + 0.0006, SPLIT + 0.0039], spread(SILL, 180 - SILL, 24), "accent", 0.0009)
    for low, high in ((SILL - 9, SILL - 1), (181 - SILL, 189 - SILL)):
        plate(BACK + 0.009, FRONT - 0.013, low, high, "accent", thick=0.0014, corner=0.001, steps=(8, 1), gap=0.0003)
    for z in (BACK + 0.014, SPLIT - 0.006):
        for angle in (52, 128):
            model.disc(BODY.at(z, angle, PLATE - 0.0002), BODY.outward(z, angle), 0.0016, "steel", 6, 0.0009)
    for side in (1, -1):
        model.words("PG-06", 0.0092, "ink", on_side_of(side, -0.018, MIDDLE + 0.002), font)


def on_side_of(side, along, height):
    def place(right, up):
        z, tall = along + side * right, height + up - MIDDLE
        reach = BODY.above(z) if tall > 0 else BODY.below(z)
        angle = math.copysign(math.degrees(math.asin((abs(tall) / reach) ** (BODY.power / 2))), tall)
        angle = angle if side > 0 else 180 - angle
        return BODY.at(z, angle, PLATE + 0.0003), BODY.outward(z, angle)
    return place


def draw_gate(model):
    """The muzzle is a small doorway, as round as the ones it shoots."""
    model.box((0, MIDDLE, FRONT + 0.001), (0.036, 0.034, 0.016), "frame", 0.003)
    GATE.hoop(model, [(0.0, 0.003), (0.008, 0.003), (0.0095, 0.0055), (0.0095, 0.0215), (0.008, 0.024), (0.0, 0.024), (-0.0015, 0.022), (-0.0015, 0.005)], "shell")
    GATE.hoop(model, [(0.0088, 0.0115), (0.0104, 0.0115), (0.0104, 0.0155), (0.0088, 0.0155)], "accent")
    model.turned([(FRONT + 0.0035, 0.0), (FRONT + 0.0035, GATE.radius + 0.002), (FRONT + 0.0065, GATE.radius + 0.002), (FRONT + 0.0065, 0.0)], (0, MIDDLE, 0), AHEAD, "frame", GATE.steps)
    GATE.film(model, 0.012, "film", -0.0005)


def draw_bit(model):
    """The teeth of a key under the barrel."""
    model.box((0, MIDDLE - 0.0235, 0.0895), (0.0125, 0.011, 0.021), "frame", 0.0015)
    for along, drop in ((0.0855, 0.010), (0.0942, 0.018)):
        model.box((0, MIDDLE - 0.027 - drop / 2, along), (0.008, drop, 0.0078), "steel", 0.0011)


def draw_screen(model):
    """A small screen on the back, facing the player: which doorway comes next."""
    turn = Matrix.Rotation(math.radians(-58), 3, "X")
    face, high = turn @ UP, turn @ AHEAD
    centre = Vector((0, 0.105, BACK - 0.001))
    model.box(centre - face * 0.005, (0.044, 0.013, 0.034), "frame", 0.003, turn)
    model.box(centre + face * 0.0018, (0.036, 0.001, 0.026), "screen", 0.0003, turn)
    for index, paint in enumerate(("glow", "violet-film")):
        across = (index - 0.5) * 0.0165
        middle = centre + face * 0.0026 + RIGHT * across + high * 0.0016
        model.disc(middle, face, 0.0064, paint, 24)
        for bar in range(index + 1):
            spot = middle - high * 0.0096 + RIGHT * (bar - index / 2) * 0.0036
            model.skin([spot + RIGHT * x * 0.0012 + high * y * 0.0013 for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [[0, 1, 2, 3]], paint, [face])


def draw_lamps(model, lamps):
    """On the top, seen by whoever holds it: one bar for the first doorway, two for the second. Only the next one is lit."""
    height = MIDDLE + BODY.above(0.055) + PLATE
    model.box((0, height + 0.0005, 0.057), (0.026, 0.0035, 0.044), "frame", 0.0014)
    top = height + 0.0024
    lamps[0].box((0, top, 0.069), (0.018, 0.0014, 0.0065), "glow", 0.0005)
    for along in (0.0445, 0.0545):
        lamps[1].box((0, top, along), (0.018, 0.0014, 0.0065), "violet", 0.0005)
