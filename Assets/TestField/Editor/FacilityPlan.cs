using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // The building seen from above: the ground it covers, its outer walls, and the ground round it nobody walks on.
    public static class FacilityPlan
    {
        // Every hall with a metre round it for the outer wall; they overlap where halls stand side by side.
        public static readonly Rect[] Halls =
        {
            Rect.MinMaxRect(FacilityLayout.BuildingWest, FacilityLayout.BuildingSouth, FacilityLayout.BuildingEast, FacilityLayout.BuildingNorth),
            Rect.MinMaxRect(FacilityLayout.BuildingEast, FacilityLayout.WingSouth, FacilityLayout.WingEast, FacilityLayout.WingNorth),
            // The arrival hall's south end, the gallery and rooms 14, 12 and 11.
            Rect.MinMaxRect(-13f, -36f, 13f, -14f),
            Rect.MinMaxRect(-61f, -23f, -11f, -13f),
            Rect.MinMaxRect(-61f, -15f, -37f, 9f),
            Rect.MinMaxRect(-61f, -41f, -35f, -21f),
            Rect.MinMaxRect(-37f, -47f, -11f, -21f),
            // The meeting hall reaches up to the wing, so no blind slot is left between them.
            Rect.MinMaxRect(11f, -34f, 45f, FacilityLayout.WingSouth),
            // The puzzle room.
            Rect.MinMaxRect(-12f, -84.2f, 12f, -34f),
        };

        public struct Side { public Vector3 Start, Normal; public float Length; }

        // The same ground with no piece lying on another.
        public static Rect[] Disjoint(IEnumerable<Rect> areas) =>
            areas.Aggregate(Enumerable.Empty<Rect>(), (placed, area) =>
            {
                var before = placed.ToArray();
                return before.Concat(before.Aggregate(new[] { area }, (left, taken) => left.SelectMany(rect => HallParts.Without(rect, taken)).ToArray()));
            }).ToArray();

        // Each straight stretch of outer wall, `Start` being its foot at the left of someone looking at it from outside.
        public static IEnumerable<Side> Sides(Rect[] areas)
        {
            float[] columns = Edges(areas.SelectMany(rect => new[] { rect.xMin, rect.xMax })), rows = Edges(areas.SelectMany(rect => new[] { rect.yMin, rect.yMax }));
            bool Covered(int column, int row) =>
                column >= 0 && row >= 0 && column < columns.Length - 1 && row < rows.Length - 1 && Covers(areas, columns, rows, column, row);

            for (var row = 0; row < rows.Length; row++)
                foreach (var north in new[] { true, false })
                    foreach (var (from, to) in Runs(columns, column => Covered(column, north ? row - 1 : row) && !Covered(column, north ? row : row - 1)))
                        yield return new Side { Start = new Vector3(north ? to : from, 0f, rows[row]), Normal = north ? Vector3.forward : Vector3.back, Length = to - from };
            for (var column = 0; column < columns.Length; column++)
                foreach (var east in new[] { true, false })
                    foreach (var (from, to) in Runs(rows, row => Covered(east ? column - 1 : column, row) && !Covered(east ? column : column - 1, row)))
                        yield return new Side { Start = new Vector3(columns[column], 0f, east ? from : to), Normal = east ? Vector3.right : Vector3.left, Length = to - from };
        }

        // What is left of `whole` round the areas, in as few rectangles as joining neighbours gives.
        public static List<Rect> Around(Rect whole, Rect[] areas)
        {
            float[] columns = Edges(areas.SelectMany(rect => new[] { rect.xMin, rect.xMax }).Concat(new[] { whole.xMin, whole.xMax })), rows = Edges(areas.SelectMany(rect => new[] { rect.yMin, rect.yMax }).Concat(new[] { whole.yMin, whole.yMax }));
            var free = new List<Rect>();
            for (var row = 0; row < rows.Length - 1; row++)
                foreach (var (from, to) in Runs(columns, column => column < columns.Length - 1 && !Covers(areas, columns, rows, column, row)))
                {
                    var south = rows[row];
                    var below = free.FindIndex(rect => rect.xMin == from && rect.xMax == to && Mathf.Approximately(rect.yMax, south));
                    if (below >= 0) free[below] = Rect.MinMaxRect(from, free[below].yMin, to, rows[row + 1]);
                    else free.Add(Rect.MinMaxRect(from, south, to, rows[row + 1]));
                }
            return free;
        }

        static bool Covers(Rect[] areas, float[] columns, float[] rows, int column, int row)
        {
            var middle = new Vector2((columns[column] + columns[column + 1]) / 2f, (rows[row] + rows[row + 1]) / 2f);
            return areas.Any(rect => rect.Contains(middle));
        }

        static float[] Edges(IEnumerable<float> spots) => spots.Distinct().OrderBy(spot => spot).ToArray();

        static IEnumerable<(float from, float to)> Runs(float[] edges, System.Func<int, bool> belongs)
        {
            for (var index = 0; index < edges.Length - 1; index++)
            {
                if (!belongs(index)) continue;
                var first = index;
                while (index + 1 < edges.Length - 1 && belongs(index + 1)) index++;
                yield return (edges[first], edges[index + 1]);
            }
        }
    }
}
