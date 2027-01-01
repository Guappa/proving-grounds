using System;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // Guappa's emblem, the block G in a hexagon, point for point as in its own drawing: 200 across there, its middle at 100, 100, Y down.
    static class GuappaEmblem
    {
        const float DrawnSide = 200f;
        static readonly Vector2[] Drawn =
        {
            new Vector2(100f, 10f), new Vector2(178f, 55f), new Vector2(178f, 78f), new Vector2(151f, 78f), new Vector2(151f, 70.6f), new Vector2(100f, 41.2f), new Vector2(49f, 70.6f), new Vector2(49f, 129.4f),
            new Vector2(100f, 158.8f), new Vector2(151f, 129.4f), new Vector2(151f, 121f), new Vector2(100f, 121f), new Vector2(100f, 95f), new Vector2(178f, 95f), new Vector2(178f, 145f), new Vector2(100f, 190f),
            new Vector2(22f, 145f), new Vector2(22f, 55f),
        };

        // Flat, `side` being the drawing's whole square, read from -Z.
        public static void Draw(MeshDraft draft, Vector3 middle, float side, Rect paint)
        {
            var outline = BrandOutline.CounterClockwise(Array.ConvertAll(Drawn, point => new Vector2(point.x / DrawnSide - 0.5f, 0.5f - point.y / DrawnSide) * side));
            var corners = BrandOutline.Triangulated(outline).ToArray();
            for (var corner = 0; corner < corners.Length; corner += 3)
                draft.Patch(new[] { At(corner), At(corner + 1), At(corner + 2) }, Vector3.back, new[] { paint.center, paint.center, paint.center });

            Vector3 At(int corner) => middle + (Vector3)corners[corner];
        }
    }
}
