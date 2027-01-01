"""The round opening the Latchkey and its doorways share."""
import math

from mathutils import Vector

from shapes import spread


class Round:
    def __init__(self, radius, middle, steps):
        self.radius, self.middle, self.steps = radius, Vector(middle), steps

    def at(self, degrees, out=0.0, along=0.0):
        """A point `out` metres outside the opening; 0 degrees is the right side and 90 the top."""
        turn = math.radians(degrees)
        return self.middle + Vector(((self.radius + out) * math.cos(turn), (self.radius + out) * math.sin(turn), along))

    def rings(self, profile, start=0.0, end=360.0):
        """One closed ring of (out, along) stops at each step of the way from `start` to `end` degrees."""
        count = max(1, round(self.steps * (end - start) / 360))
        return [[self.at(degrees, out, along) for out, along in profile] for degrees in spread(start, end, count)]

    def hoop(self, model, profile, paint):
        """The profile taken all the way round, with no seam."""
        model.turned([(along, self.radius + out) for out, along in profile], self.middle, (0, 0, 1), paint, self.steps, closed=True)

    def film(self, model, along, paint, out=0.0):
        model.disc(self.middle + Vector((0, 0, along)), (0, 0, 1), self.radius + out, paint, self.steps)
