"""The stun gun on the gun wall: a one-handed tool with a coil under glass and a two-pronged fork that holds the spark, built like the Resizer.
Zero is the middle of the grip, z the way it shoots; it mirrors itself, so either hand fits. PhaserGun.cs holds the same measures.
stungun_build.py writes its model, maps and meshes."""
import math

from mathutils import Vector

from shapes import Model, Shell, curve, on_side, spread

NAME = "PhaserGun"
TRIANGLES = 9000
AHEAD, UP, RIGHT = Vector((0, 0, 1)), Vector((0, 1, 0)), Vector((1, 0, 0))
LEAN = math.radians(14)
GRIP_UP = Vector((0, math.cos(LEAN), math.sin(LEAN)))
GRIP_AHEAD = Vector((0, -math.sin(LEAN), math.cos(LEAN)))
GRIP_HALF_WIDTH, GRIP_HALF_DEPTH, FOOT, GRIP_TOP = 0.0146, 0.018, -0.0825, 0.056
MIDDLE, BACK, FRONT = 0.0695, -0.088, 0.048
PLATE = 0.0022
BODY = Shell(curve([(BACK, 0.0165), (-0.06, 0.0215), (0.02, 0.0225), (FRONT, 0.0205)]),
             curve([(BACK, 0.074), (-0.05, 0.0715), (FRONT, MIDDLE)]),
             curve([(BACK, 0.0165), (-0.06, 0.0215), (0.02, 0.0225), (FRONT, 0.0190)]),
             curve([(BACK, 0.0150), (-0.06, 0.0195), (0.02, 0.0205), (FRONT, 0.0185)]), 3.2)
CAPSULE_HEIGHT, CAPSULE_RADIUS, CAPSULE_BACK, CAPSULE_FRONT = 0.1005, 0.0135, -0.056, 0.022
PRONG_TIP, PRONG_APART = 0.108, 0.0165


def draw(font):
    model, trigger, glass = Model(NAME + "Body"), Model("PhaserTrigger"), Model("PhaserGlass")
    draw_grip(model)
    draw_body(model, font)
    draw_fork(model)
    draw_capsule(model, glass)
    draw_trigger(trigger)
    return [model, trigger], glass


def grip_ring(along, wide, deep, sides=20):
    middle = GRIP_UP * along + GRIP_AHEAD * -0.001
    return [middle + RIGHT * math.cos(math.tau * i / sides) * wide + GRIP_AHEAD * math.sin(math.tau * i / sides) * deep for i in range(sides)]


def draw_grip(model):
    def rings(stops, paint):
        model.loft([grip_ring(along, GRIP_HALF_WIDTH + extra, GRIP_HALF_DEPTH + extra) for along, extra in stops], paint)
    ribs = []
    for along in spread(-0.056, 0.022, 5):
        ribs += [(along - 0.0062, -0.0010), (along - 0.0042, 0.0), (along + 0.0042, 0.0), (along + 0.0062, -0.0010)]
    rings([(-0.0685, -0.0016)] + ribs + [(0.034, -0.0016)], "rubber")
    rings([(0.031, -0.0012), (0.033, 0.0012), (0.040, 0.0016), (GRIP_TOP, 0.0016)], "frame")
    rings([(-0.0725, 0.0002), (-0.0712, 0.0018), (-0.0672, 0.0018), (-0.0660, 0.0002)], "accent")
    rings([(FOOT, -0.0030), (FOOT + 0.0025, 0.0004), (-0.0735, 0.0014), (-0.0715, 0.0004)], "frame")


def draw_body(model, font):
    """Two white half shells over a dark hull."""
    around = spread(0, 360, 40)
    model.cover(BODY, [BACK, -0.075, -0.06, -0.03, 0.0, 0.025, FRONT], around, "frame")
    for z, way in ((BACK, -AHEAD), (FRONT, AHEAD)):
        model.skin([BODY.on(z, angle) for angle in around[:-1]], [list(range(40))], "frame", [way])

    def plate(start, end, low, high, paint="shell", thick=PLATE, corner=0.005, steps=(8, 9)):
        model.panel(BODY, start, end, low, high, paint, thick=thick, corner=corner, gap=0.0006, chamfer=min(0.0008, thick * 0.4), steps=steps)
    for low, high in ((-40, 64), (116, 220)):
        plate(BACK + 0.012, 0.012, low, high)
        plate(0.014, FRONT - 0.004, low, high, corner=0.004, steps=(4, 9))
    for low, high in ((-52, -42), (222, 232)):
        plate(BACK + 0.014, FRONT - 0.006, low, high, "accent", 0.0014, 0.001, (8, 1))
    for side in (0, 180):
        for z in (BACK + 0.018, 0.005):
            model.disc(BODY.at(z, side, PLATE - 0.0002), BODY.outward(z, side), 0.0019, "steel", 6, 0.0009)
        model.words("STUN", 0.0105, "ink", on_side(BODY, -0.032, side, PLATE + 0.0003), font)
    # Cooling slits on the back.
    for up in (-0.007, 0.0, 0.007):
        model.box((0, BODY.middle(BACK) + up, BACK - 0.0002), (0.019, 0.0026, 0.0024), "hole", 0.0005)


def draw_fork(model):
    """Two prongs that lean toward each other at the tip, with the emitter's three rings between their feet."""
    model.turned([(FRONT - 0.003, 0.0), (FRONT - 0.003, 0.0165), (FRONT + 0.0035, 0.0165), (FRONT + 0.005, 0.015), (FRONT + 0.005, 0.0)], (0, MIDDLE, 0), AHEAD, "liner", 28)
    for step, radius in enumerate((0.0095, 0.0075, 0.0055)):
        start = FRONT + 0.0045 + step * 0.0068
        model.turned([(start, radius * 0.62), (start, radius), (start + 0.0042, radius), (start + 0.0042, radius * 0.62)], (0, MIDDLE, 0), AHEAD, "accent", 20, closed=True)
    model.turned([(FRONT + 0.004, 0.0), (FRONT + 0.004, 0.0036), (FRONT + 0.0255, 0.0030), (FRONT + 0.0285, 0.0)], (0, MIDDLE, 0), AHEAD, "glow", 14)
    for side in (-1, 1):
        sections = [(FRONT - 0.006, 0.0, 0.0046, 0.0150), (FRONT + 0.014, 0.0022, 0.0044, 0.0125), (FRONT + 0.034, 0.0018, 0.0036, 0.0088), (FRONT + 0.048, -0.0014, 0.0028, 0.0062)]

        def ring(z, out, wide, tall):
            middle = Vector((side * (PRONG_APART + out), MIDDLE, z))
            corners = [(1, 0.55), (0.55, 1), (-0.55, 1), (-1, 0.55), (-1, -0.55), (-0.55, -1), (0.55, -1), (1, -0.55)]
            return [middle + RIGHT * x * wide + UP * y * tall for x, y in corners]
        model.loft([ring(*section) for section in sections], "shell")
        z, out, wide, tall = sections[2]
        model.loft([ring(z + shift, out - 0.0002, wide + grow, tall + grow) for shift, grow in ((-0.0035, 0.0002), (-0.0028, 0.0010), (0.0022, 0.0006), (0.0030, -0.0004))], "accent")
        tip, foot = PRONG_TIP, sections[-1][0]
        spot = Vector((side * (PRONG_APART + sections[-1][1]), MIDDLE, 0))
        model.turned([(foot - 0.002, 0.0), (foot - 0.002, 0.0026), (tip - 0.0035, 0.0026), (tip, 0.0012), (tip + 0.0003, 0.0)], spot, AHEAD, "steel", 12)


def draw_capsule(model, glass):
    """A coil under a glass tube, held by two dark cradles on the top."""
    origin = (0, CAPSULE_HEIGHT, 0)
    length = CAPSULE_FRONT - CAPSULE_BACK
    model.box((0, 0.0925, (CAPSULE_BACK + CAPSULE_FRONT) / 2), (0.0225, 0.010, length + 0.010), "frame", 0.002)
    for end, way in ((CAPSULE_BACK, -1), (CAPSULE_FRONT, 1)):
        profile = [(-0.0055, 0.0), (-0.0055, 0.0140), (-0.0045, 0.0152), (0.0030, 0.0152), (0.0060, 0.0118), (0.0066, 0.0)]
        model.turned(profile, (0, CAPSULE_HEIGHT, end), AHEAD * way, "frame", 28)
        model.turned([(-0.0032, 0.0149), (-0.0028, 0.0157), (-0.0002, 0.0157), (0.0002, 0.0149)], (0, CAPSULE_HEIGHT, end), AHEAD * way, "accent", 28, closed=True)
    model.turned([(CAPSULE_BACK, 0.0042), (CAPSULE_FRONT, 0.0042)], origin, AHEAD, "steel", 12)
    turns, steps = 6, 12
    count = turns * steps
    start, reach = CAPSULE_BACK + 0.010, length - 0.020
    coil = [Vector((math.cos(math.tau * i / steps) * 0.0078, CAPSULE_HEIGHT + math.sin(math.tau * i / steps) * 0.0078, start + reach * i / count)) for i in range(count + 1)]
    model.tube(coil, 0.0015, "glow", 6)
    glass.turned([(CAPSULE_BACK + 0.002, CAPSULE_RADIUS), (CAPSULE_FRONT - 0.002, CAPSULE_RADIUS), (CAPSULE_FRONT - 0.002, CAPSULE_RADIUS - 0.0012), (CAPSULE_BACK + 0.002, CAPSULE_RADIUS - 0.0012)],
                 origin, AHEAD, "CraftGlass", 28, closed=True)


def draw_trigger(model):
    rings = []
    for up, along, wide, thick in ((0.054, 0.0300, 0.0046, 0.0042), (0.046, 0.0345, 0.0052, 0.0040), (0.037, 0.0386, 0.0054, 0.0034), (0.031, 0.0402, 0.0048, 0.0028), (0.0265, 0.0420, 0.0038, 0.0022)):
        rings.append([Vector((math.cos(math.tau * i / 12) * wide, up, along + math.sin(math.tau * i / 12) * thick)) for i in range(12)])
    model.loft(rings, "accent")
