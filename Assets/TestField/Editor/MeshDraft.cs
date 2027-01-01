using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    public sealed class MeshDraft
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        // Triangles from here on are bare or painted steel, a submesh of their own.
        int metalFrom = -1;

        // Where the parts drawn next stand and how they are turned.
        public Matrix4x4 Placement = Matrix4x4.identity;

        public bool HasPaint => metalFrom != 0;
        public bool HasMetal => metalFrom >= 0;

        public void StartMetal() => metalFrom = triangles.Count;

        static readonly Vector3[] BoxNormals = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right, Vector3.up, Vector3.down };

        static Vector3 UpOf(Vector3 normal) => Mathf.Abs(normal.y) > 0.5f ? Vector3.forward : Vector3.up;

        static Vector3 RightOf(Vector3 normal, Vector3 up) => Vector3.Cross(up, -normal);

        // A rectangle seen from the side its normal points to, the texture's top toward `up`.
        public void Face(Vector3 centre, Vector3 normal, Vector3 up, float width, float height, Rect uv)
        {
            var right = RightOf(normal, up) * (width / 2f);
            var top = up * (height / 2f);
            Polygon(normal, new[] { centre - right - top, centre - right + top, centre + right + top, centre + right - top },
                new[] { new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMax, uv.yMin) });
        }

        // A flat piece fanned out from its middle, so its outline may carry points along its straight sides.
        public void Fan(Vector3 middle, Vector3 normal, Vector3[] outline, Func<Vector3, Vector2> uvOf)
        {
            var points = outline.Prepend(middle).Append(outline[0]).ToArray();
            Polygon(normal, points, Array.ConvertAll(points, point => uvOf(point)));
        }

        // Three or four points in order round the outline; the side facing `toward` is the one that shows.
        public void Patch(Vector3[] points, Vector3 toward, Vector2[] pointUvs)
        {
            var normal = FlatNormal(points[0], points[1], points[2]);
            Polygon(Vector3.Dot(normal, toward) < 0f ? -normal : normal, points, pointUvs);
        }

        // A patch wearing the part of `uv` that suits its outline: corner, corner, corner, corner.
        public void Patch(Vector3[] points, Vector3 toward, Rect uv) =>
            Patch(points, toward, new[] { new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMax, uv.yMin) });

        // Seen from inside only, wearing one round picture: straight up in its middle, `rimAngle` degrees from there at its edge, north at its top.
        public void SkyDome(float radius, int around, int rings, float rimAngle)
        {
            for (var ring = 0; ring < rings; ring++)
                for (var step = 0; step < around; step++)
                {
                    // The innermost ring meets in one point, so its patches are triangles.
                    var spots = new[] { (ring, step), (ring + 1, step), (ring + 1, step + 1), (ring, step + 1) }.Skip(ring == 0 ? 1 : 0).ToArray();
                    if (ring == 0) spots[2] = (0, step);
                    var points = Array.ConvertAll(spots, spot => Direction(spot) * radius);
                    Patch(points, -points[0] - points[1], Array.ConvertAll(spots, PictureSpot));
                }

            float Turn(int step) => step % around * 2f * Mathf.PI / around;

            Vector3 Direction((int ring, int step) spot)
            {
                var fromTop = spot.ring * rimAngle / rings * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(Turn(spot.step)) * Mathf.Sin(fromTop), Mathf.Cos(fromTop), Mathf.Cos(Turn(spot.step)) * Mathf.Sin(fromTop));
            }

            Vector2 PictureSpot((int ring, int step) spot) =>
                new Vector2(0.5f, 0.5f) + new Vector2(Mathf.Sin(Turn(spot.step)), Mathf.Cos(Turn(spot.step))) * (0.5f * spot.ring / rings);
        }

        // Vector3.normalized gives zero for very small faces.
        static Vector3 FlatNormal(Vector3 a, Vector3 b, Vector3 c)
        {
            var cross = Vector3.Cross(b - a, c - a);
            return cross / cross.magnitude;
        }

        public int TriangleCount => triangles.Count / 3;
        public IReadOnlyList<Vector3> Points => vertices;

        public void Box(Vector3 centre, Vector3 size, Func<Vector3, Vector2, Rect> uvOf) => ChamferedBox(centre, size, 0f, uvOf);

        // `uvOf` gets a face's normal and its width and height; the bevels take the top face's texture.
        public void ChamferedBox(Vector3 centre, Vector3 size, float chamfer, Func<Vector3, Vector2, Rect> uvOf)
        {
            var half = size / 2f;
            foreach (var normal in BoxNormals)
            {
                var up = UpOf(normal);
                var width = Mathf.Abs(Vector3.Dot(RightOf(normal, up), size)) - 2f * chamfer;
                var height = Mathf.Abs(Vector3.Dot(up, size)) - 2f * chamfer;
                Face(centre + Vector3.Scale(normal, half), normal, up, width, height, uvOf(normal, new Vector2(width, height)));
            }
            if (chamfer <= 0f) return;
            var inner = half - Vector3.one * chamfer;
            var bevel = uvOf(Vector3.up, new Vector2(chamfer, chamfer));
            var bevelUv = new[] { new Vector2(bevel.xMin, bevel.yMin), new Vector2(bevel.xMin, bevel.yMax), new Vector2(bevel.xMax, bevel.yMax), new Vector2(bevel.xMax, bevel.yMin) };
            for (var axis = 0; axis < 3; axis++)
                foreach (var firstSign in new[] { -1f, 1f })
                    foreach (var secondSign in new[] { -1f, 1f })
                    {
                        var first = Vector3.zero;
                        var second = Vector3.zero;
                        var along = Vector3.zero;
                        first[(axis + 1) % 3] = firstSign;
                        second[(axis + 2) % 3] = secondSign;
                        along[axis] = inner[axis];
                        var corner = Vector3.Scale(first + second, inner);
                        Polygon((first + second) / Mathf.Sqrt(2f), new[]
                        {
                            centre + corner + first * chamfer - along, centre + corner + first * chamfer + along,
                            centre + corner + second * chamfer + along, centre + corner + second * chamfer - along,
                        }, bevelUv);
                    }
            for (var index = 0; index < 8; index++)
            {
                var sign = new Vector3((index & 1) == 0 ? -1f : 1f, (index & 2) == 0 ? -1f : 1f, (index & 4) == 0 ? -1f : 1f);
                var corner = centre + Vector3.Scale(sign, inner);
                Polygon(sign / Mathf.Sqrt(3f), new[]
                {
                    corner + Vector3.right * (sign.x * chamfer), corner + Vector3.up * (sign.y * chamfer), corner + Vector3.forward * (sign.z * chamfer),
                }, new[] { bevelUv[0], bevelUv[1], bevelUv[2] });
            }
        }

        public void UprightCylinder(Vector3 foot, float radius, float height, int sides, Rect uv)
        {
            var side = vertices.Count;
            for (var index = 0; index <= sides; index++)
            {
                var angle = index * 2f * Mathf.PI / sides;
                var normal = new Vector3(Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
                var u = Mathf.Lerp(uv.xMin, uv.xMax, index / (float)sides);
                Add(foot + normal * radius, normal, new Vector2(u, uv.yMin));
                Add(foot + normal * radius + Vector3.up * height, normal, new Vector2(u, uv.yMax));
            }
            Strip(side, sides);
            foreach (var cap in new[] { Vector3.up, Vector3.down })
            {
                var ring = new Vector3[sides];
                var ringUv = new Vector2[sides];
                for (var index = 0; index < sides; index++)
                {
                    var angle = index * 2f * Mathf.PI / sides;
                    ring[index] = foot + new Vector3(Mathf.Sin(angle) * radius, cap.y > 0f ? height : 0f, -Mathf.Cos(angle) * radius);
                    ringUv[index] = uv.center;
                }
                Polygon(cap, ring, ringUv);
            }
        }

        // Turned on a lathe round the upright axis: `profile` runs along the outline as radius and height, its outer side to the
        // left of the way it runs. Smooth round the axis, a crisp edge at each point of the profile unless it is `rounded`.
        // `wallsLean`: degrees the light on upright walls is tipped up. A wall seen only from above, edge-on, else mirrors the room as a light sliver.
        public void Turned(Vector2[] profile, int sides, Rect uv, bool rounded = false, float wallsLean = 0f)
        {
            Vector2 Outward(int ring)
            {
                var outward = new Vector2(profile[ring + 1].y - profile[ring].y, profile[ring].x - profile[ring + 1].x).normalized;
                return Mathf.Abs(outward.y) > 0.001f ? outward : new Vector2(outward.x * Mathf.Cos(wallsLean * Mathf.Deg2Rad), Mathf.Sin(wallsLean * Mathf.Deg2Rad));
            }
            for (var ring = 0; ring < profile.Length - 1; ring++)
            {
                Vector2 from = profile[ring], to = profile[ring + 1];
                var outward = Outward(ring);
                var atFrom = rounded && ring > 0 ? (outward + Outward(ring - 1)).normalized : outward;
                var atTo = rounded && ring < profile.Length - 2 ? (outward + Outward(ring + 1)).normalized : outward;
                var start = vertices.Count;
                for (var index = 0; index <= sides; index++)
                {
                    var angle = index * 2f * Mathf.PI / sides;
                    var out3 = new Vector3(Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
                    var u = Mathf.Lerp(uv.xMin, uv.xMax, index / (float)sides);
                    Add(out3 * from.x + Vector3.up * from.y, out3 * atFrom.x + Vector3.up * atFrom.y, new Vector2(u, uv.yMin));
                    Add(out3 * to.x + Vector3.up * to.y, out3 * atTo.x + Vector3.up * atTo.y, new Vector2(u, uv.yMax));
                }
                Strip(start, sides);
            }
        }

        // A sheet folded round a convex side view (depth, height) and closed at both ends, every edge cut back by `bevel`.
        public void Folded(Vector2[] sideView, float width, float bevel, Rect uv)
        {
            var count = sideView.Length;
            var middle = sideView.Aggregate((sum, point) => sum + point) / count;
            var before = new Vector2[count];
            var after = new Vector2[count];
            var inset = new Vector2[count];
            for (var index = 0; index < count; index++)
            {
                var toLast = (sideView[(index + count - 1) % count] - sideView[index]).normalized;
                var toNext = (sideView[(index + 1) % count] - sideView[index]).normalized;
                before[index] = sideView[index] + toLast * bevel;
                after[index] = sideView[index] + toNext * bevel;
                inset[index] = sideView[index] + (toLast + toNext) * (bevel / Mathf.Abs(toLast.x * toNext.y - toLast.y * toNext.x));
            }
            var side = width / 2f - bevel;
            Vector3 At(float across, Vector2 point) => new Vector3(across, point.y, point.x);
            Vector3 Away(Vector2 point) => At(0f, point - middle);
            for (var index = 0; index < count; index++)
            {
                var next = (index + 1) % count;
                Patch(new[] { At(-side, after[index]), At(-side, before[next]), At(side, before[next]), At(side, after[index]) }, Away((after[index] + before[next]) / 2f), uv);
                Patch(new[] { At(-side, before[index]), At(-side, after[index]), At(side, after[index]), At(side, before[index]) }, Away(sideView[index]), uv);
                foreach (var hand in new[] { -1f, 1f })
                {
                    var toward = Vector3.right * hand;
                    Patch(new[] { At(hand * side, after[index]), At(hand * side, before[next]), At(hand * width / 2f, inset[next]), At(hand * width / 2f, inset[index]) }, toward + Away((after[index] + before[next]) / 2f).normalized, uv);
                    Patch(new[] { At(hand * side, before[index]), At(hand * side, after[index]), At(hand * width / 2f, inset[index]) }, toward + Away(sideView[index]).normalized,
                        new[] { uv.min, uv.center, uv.max });
                }
            }
            foreach (var hand in new[] { -1f, 1f })
                Fan(At(hand * width / 2f, middle), Vector3.right * hand, Array.ConvertAll(inset, point => At(hand * width / 2f, point)), _ => uv.center);
        }

        // An open-ended pipe, the texture running along it.
        public void Tube(Vector3 from, Vector3 to, float radius, int sides, Rect uv)
        {
            var along = (to - from).normalized;
            var up = Vector3.Cross(along, Vector3.Cross(Vector3.up, along)).normalized;
            var across = Vector3.Cross(up, along);
            var start = vertices.Count;
            for (var index = 0; index <= sides; index++)
            {
                var angle = index * 2f * Mathf.PI / sides;
                var normal = across * Mathf.Sin(angle) + up * Mathf.Cos(angle);
                var v = Mathf.Lerp(uv.yMin, uv.yMax, Mathf.Abs(2f * index / sides - 1f));
                Add(from + normal * radius, normal, new Vector2(uv.xMin, v));
                Add(to + normal * radius, normal, new Vector2(uv.xMax, v));
            }
            Strip(start, sides);
        }

        // A pipe closed at both ends.
        public void Rod(Vector3 from, Vector3 to, float radius, int sides, Rect uv)
        {
            Tube(from, to, radius, sides, uv);
            var along = (to - from).normalized;
            foreach (var (end, facing) in new[] { (from, -along), (to, along) })
            {
                var turn = Quaternion.LookRotation(facing);
                Polygon(facing, Enumerable.Range(0, sides).Select(index => end + turn * (Quaternion.Euler(0f, 0f, 360f * index / sides) * Vector3.up) * radius).ToArray(), Enumerable.Repeat(uv.center, sides).ToArray());
            }
        }

        // A pipe through flat points and back to the first. Neighbouring lengths share one mitred edge, so no bend gapes.
        public void Loop(Vector3[] points, float radius, int sides, Rect uv)
        {
            var count = points.Length;
            var flat = Enumerable.Range(0, count).Aggregate(Vector3.zero, (sum, index) => sum + Vector3.Cross(points[index], points[(index + 1) % count])).normalized;
            var ways = Enumerable.Range(0, count).Select(index => (points[(index + 1) % count] - points[index]).normalized).ToArray();
            var joints = Enumerable.Range(0, count).Select(index => (ways[(index + count - 1) % count] + ways[index]).normalized).ToArray();
            for (var part = 0; part < count; part++)
            {
                var start = vertices.Count;
                for (var index = 0; index <= sides; index++)
                {
                    var angle = index * 2f * Mathf.PI / sides;
                    var v = Mathf.Lerp(uv.yMin, uv.yMax, Mathf.Abs(2f * index / sides - 1f));
                    for (var end = 0; end < 2; end++)
                    {
                        var joint = (part + end) % count;
                        var across = Vector3.Cross(flat, joints[joint]);
                        var normal = across * Mathf.Sin(angle) + flat * Mathf.Cos(angle);
                        var mitred = across * (Mathf.Sin(angle) / Vector3.Dot(joints[joint], ways[joint])) + flat * Mathf.Cos(angle);
                        Add(points[joint] + mitred * radius, normal, new Vector2(end == 0 ? uv.xMin : uv.xMax, v));
                    }
                }
                Strip(start, sides);
            }
        }

        // The texture's quarter mark faces back (-Z), so words painted there read upright from in front.
        public void Sphere(Vector3 centre, float radius, int around, int rings, Rect uv)
        {
            for (var ring = 0; ring < rings; ring++)
            {
                var start = vertices.Count;
                for (var index = 0; index <= around; index++)
                    for (var edge = 0; edge < 2; edge++)
                    {
                        var u = index / (float)around;
                        var v = (ring + edge) / (float)rings;
                        var turn = (u - 0.25f) * 2f * Mathf.PI;
                        var lift = (v - 0.5f) * Mathf.PI;
                        var normal = new Vector3(Mathf.Sin(turn) * Mathf.Cos(lift), Mathf.Sin(lift), -Mathf.Cos(turn) * Mathf.Cos(lift));
                        Add(centre + normal * radius, normal, new Vector2(Mathf.Lerp(uv.xMin, uv.xMax, u), Mathf.Lerp(uv.yMin, uv.yMax, v)));
                    }
                Strip(start, around, ring > 0, ring < rings - 1);
            }
        }

        // Pairs of low and high vertices running to the viewer's right; a sphere's pole rings keep one triangle per step.
        void Strip(int start, int steps, bool lower = true, bool upper = true)
        {
            for (var index = 0; index < steps; index++)
            {
                var low = start + index * 2;
                if (upper) triangles.AddRange(new[] { low, low + 1, low + 3 });
                if (lower) triangles.AddRange(new[] { low, low + 3, low + 2 });
            }
        }

        // A flat convex outline, turned so it faces along `normal` whichever way its points run.
        void Polygon(Vector3 normal, Vector3[] points, Vector2[] pointUvs)
        {
            var start = vertices.Count;
            for (var index = 0; index < points.Length; index++) Add(points[index], normal, pointUvs[index]);
            var facing = Vector3.Dot(Vector3.Cross(points[1] - points[0], points[2] - points[0]), normal) > 0f;
            for (var index = 1; index < points.Length - 1; index++)
                triangles.AddRange(facing ? new[] { start, start + index, start + index + 1 } : new[] { start, start + index + 1, start + index });
        }

        void Add(Vector3 position, Vector3 normal, Vector2 uv)
        {
            vertices.Add(Placement.MultiplyPoint3x4(position));
            normals.Add(Placement.MultiplyVector(normal));
            uvs.Add(uv);
        }

        // Refills an existing mesh asset, so everything that points at it keeps its reference.
        public Mesh Save(string path, bool lightmapped)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear(false);
            mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            if (vertices.Count > ushort.MaxValue) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            if (HasPaint && HasMetal)
            {
                mesh.subMeshCount = 2;
                mesh.SetTriangles(triangles.GetRange(0, metalFrom), 0);
                mesh.SetTriangles(triangles.GetRange(metalFrom, triangles.Count - metalFrom), 1);
            }
            else mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (lightmapped) Unwrapping.GenerateSecondaryUVSet(mesh);
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }
    }
}
