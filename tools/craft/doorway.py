"""The Latchkey's two doorways: deep round frames that stand against a wall, in the look of the boat and the cart. Zero is on the floor at the wall, z out of the wall. The view between the sides is the SDK's, put in by LatchkeyDoorways.cs."""

from rounds import Round
from shapes import Model

NAME = "LatchkeyDoorway"
TRIANGLES = 9000
# At the craft's usual angle the plates' outer faces land on each other in the texture.
UNWRAP_ANGLE = 0.7
# The circle dips a centimetre into the floor, so its lowest part never lies flush with it and there is no step.
OPENING = Round(1.1, (0, 1.09, 0), 64)
# The player's body has to clear the wall before their head meets the film, so the film stands this far out.
DEPTH, FILM = 0.46, 0.43
# Where one white plate ends and the next begins. The lowest joint would be under the feet, so there is none.
JOINTS = (40, 140, 220, 320)
JOINT_GAP = 0.3


def draw(font):
    return [frame("One", "glow", 1), frame("Two", "violet", 2)], None


def frame(which, glow, bars):
    model = Model(NAME + which)
    OPENING.hoop(model, [(0.0, 0.0), (0.13, 0.0), (0.13, 0.04), (0.105, 0.09), (0.105, DEPTH - 0.05), (0.09, DEPTH - 0.02), (0.012, DEPTH - 0.02), (0.0, DEPTH - 0.03)], "frame")
    draw_plates(model)
    # The SDK cuts the far doorway's first centimetre out of the view through this one. The lamp stays inside that,
    # or its back shows there as a dark ring with stepped edges. The ring itself overlaps the edge of the view.
    for paint, lip, back, front in (("frame", -0.022, -0.005, 0.006), (glow, -0.016, 0.006, 0.009)):
        OPENING.hoop(model, [(0.004, FILM + back), (lip, FILM + back), (lip, FILM + front), (0.004, FILM + front)], paint)
    draw_badge(model, glow, bars)
    return model


def draw_plates(model):
    """White plates over the dark frame, with an amber line in every joint."""
    profile = [(0.108, 0.085), (0.13, 0.085), (0.138, 0.095), (0.138, DEPTH - 0.055), (0.112, DEPTH - 0.004), (0.028, DEPTH - 0.004), (0.02, DEPTH - 0.012), (0.02, DEPTH - 0.024), (0.1, DEPTH - 0.024), (0.108, DEPTH - 0.055)]
    line = [(0.1, 0.1), (0.131, 0.1), (0.131, DEPTH - 0.057), (0.108, DEPTH - 0.0095), (0.034, DEPTH - 0.0095), (0.034, DEPTH - 0.024), (0.1, DEPTH - 0.024)]
    for start, end in zip(JOINTS, JOINTS[1:] + (JOINTS[0] + 360,)):
        model.loft(OPENING.rings(profile, start + JOINT_GAP, end - JOINT_GAP), "shell")
    OPENING.hoop(model, [(0.134, 0.235), (0.1415, 0.235), (0.1415, 0.262), (0.134, 0.262)], "accent")
    for joint in JOINTS:
        model.loft(OPENING.rings(line, joint - 2 * JOINT_GAP, joint + 2 * JOINT_GAP), "accent")


def draw_badge(model, glow, bars):
    """One bar or two over the opening, so nobody needs the colours to tell the doorways apart."""
    up = OPENING.middle.y + OPENING.radius + 0.066
    model.box((0, up, DEPTH - 0.002), (0.26, 0.062, 0.02), "frame", 0.006)
    for bar in range(bars):
        model.box(((bar - (bars - 1) / 2) * 0.1, up, DEPTH + 0.009), (0.07, 0.022, 0.006), glow, 0.002)
    for joint in JOINTS:
        for beside in (-4, 4):
            model.disc(OPENING.at(joint + beside, 0.07, DEPTH - 0.004), (0, 0, 1), 0.011, "steel", 6, 0.005)
