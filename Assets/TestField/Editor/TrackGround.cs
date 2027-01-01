using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // The vehicle yard's flat ground: the forecourt, the loop with round bends, its link roads, the pad and the grass between.
    static class TrackGround
    {
        const float Cell = 4f, Forecourt = 12f, Lane = 8f, LaneMiddle = Lane / 2f;
        // The bends' middle line; the tightest that leaves the rough patch on a straight.
        const float BendRadius = 12f, Corner = BendRadius + LaneMiddle, Fillet = 4f, LinkFillet = 2f;
        const int DashesPerBend = 5, StepsPerDash = 3, FilletSteps = 8;

        static readonly Rect Loop = new Rect(0f, 16f, 88f, 52f);
        // Asphalt from the loop to the pool's deck.
        static readonly Rect DeckSide = new Rect(-4f, Forecourt, 4f, 24f);
        static readonly Rect Pad = new Rect(32f, 32f, 24f, 20f);
        static readonly Rect PadLink = new Rect(40f, 24f, 8f, 8f);
        static readonly Rect[] Links = { new Rect(16f, Forecourt, 8f, 4f), new Rect(64f, Forecourt, 8f, 4f) };

        public static void Pave(ShellParts parts, Rect yard, Rect rough)
        {
            var taken = new List<Rect> { rough };
            var seams = new HashSet<Vector2>();
            foreach (var corner in Corners(Loop)) taken.Add(Bend(parts, corner, Inward(Loop, corner)));
            foreach (var corner in Corners(Pad))
            {
                var centre = corner + Inward(Pad, corner) * Fillet;
                taken.Add(Rounded(parts, centre, corner, "asphalt", "grass"));
            }
            foreach (var corner in Corners(PadLink)) taken.Add(Rounded(parts, corner + new Vector2(-1f, 1f) * Inward(PadLink, corner) * Fillet, corner, "grass", "asphalt"));
            foreach (var corner in Links.SelectMany(Corners))
            {
                var link = Links.First(road => Corners(road).Contains(corner));
                var outward = new Vector2(-1f, 1f) * Inward(link, corner) * LinkFillet;
                taken.Add(Rounded(parts, corner + outward, corner, "grass", "asphalt", IsBendEnd(corner) ? TipBesideLink(corner) : (Vector2?)null));
                var rest = Between(corner + new Vector2(outward.x, 0f), corner + new Vector2(2f * outward.x, outward.y));
                taken.Add(rest);
                Tile(parts, rest, "grass", seams);
                seams.UnionWith(Corners(rest));
                seams.UnionWith(new[] { corner, corner + new Vector2(0f, outward.y) });
            }

            for (var x = yard.xMin; x < yard.xMax; x += Cell)
                for (var z = yard.yMin; z < yard.yMax; z += Cell)
                {
                    var cell = new Rect(x, z, Cell, Cell);
                    if (taken.Any(cell.Overlaps)) continue;
                    if (DashUp(cell.center) is Vector3 up) parts.Signs.Face(Flat(cell.center), Vector3.up, up, Cell, Cell, parts.Site["asphaltDash"]);
                    else Tile(parts, cell, IsPaved(cell.center) ? "asphalt" : "grass", seams);
                }
        }

        static bool IsPaved(Vector2 spot) =>
            spot.y < Forecourt || DeckSide.Contains(spot) || Pad.Contains(spot) || PadLink.Contains(spot) || Links.Any(link => link.Contains(spot)) || OnLoop(spot);

        static bool OnLoop(Vector2 spot) => Loop.Contains(spot) && !Inset(Loop, Lane).Contains(spot);

        static Rect Inset(Rect rect, float by) => new Rect(rect.x + by, rect.y + by, rect.width - 2f * by, rect.height - 2f * by);

        // A dash lies along a cell's bottom edge, half on each side of the lane's middle line; this is the way its top faces.
        static Vector3? DashUp(Vector2 spot)
        {
            if (!OnLoop(spot)) return null;
            var middle = Inset(Loop, LaneMiddle);
            var straight = Inset(Loop, Corner);
            if (spot.x > straight.xMin && spot.x < straight.xMax)
                return spot.y < (spot.y < Loop.center.y ? middle.yMin : middle.yMax) ? Vector3.back : Vector3.forward;
            return spot.x < (spot.x < Loop.center.x ? middle.xMin : middle.xMax) ? Vector3.left : Vector3.right;
        }

        // A quarter turn in the square at one of the loop's corners, with the grass outside and inside it.
        static Rect Bend(ShellParts parts, Vector2 corner, Vector2 inward)
        {
            const int steps = DashesPerBend * StepsPerDash;
            var centre = corner + inward * Corner;
            Vector2[] outer = Arc(centre, corner, Corner, steps), middle = Arc(centre, corner, BendRadius, steps), inner = Arc(centre, corner, BendRadius - LaneMiddle, steps);
            var dash = parts.Site["asphaltDash"];
            for (var step = 0; step < steps; step++)
            {
                var from = Mathf.Lerp(dash.xMin, dash.xMax, step % StepsPerDash / (float)StepsPerDash);
                var to = Mathf.Lerp(dash.xMin, dash.xMax, (step % StepsPerDash + 1f) / StepsPerDash);
                var corners = new[] { new Vector2(from, dash.yMin), new Vector2(from, dash.yMax), new Vector2(to, dash.yMax), new Vector2(to, dash.yMin) };
                foreach (var edge in new[] { outer, inner })
                    parts.Signs.Patch(new[] { Flat(middle[step]), Flat(edge[step]), Flat(edge[step + 1]), Flat(middle[step + 1]) }, Vector3.up, corners);
            }
            FillOutside(parts, outer, corner);
            Fill(parts, inner, Edge(inner.First(), centre, inner.Last()), "grass");
            return Between(corner, centre);
        }

        // Left to run out where two roads meet, the grass would end in a line a few centimetres wide.
        static void FillOutside(ShellParts parts, Vector2[] arc, Vector2 corner)
        {
            const int cutBesideDeck = 2;
            var end = arc.Length - 1;
            IEnumerable<Vector2> grass = arc, edge = Edge(arc[0], corner, arc[end]);
            if (IsBendEnd(arc[end]))
            {
                var tip = TipBesideLink(arc[end]);
                grass = grass.Take(end).Append(tip);
                edge = edge.Where(spot => spot != arc[end]).Append(tip);
                Flatten(parts, "asphalt", arc[end - 1], arc[end], tip);
            }
            if (DeckSide.xMax == corner.x && DeckSide.yMax > arc[0].y && DeckSide.yMin < arc[0].y)
            {
                var tip = new Vector2(corner.x, arc[cutBesideDeck].y + arc[cutBesideDeck].x - corner.x);
                grass = grass.Skip(cutBesideDeck).Prepend(tip);
                edge = edge.Skip(1).Prepend(tip);
                for (var step = 0; step < cutBesideDeck; step++) Flatten(parts, "asphalt", tip, arc[step], arc[step + 1]);
            }
            Fill(parts, grass.ToArray(), edge.ToArray(), "grass");
        }

        // A link road's corner that is also where a bend begins.
        static bool IsBendEnd(Vector2 spot) => spot.y == Loop.yMin && (spot.x == Loop.xMin + Corner || spot.x == Loop.xMax - Corner);

        // On the line between the bend's grass and the link's, where one runs on into the other.
        static Vector2 TipBesideLink(Vector2 bendEnd)
        {
            var towardBend = bendEnd.x < Loop.center.x ? -1f : 1f;
            const float turn = Mathf.PI / 2f / (DashesPerBend * StepsPerDash);
            var above = bendEnd + new Vector2(towardBend * Mathf.Sin(turn), 1f - Mathf.Cos(turn)) * Corner;
            var below = Arc(bendEnd + new Vector2(towardBend, -1f) * LinkFillet, bendEnd, LinkFillet, FilletSteps)[FilletSteps - 2];
            return new Vector2(Mathf.Lerp(above.x, below.x, (above.y - bendEnd.y) / (above.y - below.y)), bendEnd.y);
        }

        // One square with a quarter disc round `centre` in one ground and the corner beyond it in another.
        static Rect Rounded(ShellParts parts, Vector2 centre, Vector2 corner, string disc, string beyond, Vector2? tip = null)
        {
            var arc = Arc(centre, corner, Mathf.Abs(corner.x - centre.x), FilletSteps);
            for (var step = 0; step < FilletSteps; step++)
            {
                Flatten(parts, disc, centre, arc[step], arc[step + 1]);
                if (tip is Vector2 grown && step >= FilletSteps - 2) Flatten(parts, disc, grown, arc[step], arc[step + 1]);
                else Flatten(parts, beyond, corner, arc[step], arc[step + 1]);
            }
            if (tip is Vector2 end) Flatten(parts, beyond, corner, arc[FilletSteps - 2], end);
            return Between(centre, corner);
        }

        static Vector2[] Arc(Vector2 centre, Vector2 corner, float radius, int steps)
        {
            var side = new Vector2(Mathf.Sign(corner.x - centre.x), Mathf.Sign(corner.y - centre.y));
            return Enumerable.Range(0, steps + 1).Select(step =>
            {
                if (step == 0) return centre + new Vector2(side.x * radius, 0f);
                if (step == steps) return centre + new Vector2(0f, side.y * radius);
                var angle = step * Mathf.PI / 2f / steps;
                return centre + new Vector2(side.x * Mathf.Cos(angle), side.y * Mathf.Sin(angle)) * radius;
            }).ToArray();
        }

        // Points one cell apart, so the ground beside shares them.
        static Vector2[] Edge(Vector2 from, Vector2 corner, Vector2 to)
        {
            var count = Mathf.RoundToInt((corner - from).magnitude / Cell);
            return Enumerable.Range(0, count).Select(index => Vector2.Lerp(from, corner, index / (float)count))
                .Concat(Enumerable.Range(0, count + 1).Select(index => Vector2.Lerp(corner, to, index / (float)count))).ToArray();
        }

        // Triangles between two lines that start and end together.
        static void Fill(ShellParts parts, Vector2[] arc, Vector2[] edge, string region)
        {
            int onArc = 0, onEdge = 0;
            while (onArc < arc.Length - 1 || onEdge < edge.Length - 1)
            {
                var alongArc = onEdge == edge.Length - 1 || (onArc < arc.Length - 1 && (onArc + 1f) / (arc.Length - 1) <= (onEdge + 1f) / (edge.Length - 1));
                var next = alongArc ? arc[onArc + 1] : edge[onEdge + 1];
                Flatten(parts, region, arc[onArc], edge[onEdge], next);
                if (alongArc) onArc++;
                else onEdge++;
            }
        }

        static void Tile(ShellParts parts, Rect tile, string region, HashSet<Vector2> seams)
        {
            var outline = Corners(tile).Zip(Corners(tile).Skip(1).Append(Corners(tile)[0]), (from, to) =>
                new[] { from }.Concat(seams.Where(seam => IsBetween(from, seam, to)).OrderBy(seam => (seam - from).sqrMagnitude))).SelectMany(points => points).ToArray();
            if (outline.Length == 4)
            {
                parts.Signs.Face(Flat(tile.center), Vector3.up, Mathf.RoundToInt((tile.x + tile.y) / Cell) % 2 == 0 ? Vector3.forward : Vector3.right, tile.width, tile.height, Part(parts.Site[region], tile.size));
                return;
            }
            for (var index = 0; index < outline.Length; index++) Flatten(parts, region, tile.center, outline[index], outline[(index + 1) % outline.Length]);
        }

        static bool IsBetween(Vector2 from, Vector2 spot, Vector2 to) =>
            spot != from && spot != to && Mathf.Approximately((spot - from).magnitude + (to - spot).magnitude, (to - from).magnitude);

        static Rect Part(Rect region, Vector2 size) => new Rect(region.x, region.y, region.width * size.x / Cell, region.height * size.y / Cell);

        // The picture keeps its real size wherever the triangle fits inside one cell of it.
        static void Flatten(ShellParts parts, string region, Vector2 a, Vector2 b, Vector2 c)
        {
            if (Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) < 0.0001f) return;
            var points = new[] { a, b, c };
            var low = Vector2.Min(a, Vector2.Min(b, c));
            var size = Vector2.Max(a, Vector2.Max(b, c)) - low;
            var span = Mathf.Max(Cell, size.x, size.y);
            var uv = parts.Site[region];
            parts.Signs.Patch(points.Select(Flat).ToArray(), Vector3.up, points.Select(point => uv.min + (point - low) / span * uv.size).ToArray());
        }

        static Vector2[] Corners(Rect rect) => new[] { rect.min, new Vector2(rect.xMin, rect.yMax), rect.max, new Vector2(rect.xMax, rect.yMin) };

        static Vector2 Inward(Rect rect, Vector2 corner) => new Vector2(corner.x < rect.center.x ? 1f : -1f, corner.y < rect.center.y ? 1f : -1f);

        static Rect Between(Vector2 a, Vector2 b) => Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));

        static Vector3 Flat(Vector2 spot) => new Vector3(spot.x, 0f, spot.y);
    }
}
