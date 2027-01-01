# blender -b --factory-startup --python tools/craft/joints.py -- <boat|cart|toytrain>: which of a craft's parts hang loose, rest on an edge, come out through a panel or touch a wheel; ends with an error when any does
import importlib
import math
import sys
import traceback
from pathlib import Path

import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import paints
import shapes

PROJECT = HERE.parent.parent
FONT = PROJECT / "Assets/ThirdParty/Roboto/Roboto-Medium.ttf"
# How far off its holder a part may lie, how deep behind an open skin still counts as held, and how far out of a panel counts as out.
TOUCHING, BEHIND, OUT = 0.0015, 0.035, 0.004
# The plates are thinner than this: what reaches further in has gone through.
THROUGH_PLATE = 0.016
SKIN = 0.0005
CLEARANCE = 0.004
# Straight ahead of a craft, sitting and standing.
AHEAD, EYES = 2.5, (1.0, 1.2, 1.65)
# A gap no one sees: a flat face on a panel that is itself drawn in flats.
SEEN = 0.0025
# A block sunk this deep into another is held, whichever way it lies; a thinner piece has to lie flat.
SUNK, BLOCK = 0.005, 0.015
# Levers, aerials and horns end in the air.
FREE_ENDS = ("fittings.dash", "fittings.antenna", "boat.draw_float")


class Part:
    def __init__(self, label, paint, points, faces, feet, kind):
        self.label, self.paint, self.points, self.faces, self.feet, self.kind = label, paint, points, faces, feet, kind
        self.spread = points + [sum((points[corner] for corner in face), Vector()) / len(face) for face in faces]
        self.tree = BVHTree.FromPolygons(points, faces)
        self.low = Vector([min(point[axis] for point in points) for axis in range(3)])
        self.high = Vector([max(point[axis] for point in points) for axis in range(3)])

    def near(self, other, reach=TOUCHING):
        return all(self.low[axis] - reach <= other.high[axis] and other.low[axis] - reach <= self.high[axis] for axis in range(3))

    def holds(self, point):
        """Whether a point lies on this part or just under its skin."""
        spot, normal, _, distance = self.tree.find_nearest(point, BEHIND)
        if spot is None:
            return False
        return distance <= TOUCHING or self.kind != "lining" and (spot - point).normalized().dot(normal) > 0.5

    def thinnest(self):
        """The part's size across its narrowest way, whichever way it is turned."""
        middle = sum(self.points, Vector()) / len(self.points)
        ways = [self.tree.find_nearest(point)[1] for point in self.points[:40]]
        return min((max((point - middle).dot(way) for point in self.points) - min((point - middle).dot(way) for point in self.points) for way in ways if way.length > 0.5), default=0.0)

    def __str__(self):
        middle, size = (self.low + self.high) / 2, self.high - self.low
        return f"{self.label} {self.paint}, {size.x * 100:.1f} x {size.z * 100:.1f} x {size.y * 100:.1f} cm at ({-middle.x:.3f}, {middle.z:.3f}, {-middle.y:.3f})"


class Traced(shapes.Model):
    """Keeps every shape as a part of its own, with the line that draws it and the feet it can stand on."""

    def __init__(self, name):
        super().__init__(name)
        self.parts, self.within = [], None

    def _shape(self, kind, draw, feet):
        first, first_face, outer = len(self.points), len(self.faces), self.within
        self.within = kind
        draw()
        self.within = outer
        if outer:
            return
        points, faces = self.points[first:], [[corner - first for corner in face] for face in self.faces[first_face:]]
        calls = [f"{Path(frame.filename).stem}.{frame.name}:{frame.lineno}" for frame in traceback.extract_stack() if Path(frame.filename).parent == HERE and Path(frame.filename).stem not in ("joints", "shapes")]
        self.parts.append(Part(" > ".join(calls[1:]) or "".join(calls), self.paints[-1], points, faces, feet(points) if feet else [points], kind))

    def solid(self, points, faces, paint):
        self._shape("solid", lambda: super(Traced, self).solid(points, faces, paint), None)

    def skin(self, points, faces, paint, outward):
        self._shape("skin", lambda: super(Traced, self).skin(points, faces, paint, outward), None)

    def loft(self, rings, paint, ends=True):
        self._shape("loft", lambda: super(Traced, self).loft(rings, paint, ends), lambda _: [[shapes.to_blender(point) for point in ring] for ring in rings])

    def tube(self, path, radius, paint, sides=8, loop=False):
        ends = [[shapes.to_blender(point)] for point in (path if loop else (path[0], path[-1]))]
        self._shape("loop" if loop else "tube", lambda: super(Traced, self).tube(path, radius, paint, sides, loop), lambda _: ends)

    def turned(self, profile, origin, way, paint, sides=16, closed=False):
        self._shape("turned", lambda: super(Traced, self).turned(profile, origin, way, paint, sides, closed),
                    lambda points: [points[ring * sides:(ring + 1) * sides] for ring in range(len(profile))])

    def disc(self, centre, way, radius, paint, sides=8, height=0.0):
        self._shape("disc", lambda: super(Traced, self).disc(centre, way, radius, paint, sides, height), lambda points: [points[:sides]])

    def box(self, centre, size, paint, chamfer=0.006, turn=None, segments=1):
        spin = turn or Matrix.Identity(3)

        def sides(_):
            found = []
            for axis in range(3):
                for sign in (-1, 1):
                    first, second = [other for other in range(3) if other != axis]
                    corners = []
                    for a, b in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
                        corner = Vector((0, 0, 0))
                        corner[axis], corner[first], corner[second] = sign * size[axis] / 2, a * (size[first] / 2 - chamfer), b * (size[second] / 2 - chamfer)
                        corners.append(shapes.to_blender(spin @ corner + Vector(centre)))
                    found.append(corners)
            return found
        self._shape("box", lambda: super(Traced, self).box(centre, size, paint, chamfer, turn, segments), sides)

    def sheet(self, rows, paint, outward):
        self._shape("sheet", lambda: super(Traced, self).sheet(rows, paint, outward), None)

    def cover(self, shell, stops, angles, paint, lift=0.0, inside=False):
        self._shape("lining" if inside else "sheet", lambda: super(Traced, self).cover(shell, stops, angles, paint, lift, inside), None)

    def panel(self, *arguments, **settings):
        # The last third of a panel's rim is its foot.
        self._shape("free panel" if settings.get("back") else "panel", lambda: super(Traced, self).panel(*arguments, **settings), lambda points: [points[-self._foot(points, arguments, settings):]])

    def _foot(self, points, arguments, settings):
        across, up = settings.get("steps", (6, 4))
        for bend in (2, 3):
            rows = 2 * bend + up - 1
            count = 2 * (across + 1) + 2 * (rows - 2)
            top = (across + 1) * rows * (2 if settings.get("back") else 1)
            if top + 3 * count == len(points):
                return count
        raise ValueError("A panel's points no longer add up: follow shapes.Model.panel here.")

    def words(self, *arguments):
        self._shape("words", lambda: super(Traced, self).words(*arguments), None)


def touches(part, other):
    if not part.near(other):
        return False
    if part.tree.overlap(other.tree):
        return True
    return any(other.holds(point) for point in part.points) or any(part.holds(point) for point in other.points)


def groups(parts):
    """Parts that hang together, the largest group first."""
    loose, found = set(range(len(parts))), []
    while loose:
        group, front = set(), [loose.pop()]
        while front:
            here = front.pop()
            group.add(here)
            reached = [there for there in loose if touches(parts[here], parts[there])]
            loose.difference_update(reached)
            front += reached
        found.append(group)
    return sorted(found, key=len, reverse=True)


def gap_under(part, foot, parts):
    """The widest gap between a foot and whatever is nearest to it."""
    others = [other for other in parts if other is not part and part.near(other, BEHIND)]

    def gap(point):
        if any(other.holds(point) for other in others):
            return 0.0
        found = [other.tree.find_nearest(point)[3] for other in others]
        return min(found, default=1.0)
    return max(gap(point) for point in foot)


def sunk(part, parts):
    """Whether part of a block lies well inside another part, or another inside it."""
    def deep(point, holder):
        spot, normal, _, distance = holder.tree.find_nearest(point)
        return distance > min(SUNK, thin / 8) and (spot - point).normalized().dot(normal) > 0.5
    thin = part.thinnest()
    return any(part.near(other) and (any(deep(point, other) for point in part.spread) or any(deep(point, part) for point in other.spread)) for other in parts if other is not part)


def standing_free(part, parts):
    """A ring or a guard held by what runs through it."""
    return part.kind == "turned" and any(part.near(other) and part.tree.overlap(other.tree) for other in parts if other is not part)


def resting(parts):
    """Parts with a gap under even their best side, and tubes with an end in the air."""
    for part in parts:
        if part.kind in ("loop", "sheet", "lining", "skin", "words", "solid", "free panel"):
            continue
        gaps = [gap_under(part, foot, parts) for foot in part.feet]
        if part.kind == "tube" and not any(name in part.label for name in FREE_ENDS):
            for end, gap in zip(("first", "last"), gaps):
                if gap > SEEN:
                    yield f"{part}: its {end} end is {gap * 1000:.0f} mm off"
        elif part.kind != "tube" and min(gaps) > SEEN and not ((part.kind == "loft" or part.kind != "panel" and part.thinnest() > BLOCK) and sunk(part, parts)) and not standing_free(part, parts):
            yield f"{part}: {min(gaps) * 1000:.0f} mm under its best side"


def coming_through(parts, craft):
    """Parts with a piece on each side of a white panel or of the glass."""
    panels = [part for part in parts if part.kind == "panel" and part.paint == "shell" or part.paint == paints.GLASS]
    meant = getattr(craft, "THROUGH", ())
    for part in parts:
        if part.kind in ("panel", "words", "sheet", "lining", "skin") or any(name in part.label for name in meant):
            continue
        for panel in panels:
            if not part.near(panel):
                continue
            out, least, deep = 0.0, *((SKIN, SKIN) if panel.paint == paints.GLASS else (OUT, THROUGH_PLATE))
            for face, sheet in part.tree.overlap(panel.tree):
                corners = [panel.points[corner] for corner in panel.faces[sheet]]
                normal = (corners[1] - corners[0]).cross(corners[2] - corners[0])
                heights = [(part.points[corner] - corners[0]).dot(normal.normalized()) for corner in part.faces[face]]
                if normal.length > 1e-9 and max(heights) > least and min(heights) < -deep:
                    out = max(out, max(heights))
            if out:
                yield f"{part}: {out * 100:.1f} cm out of the panel {panel.label}"


def beside_the_rim(parts):
    """Pieces of the dash a player ahead of the craft sees past its rim; a windscreen covers them as well."""
    dash = [part for part in parts if "fittings.dash" in part.label]
    others = [part for part in parts if part not in dash and "fittings.seat" not in part.label]
    for part in dash:
        for height in EYES:
            eye = shapes.to_blender((0, height, AHEAD))
            seen = [point for point in part.spread if not any(other.tree.ray_cast(eye, point - eye, (point - eye).length)[0] for other in others)]
            if seen:
                yield f"{part}: {len(seen)} of its {len(part.spread)} points show past the rim from {height} m up"


def at_the_wheels(parts, rolling, craft):
    """Parts of the body nearer to a wheel than the clearance, at any turn of the axles; what holds an axle may touch it."""
    for along in craft.AXLES:
        for index in range(24):
            turn = Matrix.Rotation(math.tau * index / 24 / 20, 3, "X")
            for wheel in (part for part in rolling if part.paint == "rubber"):
                points = [turn @ point + shapes.to_blender((0, craft.WHEEL_RADIUS, along)) for point in wheel.points]
                there = Part(wheel.label, wheel.paint, points, wheel.faces, [], wheel.kind)
                for part in parts:
                    if not part.near(there, CLEARANCE):
                        continue
                    gap = min(part.tree.find_nearest(point)[3] for point in points)
                    if gap < CLEARANCE or part.tree.overlap(there.tree):
                        yield f"{part}: {gap * 1000:.1f} mm from a wheel at {along}"


def main(which):
    craft = importlib.import_module(which)
    craft.Model = Traced
    bpy.ops.wm.read_factory_settings(use_empty=True)
    drawn, glass = craft.draw(bpy.data.fonts.load(str(FONT)))
    body = drawn[0].parts + (glass.parts if glass else [])
    faults = 0
    hanging = groups(body)
    lists = [("Hang loose from the craft", [f"together: {'; '.join(str(body[index]) for index in sorted(group))}" for group in hanging[1:]]),
             ("Rest on less than a whole side", list(resting(body))), ("Come out through a panel", list(coming_through(body, craft))), ("Show past the rim from ahead", list(beside_the_rim(body)))]
    for rolling in drawn[1:]:
        lists += [(f"Rest on less than a whole side ({rolling.name})", list(resting(rolling.parts)))]
        if hasattr(craft, "AXLES"):
            lists += [("Too near a wheel", list(at_the_wheels(body, rolling.parts, craft)))]
    print(f"JOINTS {craft.NAME}: {len(body)} parts")
    for title, found in lists:
        found = list(dict.fromkeys(found))
        faults += len(found)
        print(f"JOINTS {title}: {len(found)}")
        for line in found:
            print("JOINTS   ", line)
    if faults:
        sys.exit(f"{craft.NAME} has {faults} faults in its joints.")


main(sys.argv[sys.argv.index("--") + 1])
