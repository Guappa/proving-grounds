using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // The ground's own mesh: a grid cut along every edge of the building, then rings from the grid's rim out to the end of the land.
    static class LandGround
    {
        const float GridMargin = 30f, LargestCell = 4f;
        static readonly float[] RingReach = { 0f, 6f, 13f, 22f, 33f, 47f, 64f, 85f, 110f, 140f, 176f, 218f, 266f, 320f, 385f, 460f, 540f };

        public static LandMesh Near()
        {
            var ground = new LandMesh();
            var taken = SiteMeshes.Footprints();
            var columns = Cuts(Grid.xMin, Grid.xMax, taken.SelectMany(rect => new[] { rect.xMin, rect.xMax }));
            var rows = Cuts(Grid.yMin, Grid.yMax, taken.SelectMany(rect => new[] { rect.yMin, rect.yMax }));
            var numbers = new Dictionary<(int, int), int>();
            for (var x = 0; x < columns.Length - 1; x++)
                for (var z = 0; z < rows.Length - 1; z++)
                {
                    var middle = new Vector2((columns[x] + columns[x + 1]) / 2f, (rows[z] + rows[z + 1]) / 2f);
                    if (taken.Any(rect => rect.Contains(middle))) continue;
                    int a = Point(x, z), b = Point(x, z + 1), c = Point(x + 1, z + 1), d = Point(x + 1, z);
                    ground.Triangle(a, b, c);
                    ground.Triangle(a, c, d);

                    int Point(int column, int row)
                    {
                        if (numbers.TryGetValue((column, row), out var known)) return known;
                        return numbers[(column, row)] = AddTo(ground, columns[column], rows[row]);
                    }
                }
            return ground;
        }

        public static LandMesh Far()
        {
            var ground = new LandMesh();
            var rim = Rim().ToArray();
            var numbers = new Dictionary<(int, int), int>();
            for (var ring = 0; ring < RingReach.Length - 1; ring++)
                for (var step = 0; step < rim.Length; step++)
                {
                    var next = (step + 1) % rim.Length;
                    int a = Point(ring, step), b = Point(ring + 1, step), c = Point(ring + 1, next), d = Point(ring, next);
                    ground.Triangle(a, b, c);
                    ground.Triangle(a, c, d);

                    int Point(int circle, int index)
                    {
                        if (numbers.TryGetValue((circle, index), out var known)) return known;
                        var spot = Spot(circle, index);
                        return numbers[(circle, index)] = AddTo(ground, spot.x, spot.y);
                    }
                }
            return ground;

            Vector2 Spot(int ring, int step) => rim[step] + (rim[step] - LandShape.Plot.center).normalized * RingReach[ring];
        }

        static Rect Grid => Rect.MinMaxRect(LandShape.Plot.xMin - GridMargin, LandShape.Plot.yMin - GridMargin, LandShape.Plot.xMax + GridMargin, LandShape.Plot.yMax + GridMargin);

        static int AddTo(LandMesh ground, float x, float z) => ground.Add(LandShape.OnLand(x, z), LandShape.Normal(x, z));

        // The grid's own outline points, clockwise from above, so ring and grid share every point.
        static IEnumerable<Vector2> Rim()
        {
            var taken = SiteMeshes.Footprints();
            var columns = Cuts(Grid.xMin, Grid.xMax, taken.SelectMany(rect => new[] { rect.xMin, rect.xMax }));
            var rows = Cuts(Grid.yMin, Grid.yMax, taken.SelectMany(rect => new[] { rect.yMin, rect.yMax }));
            foreach (var z in rows.Take(rows.Length - 1)) yield return new Vector2(Grid.xMin, z);
            foreach (var x in columns.Take(columns.Length - 1)) yield return new Vector2(x, Grid.yMax);
            foreach (var z in rows.Skip(1).Reverse()) yield return new Vector2(Grid.xMax, z);
            foreach (var x in columns.Skip(1).Reverse()) yield return new Vector2(x, Grid.yMin);
        }

        // Every edge, and enough cuts between two of them that no cell is wider than the largest.
        static float[] Cuts(float from, float to, IEnumerable<float> edges)
        {
            var fixedCuts = edges.Concat(new[] { from, to }).Distinct().OrderBy(cut => cut).ToArray();
            var cuts = new List<float> { from };
            for (var index = 0; index < fixedCuts.Length - 1; index++)
            {
                var pieces = Mathf.CeilToInt((fixedCuts[index + 1] - fixedCuts[index]) / LargestCell);
                for (var piece = 1; piece <= pieces; piece++) cuts.Add(Mathf.Lerp(fixedCuts[index], fixedCuts[index + 1], piece / (float)pieces));
            }
            return cuts.ToArray();
        }
    }
}
