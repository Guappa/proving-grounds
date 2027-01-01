using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // The Altspace triangle as flat shapes, read from its own picture so the proportions are the logo's: 1 tall, its middle at zero.
    static class BrandOutline
    {
        const string Picture = "docs/brand/altspace-triangle-white.png";
        const float Edge = 0.5f, Tolerance = 0.8f;
        const int FewestPoints = 100;

        // Triangles, three corners each, and the outlines round them.
        public static (List<Vector2> Triangles, List<Vector2[]> Outlines) Read()
        {
            var loops = Trace(out var size);
            var low = new Vector2(loops.Min(loop => loop.Min(point => point.x)), loops.Min(loop => loop.Min(point => point.y)));
            var high = new Vector2(loops.Max(loop => loop.Max(point => point.x)), loops.Max(loop => loop.Max(point => point.y)));
            if (loops.Count != 2) throw new InvalidOperationException($"{Picture} ({size.x} x {size.y}) holds {loops.Count} shapes, not the triangle's two. Put the original file back.");
            var outlines = loops.Select(loop => CounterClockwise(Simplified(loop).Select(point => (point - (low + high) / 2f) / (high.y - low.y)).ToArray())).ToList();
            return (outlines.SelectMany(Triangulated).ToList(), outlines);
        }

        // Where the picture's opacity crosses half, walked cell by cell with the crossing placed between pixels.
        static List<List<Vector2>> Trace(out Vector2Int size)
        {
            var picture = new Texture2D(2, 2);
            picture.LoadImage(File.ReadAllBytes(Picture));
            int width = picture.width, height = picture.height;
            size = new Vector2Int(width, height);
            var pixels = picture.GetPixels32();
            UnityEngine.Object.DestroyImmediate(picture);
            float At(int x, int y) => x < 0 || y < 0 || x >= width || y >= height ? 0f : pixels[y * width + x].a / 255f;

            var spots = new Dictionary<long, Vector2>();
            var next = new Dictionary<long, long>();
            long Cross(int x, int y, bool upright)
            {
                var key = ((long)(y + 1) * (width + 2) + x + 1) * 2 + (upright ? 1 : 0);
                float here = At(x, y), there = upright ? At(x, y + 1) : At(x + 1, y);
                var along = (Edge - here) / (there - here);
                spots[key] = upright ? new Vector2(x, y + along) : new Vector2(x + along, y);
                return key;
            }
            for (var y = -1; y < height; y++)
                for (var x = -1; x < width; x++)
                {
                    bool a = At(x, y) >= Edge, b = At(x + 1, y) >= Edge, c = At(x + 1, y + 1) >= Edge, d = At(x, y + 1) >= Edge;
                    if (a == b && b == c && c == d) continue;
                    // Going round the cell, the outline leaves where the picture ends and enters where it starts.
                    var ends = new List<long>();
                    var starts = new List<long>();
                    void Side(bool from, bool to, Func<long> cross) { if (from != to) (from ? ends : starts).Add(cross()); }
                    int cellX = x, cellY = y;
                    Side(a, b, () => Cross(cellX, cellY, false));
                    Side(b, c, () => Cross(cellX + 1, cellY, true));
                    Side(c, d, () => Cross(cellX, cellY + 1, false));
                    Side(d, a, () => Cross(cellX, cellY, true));
                    for (var index = 0; index < ends.Count; index++) next[ends[index]] = starts[index];
                }

            var loops = new List<List<Vector2>>();
            while (next.Count > 0)
            {
                var loop = new List<Vector2>();
                for (var key = next.Keys.First(); next.TryGetValue(key, out var following); key = following)
                {
                    loop.Add(spots[key]);
                    next.Remove(key);
                }
                if (loop.Count >= FewestPoints) loops.Add(loop);
            }
            return loops;
        }

        static IEnumerable<Vector2> Simplified(List<Vector2> loop)
        {
            var far = Enumerable.Range(0, loop.Count).OrderByDescending(index => (loop[index] - loop[0]).sqrMagnitude).First();
            return Kept(loop.GetRange(0, far + 1)).Concat(Kept(loop.Skip(far).Append(loop[0]).ToList()));
        }

        // Every point but the last, which starts the next stretch.
        static IEnumerable<Vector2> Kept(List<Vector2> line)
        {
            var direction = (line[line.Count - 1] - line[0]).normalized;
            float Off(Vector2 point) => Mathf.Abs((point.x - line[0].x) * direction.y - (point.y - line[0].y) * direction.x);
            var worst = 0;
            for (var index = 1; index < line.Count - 1; index++) if (Off(line[index]) > Off(line[worst])) worst = index;
            if (worst == 0 || Off(line[worst]) <= Tolerance) return new[] { line[0] };
            return Kept(line.GetRange(0, worst + 1)).Concat(Kept(line.GetRange(worst, line.Count - worst)));
        }

        internal static Vector2[] CounterClockwise(Vector2[] outline)
        {
            var area = 0f;
            for (var index = 0; index < outline.Length; index++) area += Turn(Vector2.zero, outline[index], outline[(index + 1) % outline.Length]);
            return area < 0f ? outline.Reverse().ToArray() : outline;
        }

        static float Turn(Vector2 from, Vector2 over, Vector2 to) => (over.x - from.x) * (to.y - from.y) - (over.y - from.y) * (to.x - from.x);

        // Cuts the roundest free corner each time, so no sliver is made where a wider triangle fits.
        internal static IEnumerable<Vector2> Triangulated(Vector2[] outline)
        {
            var left = outline.ToList();
            while (left.Count > 3)
            {
                var best = -1;
                var bestLength = float.MaxValue;
                for (var index = 0; index < left.Count; index++)
                {
                    Vector2 before = left[(index + left.Count - 1) % left.Count], corner = left[index], after = left[(index + 1) % left.Count];
                    if ((after - before).sqrMagnitude >= bestLength || Turn(before, corner, after) <= 0f) continue;
                    if (left.Any(point => point != before && point != corner && point != after && Turn(before, corner, point) >= 0f && Turn(corner, after, point) >= 0f && Turn(after, before, point) >= 0f)) continue;
                    best = index;
                    bestLength = (after - before).sqrMagnitude;
                }
                if (best < 0) throw new InvalidOperationException($"A brand outline of {outline.Length} points crosses itself, so it can't be filled. Put the original picture or points back.");
                yield return left[(best + left.Count - 1) % left.Count];
                yield return left[best];
                yield return left[(best + 1) % left.Count];
                left.RemoveAt(best);
            }
            foreach (var point in left) yield return point;
        }
    }
}
