using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // How far a point stands outside a gun's own surface, negative inside, near where a hand holds it. Its parts may run into each other: what lies within any of them is inside.
    internal sealed class GunSolid
    {
        const float Cell = 0.002f, Band = 0.01f;
        static readonly Vector3 Half = new Vector3(0.05f, 0.13f, 0.12f), Above = new Vector3(0f, 0.03f, 0.01f);
        readonly Vector3 low;
        readonly Vector3Int size;
        readonly float[] field;
        readonly List<Vector3[]> faces = new List<Vector3[]>();

        internal GunSolid(IEnumerable<Transform> parts, Transform holder, Vector3 middle)
        {
            low = middle + Above - Half;
            size = Vector3Int.CeilToInt(Half * 2f / Cell) + Vector3Int.one;
            field = Enumerable.Repeat(Band, size.x * size.y * size.z).ToArray();
            var slant = new float[field.Length];
            var region = new Bounds(middle + Above, Half * 2f + Vector3.one * Band * 2f);
            foreach (var part in parts)
            {
                var mesh = part.GetComponent<MeshFilter>().sharedMesh;
                var points = mesh.vertices.Select(point => holder.InverseTransformPoint(part.TransformPoint(point))).ToArray();
                var corners = mesh.triangles;
                for (var corner = 0; corner < corners.Length; corner += 3)
                {
                    var face = new[] { points[corners[corner]], points[corners[corner + 1]], points[corners[corner + 2]] };
                    var box = new Bounds(face[0], Vector3.zero);
                    box.Encapsulate(face[1]);
                    box.Encapsulate(face[2]);
                    if (!region.Intersects(box) || Vector3.Cross(face[1] - face[0], face[2] - face[0]).sqrMagnitude < 1e-18f) continue;
                    faces.Add(face);
                    Splat(face, box, slant);
                }
            }
            Close();
        }

        internal float Distance(Vector3 point)
        {
            var at = (point - low) / Cell;
            var cell = Vector3Int.FloorToInt(at);
            if (cell.x < 0 || cell.y < 0 || cell.z < 0 || cell.x >= size.x - 1 || cell.y >= size.y - 1 || cell.z >= size.z - 1) return Band;
            var share = at - cell;
            float Along(int y, int z) => Mathf.Lerp(field[Index(cell.x, cell.y + y, cell.z + z)], field[Index(cell.x + 1, cell.y + y, cell.z + z)], share.x);
            return Mathf.Lerp(Mathf.Lerp(Along(0, 0), Along(1, 0), share.y), Mathf.Lerp(Along(0, 1), Along(1, 1), share.y), share.z);
        }

        // Measured on the faces themselves, for the last word on a fit.
        internal float Exact(Vector3 point)
        {
            var near = Distance(point);
            return near >= Band * 0.9f ? near : Mathf.Sign(near) * faces.Min(face => Vector3.Distance(point, Closest(point, face)));
        }

        int Index(int x, int y, int z) => x + size.x * (y + size.y * z);

        void Splat(Vector3[] face, Bounds box, float[] slant)
        {
            var normal = Vector3.Cross(face[1] - face[0], face[2] - face[0]).normalized;
            var from = Vector3Int.Max(Vector3Int.zero, Vector3Int.FloorToInt((box.min - low - Vector3.one * Band) / Cell));
            var to = Vector3Int.Min(size - Vector3Int.one, Vector3Int.CeilToInt((box.max - low + Vector3.one * Band) / Cell));
            for (var z = from.z; z <= to.z; z++)
                for (var y = from.y; y <= to.y; y++)
                    for (var x = from.x; x <= to.x; x++)
                    {
                        var point = low + new Vector3(x, y, z) * Cell;
                        var away = point - Closest(point, face);
                        var distance = away.magnitude;
                        var index = Index(x, y, z);
                        var known = Mathf.Abs(field[index]);
                        if (distance > known + 1e-6f || distance >= Band) continue;
                        // Faces that share the nearest edge disagree on the side; the one looked at most squarely is right.
                        var square = distance > 1e-6f ? Vector3.Dot(away / distance, normal) : 1f;
                        if (distance > known - 1e-6f && Mathf.Abs(square) <= Mathf.Abs(slant[index])) continue;
                        field[index] = square < 0f ? -distance : distance;
                        slant[index] = square;
                    }
        }

        // Whatever can't be reached from outside without going through a surface is inside.
        void Close()
        {
            var reached = new bool[field.Length];
            var open = new Queue<Vector3Int>();
            open.Enqueue(Vector3Int.zero);
            reached[0] = true;
            var ways = new[] { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, Vector3Int.forward, Vector3Int.back };
            while (open.Count > 0)
            {
                var cell = open.Dequeue();
                foreach (var way in ways)
                {
                    var next = cell + way;
                    if (next.x < 0 || next.y < 0 || next.z < 0 || next.x >= size.x || next.y >= size.y || next.z >= size.z) continue;
                    var index = Index(next.x, next.y, next.z);
                    if (reached[index] || field[index] <= 0f) continue;
                    reached[index] = true;
                    open.Enqueue(next);
                }
            }
            for (var index = 0; index < field.Length; index++) if (!reached[index]) field[index] = -Mathf.Abs(field[index]);
        }

        static Vector3 Closest(Vector3 point, Vector3[] face)
        {
            Vector3 a = face[0], ab = face[1] - a, ac = face[2] - a, ap = point - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;
            var bp = point - face[1];
            float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return face[1];
            var vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
            var cp = point - face[2];
            float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return face[2];
            var vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
            var va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return face[1] + (face[2] - face[1]) * ((d4 - d3) / (d4 - d3 + (d5 - d6)));
            var share = 1f / (va + vb + vc);
            return a + ab * (vb * share) + ac * (vc * share);
        }
    }
}
