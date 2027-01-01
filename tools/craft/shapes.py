"""Shapes for the ridden craft, written in Unity's axes (x right, y up, z forward, metres) and kept in Blender's."""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

STEP = 1e-3
FLAT_UV, NOT_FLAT = "Flat", (-1, -1)


def to_blender(point):
    return Vector((-point[0], -point[2], point[1]))


def curve(stops):
    """A smooth line through (place, value) stops that never overshoots them."""
    places, values = zip(*stops)
    slopes = [(values[i + 1] - values[i]) / (places[i + 1] - places[i]) for i in range(len(stops) - 1)]
    tangents = [slopes[0]] + [0 if a * b <= 0 else 2 * a * b / (a + b) for a, b in zip(slopes, slopes[1:])] + [slopes[-1]]

    def at(place):
        place = min(max(place, places[0]), places[-1])
        index = next(i for i in range(len(slopes)) if place <= places[i + 1])
        width = places[index + 1] - places[index]
        t = (place - places[index]) / width
        return ((1 + 2 * t) * (1 - t) ** 2 * values[index] + t * (1 - t) ** 2 * width * tangents[index]
                + t * t * (3 - 2 * t) * values[index + 1] + t * t * (t - 1) * width * tangents[index + 1])
    return at


def spread(start, end, count):
    return [start + (end - start) * index / count for index in range(count + 1)]


class Shell:
    """A rounded hull along z: at every z a superellipse, met by angle (0 right, 90 top, 180 left)."""

    def __init__(self, half_width, middle, above, below, power=2.4, across=0.0):
        self.half_width, self.middle, self.above, self.below = half_width, middle, above, below
        self.power, self.across = power, across

    def on(self, z, angle):
        cosine, sine = math.cos(math.radians(angle)), math.sin(math.radians(angle))
        sideways = math.copysign(abs(cosine) ** (2 / self.power), cosine) * self.half_width(z)
        upward = math.copysign(abs(sine) ** (2 / self.power), sine) * (self.above(z) if sine > 0 else self.below(z))
        return Vector((self.across + sideways, self.middle(z) + upward, z))

    def outward(self, z, angle):
        along = self.on(z + STEP, angle) - self.on(z - STEP, angle)
        about = self.on(z, angle + 0.1) - self.on(z, angle - 0.1)
        normal = along.cross(about).normalized()
        away = self.on(z, angle) - Vector((self.across, self.middle(z), z))
        return normal if normal.dot(away) >= 0 else -normal

    def at(self, z, angle, lift=0.0):
        return self.on(z, angle) + self.outward(z, angle) * lift

    def per_degree(self, z, angle):
        return (self.on(z, angle + 1) - self.on(z, angle - 1)).length / 2


class Model:
    """Everything drawn with one texture; each face carries the name of its paint."""

    def __init__(self, name):
        self.name, self.points, self.faces, self.paints, self.flat = name, [], [], [], {}

    def land(self, point, way, reach=0.03):
        """Where a fitting comes to lie on what is drawn so far, and the way that spot faces; a hull drawn in flats lies lower than its curve."""
        point, way = Vector(point), Vector(way).normalized()
        spot, normal, _, _ = BVHTree.FromPolygons(self.points, self.faces).ray_cast(to_blender(point + way * reach), -to_blender(way), 2 * reach)
        if spot is None:
            raise ValueError(f"Nothing is drawn under the fitting at {tuple(round(value, 3) for value in point)}: draw what holds it first, or move it.")
        # Turning a point into Blender's axes and back are each other's undoing.
        return Vector((-spot.x, spot.z, -spot.y)), Vector((-normal.x, normal.z, -normal.y))

    def _take(self, points, faces, paint):
        start = len(self.points)
        self.points += points
        self.faces += [[start + corner for corner in face] for face in faces]
        self.paints += [paint] * len(faces)

    def skin(self, points, faces, paint, outward):
        """An open sheet; `outward` gives each face the way it is seen from."""
        turned = [to_blender(point) for point in points]
        laid = []
        for face, way in zip(faces, outward):
            normal = Vector((0, 0, 0))
            for first, second in zip(face, face[1:] + face[:1]):
                normal += turned[first].cross(turned[second])
            laid.append(face if normal.dot(to_blender(way)) >= 0 else face[::-1])
        self._take(turned, laid, paint)

    def solid(self, points, faces, paint):
        data = bmesh.new()
        made = [data.verts.new(to_blender(point)) for point in points]
        for face in faces:
            data.faces.new([made[corner] for corner in face])
        self._closed(data, paint)

    def _closed(self, data, paint):
        # Turning a part leaves its faces' old directions behind, and the outward ones are worked out from those.
        data.normal_update()
        bmesh.ops.recalc_face_normals(data, faces=data.faces)
        data.verts.index_update()
        self._take([vertex.co.copy() for vertex in data.verts], [[vertex.index for vertex in face.verts] for face in data.faces], paint)
        data.free()

    def loft(self, rings, paint, ends=True):
        count = len(rings[0])
        faces = [[ring * count + index, ring * count + (index + 1) % count, (ring + 1) * count + (index + 1) % count, (ring + 1) * count + index]
                 for ring in range(len(rings) - 1) for index in range(count)]
        if ends:
            faces += [list(range(count)), [(len(rings) - 1) * count + index for index in range(count)]]
        self.solid([point for ring in rings for point in ring], faces, paint)

    def box(self, centre, size, paint, chamfer=0.006, turn=None, segments=1):
        data = bmesh.new()
        bmesh.ops.create_cube(data, size=1)
        spin = turn or Matrix.Identity(3)
        for vertex in data.verts:
            vertex.co = Vector((vertex.co.x * size[0], vertex.co.y * size[1], vertex.co.z * size[2]))
        if chamfer:
            bmesh.ops.bevel(data, geom=list(data.edges), offset=chamfer, segments=segments, profile=0.5, affect="EDGES")
        for vertex in data.verts:
            vertex.co = to_blender(spin @ vertex.co + Vector(centre))
        self._closed(data, paint)

    def tube(self, path, radius, paint, sides=8, loop=False):
        path = [Vector(point) for point in path]
        count = len(path)
        ahead = [(path[(i + 1) % count] - path[i - 1] if loop else path[min(i + 1, count - 1)] - path[max(i - 1, 0)]).normalized() for i in range(count)]
        side = ahead[0].orthogonal().normalized()
        rings = []
        for point, way in zip(path, ahead):
            side = (side - way * side.dot(way)).normalized()
            other = way.cross(side)
            rings.append([point + (side * math.cos(math.tau * i / sides) + other * math.sin(math.tau * i / sides)) * radius for i in range(sides)])
        if not loop:
            self.loft(rings, paint)
            return
        # The frame may come back turned: close onto the nearest corner.
        shift = min(range(sides), key=lambda i: (rings[0][i] - rings[-1][0]).length + (rings[-1][0] - path[-1]).length)
        points = [point for ring in rings for point in ring]
        faces = [[r * sides + i, r * sides + (i + 1) % sides, (r + 1) * sides + (i + 1) % sides, (r + 1) * sides + i] for r in range(count - 1) for i in range(sides)]
        last = (count - 1) * sides
        faces += [[last + i, last + (i + 1) % sides, (i + 1 + shift) % sides, (i + shift) % sides] for i in range(sides)]
        self.solid(points, faces, paint)

    def turned(self, profile, origin, way, paint, sides=16, closed=False):
        """(along, radius) stops spun about `way`; a closed profile is a ring with a hole through it."""
        way, origin = Vector(way).normalized(), Vector(origin)
        side = way.orthogonal().normalized()
        other = way.cross(side)
        rings = [[origin + way * along + (side * math.cos(math.tau * i / sides) + other * math.sin(math.tau * i / sides)) * max(radius, 1e-4) for i in range(sides)]
                 for along, radius in (profile + profile[:1] if closed else profile)]
        if not closed:
            self.loft(rings, paint)
            return
        count = len(profile)
        faces = [[r * sides + i, r * sides + (i + 1) % sides, (r + 1) % count * sides + (i + 1) % sides, (r + 1) % count * sides + i] for r in range(count) for i in range(sides)]
        self.solid([point for ring in rings[:-1] for point in ring], faces, paint)

    def disc(self, centre, way, radius, paint, sides=8, height=0.0):
        """A flat round, or with a height a fastener's head."""
        way, centre = Vector(way).normalized(), Vector(centre)
        side = way.orthogonal().normalized()
        other = way.cross(side)

        def ring(size, up):
            return [centre + way * up + (side * math.cos(math.tau * i / sides) + other * math.sin(math.tau * i / sides)) * size for i in range(sides)]
        if not height:
            self.skin(ring(radius, 0), [list(range(sides))], paint, [way])
            return
        points = ring(radius, 0) + ring(radius * 0.8, height)
        sheet = [[i, (i + 1) % sides, sides + (i + 1) % sides, sides + i] for i in range(sides)]
        ways = [points[i] + points[(i + 1) % sides] - centre * 2 for i in range(sides)]
        self.skin(points, sheet + [list(range(sides, 2 * sides))], paint, ways + [way])

    def sheet(self, rows, paint, outward):
        """A grid of points, seen from the side `outward(row, column)` names."""
        wide = len(rows[0])
        faces, ways = [], []
        for row in range(len(rows) - 1):
            for column in range(wide - 1):
                faces.append([row * wide + column, row * wide + column + 1, (row + 1) * wide + column + 1, (row + 1) * wide + column])
                ways.append(outward(row, column))
        self.skin([point for row in rows for point in row], faces, paint, ways)

    def lay_flat(self, rows):
        """Keeps the sheet just drawn from these rows in one piece on the texture, where the unwrap would cut a curved one across."""
        first, middle, run = len(self.points) - len(rows) * len(rows[0]), len(rows[0]) // 2, 0.0
        for index, row in enumerate(rows):
            run += (row[middle] - rows[index - 1][middle]).length if index else 0
            reach = 0.0
            for column, point in enumerate(row):
                reach += (point - row[column - 1]).length if column else 0
                self.flat[first + index * len(row) + column] = (run, reach)

    def cover(self, shell, stops, angles, paint, lift=0.0, inside=False):
        """The bare hull between stops along z and angles round it."""
        rows = [[shell.at(z, angle, lift) for angle in angles] for z in stops]
        sign = -1 if inside else 1
        self.sheet(rows, paint, lambda row, column: shell.outward((stops[row] + stops[row + 1]) / 2, (angles[column] + angles[column + 1]) / 2) * sign)

    def panel(self, shell, start, end, low, high, paint, lift=0.0, thick=0.01, corner=0.03, gap=0.0025, chamfer=0.003, steps=(6, 4), back=None):
        """A plate laid on a hull with round corners, a chamfered edge and a gap to its neighbours; `back` paints the underside of one that stands free."""
        middle = (start + end) / 2, (low + high) / 2
        degree = shell.per_degree(*middle)
        tall = (high - low) * degree - 2 * gap
        corner = min(corner, tall / 2.05, (end - start) / 2.05 - gap)
        # A small corner is one cut; only a big one is seen round.
        bend = (0.0, 1.0) if corner < 0.019 else (0.0, 0.2, 1.0)
        inner = [corner + (tall - 2 * corner) * i / steps[1] for i in range(1, steps[1])]
        rows = [corner * part for part in bend] + inner + [tall - corner * part for part in reversed(bend)]

        def inset(up):
            edge = min(up, tall - up)
            return corner - math.sqrt(max(corner ** 2 - (corner - edge) ** 2, 0)) if edge < corner else 0.0

        def grid(shrink, height):
            made = []
            for up in rows:
                squeezed = shrink + up * (tall - 2 * shrink) / tall
                pull = gap + shrink + inset(up)
                made.append([shell.at(z, low + (gap + squeezed) / degree, height) for z in spread(start + pull, end - pull, steps[0])])
            return made

        def rim(made):
            return ([made[0][i] for i in range(steps[0] + 1)] + [row[-1] for row in made[1:]] + [made[-1][i] for i in range(steps[0] - 1, -1, -1)]
                    + [row[0] for row in made[-2:0:-1]])
        top = grid(chamfer, lift + thick)

        def facing(row, column):
            return shell.outward(start + (end - start) * (column + 0.5) / steps[0], low + (gap + (rows[row] + rows[row + 1]) / 2) / degree)
        self.sheet(top, paint, facing)
        # The hull under a panel is drawn in fewer flats, so a hidden foot goes deep enough to meet it.
        foot = grid(0, lift - (0.004 if back else 0.014))
        if back:
            self.sheet(foot, back, lambda row, column: -facing(row, column))
        rings = [rim(top), rim(grid(0, lift + thick - chamfer)), rim(foot)]
        count = len(rings[0])
        points = [point for ring in rings for point in ring]
        faces, ways = [], []

        def across(i):
            return (rings[1][(i + 1) % count] - rings[1][i]).cross(rings[1][i] - rings[2][i])
        # The rim runs one way round, so all its edges turn outward together; judged one by one, a long plate on a tapering hull gets some wrong.
        centre = shell.at(*middle, lift)
        sign = 1 if sum(across(i).dot(rings[1][i] - centre) for i in range(count)) > 0 else -1
        for ring in range(2):
            for i in range(count):
                j = (i + 1) % count
                faces.append([ring * count + i, ring * count + j, (ring + 1) * count + j, (ring + 1) * count + i])
                # A plate that wraps round its hull faces another way at every edge.
                face_way = (rings[1][i] - rings[2][i]).normalized()
                out = across(i).normalized() * sign
                ways.append(out + face_way * (out.length if ring == 0 else 0))
        self.skin(points, faces, paint, ways)

    def words(self, text, size, paint, place, font):
        """Flat letters; `place(right, up)` puts a point of the lettering, counted from its middle, and gives its outward way."""
        lettering = bpy.data.curves.new("Words", "FONT")
        lettering.body, lettering.size, lettering.font = text, size, font
        lettering.align_x, lettering.align_y, lettering.resolution_u = "CENTER", "CENTER", 2
        holder = bpy.data.objects.new("Words", lettering)
        bpy.context.collection.objects.link(holder)
        bpy.context.view_layer.update()
        flat = holder.to_mesh()
        placed = [place(vertex.co.x, vertex.co.y) for vertex in flat.vertices]
        faces = [list(face.vertices) for face in flat.polygons]
        self.skin([point for point, _ in placed], faces, paint, [placed[face[0]][1] for face in faces])
        holder.to_mesh_clear()
        bpy.data.objects.remove(holder)

    def finish(self, paints, sharp=50):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.points, [], self.faces)
        if self.flat:
            laid = mesh.uv_layers.new(name=FLAT_UV).uv
            for loop in mesh.loops:
                laid[loop.index].vector = self.flat.get(loop.vertex_index, NOT_FLAT)
        names = sorted(set(self.paints))
        for name in names:
            mesh.materials.append(paints[name])
        mesh.polygons.foreach_set("material_index", [names.index(paint) for paint in self.paints])
        made = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(made)
        bpy.context.view_layer.objects.active = made
        made.select_set(True)
        for kind, settings in (("TRIANGULATE", {}), ("WEIGHTED_NORMAL", {"mode": "FACE_AREA", "keep_sharp": True})):
            if kind == "WEIGHTED_NORMAL":
                mesh.shade_smooth()
                mesh.set_sharp_from_angle(angle=math.radians(sharp))
            modifier = made.modifiers.new(kind, kind)
            for setting, value in settings.items():
                setattr(modifier, setting, value)
            bpy.ops.object.modifier_apply(modifier=modifier.name)
        made.select_set(False)
        return made


def on_side(shell, z, angle, lift=0.0125):
    """Places lettering on a hull's side, upright and read from outside."""
    degree = shell.per_degree(z, angle)
    right_side = math.cos(math.radians(angle)) > 0

    def place(right, up):
        spot = (z + right, angle + up / degree) if right_side else (z - right, angle - up / degree)
        return shell.at(*spot, lift), shell.outward(*spot)
    return place
