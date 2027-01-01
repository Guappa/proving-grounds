using System;
using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using UnityEngine;

namespace TestField.Building
{
    // The finished halls' building parts: panel walls, framed openings, trusses, lamps and services.
    public sealed class HallParts
    {
        const float Half = FacilityLayout.PartitionThickness / 2f;
        const float BaseHeight = 1.2f, PanelHeight = 1.025f, LongestPiece = 8f;
        const float FrameWidth = 0.14f, FrameLap = 0.04f;
        const float FittingLength = 2.4f, FittingSpacing = 4f, FittingWidth = 0.32f, FittingDepth = 0.09f;

        public const float DeckStrip = 2f;

        // Signs, steel, lamps and colliders, which these halls share with the plain ones.
        public readonly ShellParts Common = new ShellParts();
        public readonly MeshDraft Trim = new MeshDraft();
        public MeshDraft Metal => Common.Metal;
        public readonly MeshDraft Floor = new MeshDraft();
        // Closes the hairline between a floor's edge and the wall standing on it.
        public readonly MeshDraft Underlay = new MeshDraft();
        // Lines and numbers: under a polished floor's own clear coat, or one with the signs on a matte floor.
        public readonly MeshDraft FloorMarks;
        public readonly MeshDraft Glass = new MeshDraft();
        public readonly List<Bounds> LampRuns = new List<Bounds>();
        // How strong its lamps are against every other hall's.
        public float LampShare = 1f;
        public readonly List<SoftLight> SoftLights = new List<SoftLight>();
        // Floors under the hall's own level, which need light probes of their own.
        public readonly List<(Rect Area, float Height)> LowFloors = new List<(Rect Area, float Height)>();
        // The roof structure hangs down from the ceiling, shallower where the ceiling is low.
        public readonly float Height, EavesHeight, TrussFoot, TrussHead, TrayFoot;
        const float TrussDrop = 0.2f;
        public static float TrussFootIn(float height) => height - TrussDrop - (height > 9f ? 1f : 0.6f);
        readonly float railHeight, ductHeight;
        readonly HallTrim strips = HallTrim.Load();

        public HallParts(float height, bool polishedFloor)
        {
            FloorMarks = polishedFloor ? new MeshDraft() : Common.Signs;
            Height = height;
            TrussHead = height - TrussDrop;
            TrussFoot = TrussFootIn(height);
            EavesHeight = TrussFoot - 0.35f;
            TrayFoot = TrussFoot - 1.05f;
            railHeight = TrussFoot - 0.03f;
            ductHeight = TrussFoot - 0.54f;
        }

        public struct Hole
        {
            public float From, To, Low, High;
            public bool Glazed => Low > 0f;
            public bool Covers(float along, float up) => along > From && along < To && up > Low && up < High;
        }

        // `start` is the wall's foot at the viewer's left; holes are measured from there along it.
        // Each end runs on behind the next wall, so no light slips through the corner; short pieces pack into a lightmap without waste.
        public void Wall(Vector3 start, Vector3 normal, float length, float height, params Hole[] holes)
        {
            var right = ShellParts.RightOf(normal);
            var cuts = holes.SelectMany(hole => new[] { hole.From, hole.To }).Concat(ShellParts.Steps(length, LongestPiece)).ToArray();
            for (var foot = 0f; foot < height - 0.01f; foot += foot > 0f ? PanelHeight : BaseHeight)
            {
                var head = Mathf.Min(height, foot > 0f ? foot + PanelHeight : BaseHeight);
                var strip = foot > 0f ? "wallPanel" : "wallBase";
                foreach (var (low, high) in Between(foot, head, holes.SelectMany(hole => new[] { hole.Low, hole.High })))
                    foreach (var (from, to) in Between(-Half, length + Half, cuts))
                    {
                        if (holes.Any(hole => hole.Covers((from + to) / 2f, (low + high) / 2f))) continue;
                        Trim.Face(start + right * ((from + to) / 2f) + Vector3.up * ((low + high) / 2f), normal, Vector3.up, to - from, high - low,
                            strips.Along(strip, from, to, (low - foot) / (head - foot), (high - foot) / (head - foot)));
                    }
            }
        }

        public void WallSolids(Vector3 start, Vector3 normal, float length, float height, float thickness, params Hole[] holes) =>
            Common.WallSolids(start, normal, length, height, thickness, holes.Where(hole => !hole.Glazed).Select(hole => new ShellParts.Gap { From = hole.From, To = hole.To }).ToArray());

        static IEnumerable<(float from, float to)> Between(float from, float to, IEnumerable<float> cuts)
        {
            var edges = cuts.Where(cut => cut > from + 0.001f && cut < to - 0.001f).Concat(new[] { from, to }).Distinct().OrderBy(edge => edge).ToArray();
            for (var index = 0; index < edges.Length - 1; index++) yield return (edges[index], edges[index + 1]);
        }

        // The slate steel that takes no doorway, between two heights: rows of plates, the lowest with the walls' dark foot when it stands on a floor.
        public void SteelPlates(Vector3 start, Vector3 normal, float from, float to, float low, float high, bool hasFoot, params Hole[] holes) =>
            Plates(start, normal, from, to, low, high, hasFoot, "wallBase", 0.24f, holes);

        // The walls' off-white panels as plain rows, for a surface that takes a doorway.
        public void WhitePanels(Vector3 start, Vector3 normal, float from, float to, float low, float high) => Plates(start, normal, from, to, low, high, false, "wallPanel", 0f);

        void Plates(Vector3 start, Vector3 normal, float from, float to, float low, float high, bool hasFoot, string strip, float cutOff, params Hole[] holes)
        {
            var right = ShellParts.RightOf(normal);
            var along = holes.SelectMany(hole => new[] { hole.From, hole.To }).Concat(ShellParts.Steps(Mathf.Max(to, LongestPiece), LongestPiece)).ToArray();
            var footing = hasFoot ? BaseHeight : 0f;
            var rows = Mathf.Max(1, Mathf.RoundToInt((high - low - footing) / BaseHeight));
            var edges = Enumerable.Range(0, rows + 1).Select(row => Mathf.Lerp(low + footing, high, row / (float)rows)).ToArray();
            if (hasFoot) Row(low, low + BaseHeight, 0f);
            for (var row = 0; row < rows; row++) Row(edges[row], edges[row + 1], cutOff);

            void Row(float foot, float head, float share)
            {
                foreach (var (under, over) in Between(foot, head, holes.SelectMany(hole => new[] { hole.Low, hole.High })))
                    foreach (var (left, end) in Between(from, to, along))
                    {
                        if (holes.Any(hole => hole.Covers((left + end) / 2f, (under + over) / 2f))) continue;
                        Trim.Face(start + right * ((left + end) / 2f) + Vector3.up * ((under + over) / 2f), normal, Vector3.up, end - left, over - under,
                            strips.Along(strip, left, end, Mathf.Lerp(share, 1f, (under - foot) / (head - foot)), Mathf.Lerp(share, 1f, (over - foot) / (head - foot))));
                    }
            }
        }

        // A flat sheet of a strip facing up or down, its joints running along X.
        public void Sheet(Rect area, float height, Vector3 normal, string strip)
        {
            var rows = Mathf.Max(1, Mathf.RoundToInt(area.height / PanelHeight));
            for (var row = 0; row < rows; row++)
            {
                var depth = area.height / rows;
                Plate(new Vector3(area.center.x, height, area.yMin + (row + 0.5f) * depth), normal, Vector3.forward, area.width, depth, strip);
            }
        }

        public void Plate(Vector3 centre, Vector3 normal, Vector3 up, float width, float height, string strip) => Trim.Face(centre, normal, up, width, height, strips.Along(strip, 0f, width));

        // Steel round a hole in a partition, lapping both its faces; a window also gets a sill, mullions and glass.
        public void HoleFrame(Vector3 start, Vector3 normal, Hole hole, float paneWidth, float wallThickness = FacilityLayout.PartitionThickness)
        {
            var right = ShellParts.RightOf(normal);
            var depth = wallThickness + 2f * FrameLap;
            Vector3 At(float along, float up) => start + right * along + Vector3.up * up - normal * (wallThickness / 2f);
            var outside = FrameWidth / 2f - FrameLap;
            var foot = hole.Glazed ? hole.Low - (FrameWidth - FrameLap) : 0f;
            var head = hole.High + FrameWidth - FrameLap;
            Bar(At(hole.From - outside, foot), At(hole.From - outside, head), right, FrameWidth, depth, "steelDark", true);
            Bar(At(hole.To + outside, foot), At(hole.To + outside, head), right, FrameWidth, depth, "steelDark", true);
            Bar(At(hole.From + FrameLap, hole.High + outside), At(hole.To - FrameLap, hole.High + outside), Vector3.up, FrameWidth, depth, "steelDark");
            if (!hole.Glazed) return;
            Bar(At(hole.From + FrameLap, hole.Low - outside), At(hole.To - FrameLap, hole.Low - outside), Vector3.up, FrameWidth, depth, "steelDark");
            var panes = Mathf.RoundToInt((hole.To - hole.From) / paneWidth);
            for (var pane = 1; pane < panes; pane++)
            {
                var along = Mathf.Lerp(hole.From, hole.To, pane / (float)panes);
                Bar(At(along, hole.Low + FrameLap), At(along, hole.High - FrameLap), right, 0.05f, 0.12f, "steelDark");
            }
            Pane(start, normal, hole, wallThickness);
        }

        // One side of a window's glass, in the middle of the wall. Each room holds the side it sees, so that side mirrors that room.
        public void Pane(Vector3 start, Vector3 normal, Hole hole, float wallThickness = FacilityLayout.PartitionThickness)
        {
            const float bite = FrameLap - 0.01f;
            var middle = start + ShellParts.RightOf(normal) * ((hole.From + hole.To) / 2f) + Vector3.up * ((hole.Low + hole.High) / 2f) - normal * (wallThickness / 2f);
            Glass.Face(middle, normal, Vector3.up, hole.To - hole.From - 2f * bite, hole.High - hole.Low - 2f * bite, new Rect(0f, 0f, 1f, 1f));
        }

        // A square bar between two points, `width` measured along `wide` and `depth` across it.
        public void Bar(Vector3 from, Vector3 to, Vector3 wide, float width, float depth, string strip, bool capped = false, Vector3 open = default)
        {
            var axis = (to - from).normalized;
            var length = (to - from).magnitude;
            var deep = Vector3.Cross(axis, wide).normalized;
            var middle = (from + to) / 2f;
            foreach (var (normal, reach, across) in new[] { (wide, width, depth), (-wide, width, depth), (deep, depth, width), (-deep, depth, width) })
                if (open == default || Vector3.Dot(normal, open) < 0.9f)
                    Metal.Face(middle + normal * (reach / 2f), normal, Vector3.Cross(axis, normal), length, across, strips.Along(strip, 0f, length));
            if (!capped) return;
            Metal.Face(from, -axis, deep, width, depth, strips.Along(strip, 0f, width));
            Metal.Face(to, axis, deep, width, depth, strips.Along(strip, 0f, width));
        }

        // Marks are cut out of the coating, so nothing painted lies on top of anything; neighbours share every corner, or the sky shows between them.
        public void CoatedFloor(Rect area, IEnumerable<Rect> lines, IEnumerable<(Rect spot, string region, Vector3 up)> numbers)
        {
            FloorFaces(area, 0f, lines, numbers);
            FloorUnderlay(UnderWalls(area));
            Common.FloorSolid(area);
        }

        // The coating alone, at a height of its own. Nothing is drawn in `gaps`.
        public void FloorFaces(Rect area, float height, IEnumerable<Rect> lines, IEnumerable<(Rect spot, string region, Vector3 up)> numbers, params Rect[] gaps)
        {
            var bare = new List<Rect> { area };
            void Cut(Rect spot) => bare = bare.SelectMany(rect => Without(rect, spot)).ToList();
            var marks = new List<(Rect spot, Rect print, Vector3 up)>();
            var amber = Common.Site.Part("number01", 0.03f, 0.03f, 0.1f, 0.1f);
            foreach (var spot in lines) marks.Add((spot, amber, Vector3.forward));
            foreach (var (spot, region, up) in numbers) marks.Add((spot, Common.Site[region], up));
            foreach (var spot in marks.Select(mark => mark.spot).Concat(gaps)) Cut(spot);
            var corners = bare.Concat(marks.Select(mark => mark.spot)).Concat(gaps).SelectMany(Corners).Distinct().ToArray();
            FloorMarks.Placement = Floor.Placement = Matrix4x4.Translate(Vector3.up * height);
            foreach (var (spot, print, up) in marks) FloorMarks.Fan(Flat(spot.center), Vector3.up, Outline(spot, corners), point => PrintSpot(spot, print, up, point));
            foreach (var rect in bare) Floor.Fan(Flat(rect.center), Vector3.up, Outline(rect, corners), TileSpot);
            FloorMarks.Placement = Floor.Placement = Matrix4x4.identity;
        }

        const float UnderlayDrop = 0.02f, UnderlayReach = 0.1f;

        // A floor's ground and what lies under the foot of the walls round it.
        public static Rect UnderWalls(Rect area) => new Rect(area.xMin - UnderlayReach, area.yMin - UnderlayReach, area.width + 2f * UnderlayReach, area.height + 2f * UnderlayReach);

        public void FloorUnderlay(Rect under, float height = 0f)
        {
            var lift = Vector3.up * (height - UnderlayDrop);
            Underlay.Fan(Flat(under.center) + lift, Vector3.up, Array.ConvertAll(Corners(under), corner => corner + lift), TileSpot);
        }

        static Vector3 Flat(Vector2 spot) => new Vector3(spot.x, 0f, spot.y);

        static Vector2 TileSpot(Vector3 point) => new Vector2(point.x, point.z) / HallTrim.FloorMetres;

        static Vector2 PrintSpot(Rect spot, Rect print, Vector3 up, Vector3 point)
        {
            var from = point - Flat(spot.center);
            var right = Vector3.Cross(up, Vector3.down);
            float width = Vector3.Dot(new Vector3(Mathf.Abs(right.x), 0f, Mathf.Abs(right.z)), Flat(spot.size)), height = Vector3.Dot(new Vector3(Mathf.Abs(up.x), 0f, Mathf.Abs(up.z)), Flat(spot.size));
            return new Vector2(Mathf.LerpUnclamped(print.xMin, print.xMax, Vector3.Dot(from, right) / width + 0.5f), Mathf.LerpUnclamped(print.yMin, print.yMax, Vector3.Dot(from, up) / height + 0.5f));
        }

        // Rounded to a tenth of a millimetre, so corners worked out in different ways land on the very same number.
        static Vector3[] Corners(Rect rect)
        {
            float Snap(float value) => Mathf.Round(value * 10000f) / 10000f;
            float west = Snap(rect.xMin), east = Snap(rect.xMax), south = Snap(rect.yMin), north = Snap(rect.yMax);
            return new[] { new Vector3(west, 0f, south), new Vector3(west, 0f, north), new Vector3(east, 0f, north), new Vector3(east, 0f, south) };
        }

        // The rectangle's corners, and every neighbour's corner that touches its sides, in order round it.
        static Vector3[] Outline(Rect rect, Vector3[] corners)
        {
            var own = Corners(rect);
            return own.SelectMany((from, index) =>
            {
                var to = own[(index + 1) % own.Length];
                var along = to - from;
                return corners.Where(corner => Vector3.Cross(corner - from, along).sqrMagnitude == 0f && Vector3.Dot(corner - from, along) > 0f && Vector3.Dot(to - corner, along) > 0f)
                    .OrderBy(corner => (corner - from).sqrMagnitude).Prepend(from);
            }).ToArray();
        }

        public static IEnumerable<Rect> Without(Rect rect, Rect hole)
        {
            if (!rect.Overlaps(hole))
            {
                yield return rect;
                yield break;
            }
            float west = Mathf.Max(rect.xMin, hole.xMin), east = Mathf.Min(rect.xMax, hole.xMax), south = Mathf.Max(rect.yMin, hole.yMin), north = Mathf.Min(rect.yMax, hole.yMax);
            var pieces = new[]
            {
                Rect.MinMaxRect(rect.xMin, rect.yMin, west, rect.yMax), Rect.MinMaxRect(east, rect.yMin, rect.xMax, rect.yMax),
                Rect.MinMaxRect(west, rect.yMin, east, south), Rect.MinMaxRect(west, north, east, rect.yMax),
            };
            foreach (var piece in pieces)
                if (piece.width > 0.001f && piece.height > 0.001f) yield return piece;
        }

        // Ribbed steel sheets running along Z, with rooflights cut into the strips `lit` names.
        // Every sheet is cut at `lengths`, where the rooflights start and stop.
        public void Deck(Rect area, float[] lit, IEnumerable<Vector2> lengths, bool takesDoorways = true)
        {
            var openings = lengths.ToArray();
            foreach (var (west, east) in Between(area.xMin, area.xMax, Enumerable.Range(-20, 41).Select(strip => strip * DeckStrip)))
            {
                var middle = (west + east) / 2f;
                var isLit = lit.Any(strip => Mathf.Abs(strip - middle) < 0.01f);
                foreach (var (from, to) in Between(area.yMin, area.yMax, openings.SelectMany(opening => new[] { opening.x, opening.y })))
                {
                    var spot = new Vector3(middle, Height, (from + to) / 2f);
                    if (isLit && openings.Any(opening => spot.z > opening.x && spot.z < opening.y)) Rooflight(spot, east - west, to - from);
                    else Trim.Face(spot, Vector3.down, Vector3.left, to - from, east - west, strips.Along("deck", from, to));
                }
            }
            var over = new Vector3(area.center.x, Height + 0.25f, area.center.y);
            var solid = new Vector3(area.width, 0.5f, area.height);
            if (takesDoorways) Common.Solid(ColliderRole.Wall, over, Quaternion.identity, solid);
            else Common.RefusingSolid(ColliderRole.Wall, over, Quaternion.identity, solid);
        }

        // A raised kerb up through the building's roof with glazing bars and glass on top, open to the sky behind.
        void Rooflight(Vector3 centre, float width, float length)
        {
            // The kerb laps the deck round the hole, so no sun slips between them.
            const float wall = 0.12f, lap = 0.06f, below = 0.1f, above = FacilityLayout.BuildingHeight - FacilityLayout.HallHeight + 0.1f, bar = 0.06f, paneLength = 1.25f;
            var middle = centre + Vector3.up * ((above - below) / 2f);
            var glazing = centre + Vector3.up * (above - bar);
            float outerWidth = width + 2f * lap, outerLength = length + 2f * lap, clearWidth = outerWidth - 2f * wall, clearLength = outerLength - 2f * wall;
            foreach (var side in new[] { -1f, 1f })
            {
                var edge = middle + Vector3.right * (side * (outerWidth - wall) / 2f);
                Bar(edge + Vector3.back * (outerLength / 2f), edge + Vector3.forward * (outerLength / 2f), Vector3.right, wall, above + below, "steelLight", true);
                var end = middle + Vector3.forward * (side * (outerLength - wall) / 2f);
                Bar(end + Vector3.left * (clearWidth / 2f), end + Vector3.right * (clearWidth / 2f), Vector3.forward, wall, above + below, "steelLight");
            }
            var panes = Mathf.RoundToInt(length / paneLength);
            for (var pane = 1; pane < panes; pane++)
            {
                var spot = glazing + Vector3.forward * (clearLength * (pane / (float)panes - 0.5f));
                Bar(spot + Vector3.left * (clearWidth / 2f), spot + Vector3.right * (clearWidth / 2f), Vector3.forward, bar, bar, "steelDark");
            }
            Bar(glazing + Vector3.back * (clearLength / 2f), glazing + Vector3.forward * (clearLength / 2f), Vector3.right, bar, bar * 0.8f, "steelDark");
            foreach (var side in new[] { Vector3.down, Vector3.up })
                Glass.Face(glazing + Vector3.up * (bar / 2f + 0.01f), side, Vector3.forward, clearWidth, clearLength, new Rect(0f, 0f, 1f, 1f));
        }

        // An open truss from wall to wall; `left` and `right` are floor spots under its ends.
        public void Truss(Vector3 left, Vector3 right, int panels)
        {
            const float chord = 0.18f, post = 0.09f, brace = 0.07f;
            var across = Vector3.Cross(Vector3.up, (right - left).normalized);
            Vector3 low = Vector3.up * (TrussFoot + chord / 2f), high = Vector3.up * (TrussHead - chord / 2f);
            Bar(left + low, right + low, across, chord, chord, "steelDark");
            Bar(left + high, right + high, across, chord, chord, "steelDark");
            for (var panel = 0; panel < panels; panel++)
            {
                Vector3 from = Vector3.Lerp(left, right, panel / (float)panels), to = Vector3.Lerp(left, right, (panel + 1f) / panels);
                if (panel > 0) Bar(from + low, from + high, across, post, post, "steelDark");
                var rising = panel < panels / 2;
                Bar(from + (rising ? high : low), to + (rising ? low : high), across, brace, brace, "steelDark");
            }
        }

        // An H-section standing against a wall.
        public void Column(Vector3 foot, Vector3 normal)
        {
            const float width = 0.3f, depth = 0.28f, plate = 0.03f;
            var side = ShellParts.RightOf(normal);
            var up = Vector3.up * EavesHeight;
            Bar(foot + normal * (plate / 2f), foot + normal * (plate / 2f) + up, side, width, plate, "steelDark");
            Bar(foot + normal * (depth - plate / 2f), foot + normal * (depth - plate / 2f) + up, side, width, plate, "steelDark");
            Bar(foot + normal * (depth / 2f), foot + normal * (depth / 2f) + up, side, plate, depth - 2f * plate, "steelDark");
            Common.Solid(ColliderRole.Wall, foot + normal * (depth / 2f) + up / 2f, Quaternion.LookRotation(normal), new Vector3(width, EavesHeight, depth));
        }

        public void EavesBeam(Vector3 from, Vector3 to, Vector3 normal)
        {
            const float depth = 0.2f;
            var height = TrussFoot - EavesHeight;
            var middle = normal * (depth / 2f) + Vector3.up * (EavesHeight + height / 2f);
            Bar(from + middle, to + middle, Vector3.up, height, depth, "steelDark");
        }

        // A lamp every few metres on a rail along Z, each hung on two rods from the purlin above it; dark, so the hanging shows against the pale deck.
        public void LampRow(float x, float south, float north, float[] trusses)
        {
            const float rail = 0.06f, railWidth = 0.1f, rod = 0.035f, rodSpot = 0.7f, intoPurlin = 0.02f, trussReach = 0.12f;
            Bar(new Vector3(x, railHeight, south), new Vector3(x, railHeight, north), Vector3.right, railWidth, rail, "steelDark");
            var count = Mathf.FloorToInt((north - south) / FittingSpacing);
            var first = (south + north - (count - 1) * FittingSpacing) / 2f;
            for (var index = 0; index < count; index++)
            {
                var top = new Vector3(x, railHeight - rail / 2f, first + index * FittingSpacing);
                foreach (var side in new[] { -1f, 1f })
                {
                    var spot = top.z + side * rodSpot;
                    if (trusses.Any(truss => Mathf.Abs(truss - spot) < trussReach)) throw new InvalidOperationException($"A lamp rod at x {x}, z {spot} runs through a truss; move the lamps or change FittingSpacing.");
                    Bar(new Vector3(x, railHeight + rail / 2f, spot), new Vector3(x, TrussHead + intoPurlin, spot), Vector3.right, rod, rod, "steelDark");
                }
                Fitting(top);
            }
        }

        // A closed steel housing with a narrower light panel standing just proud of its underside.
        void Fitting(Vector3 top)
        {
            const float rim = 0.05f, proud = 0.02f;
            var middle = top + Vector3.down * (FittingDepth / 2f);
            var half = Vector3.forward * (FittingLength / 2f);
            Bar(middle - half, middle + half, Vector3.right, FittingWidth, FittingDepth, "steelDark", true);
            float width = FittingWidth - 2f * rim, length = FittingLength - 2f * rim;
            var panel = top + Vector3.down * (FittingDepth + proud / 2f);
            var whole = new Rect(0f, 0f, 1f, 1f);
            Common.Lamps.Face(panel + Vector3.down * (proud / 2f), Vector3.down, Vector3.forward, width, length, whole);
            foreach (var side in new[] { -1f, 1f })
            {
                Common.Lamps.Face(panel + Vector3.right * (side * width / 2f), Vector3.right * side, Vector3.up, length, proud, whole);
                Common.Lamps.Face(panel + Vector3.forward * (side * length / 2f), Vector3.forward * side, Vector3.up, width, proud, whole);
            }
            LampRuns.Add(new Bounds(panel + Vector3.down * (proud / 2f + 0.02f), new Vector3(width, 0f, length)));
        }

        // A round air duct along Z, hung from the trusses at `hangers`, with an outlet under it between them.
        public void Duct(float x, float south, float north, float[] hangers)
        {
            const float radius = 0.32f, outletDrop = 0.08f;
            Metal.Tube(new Vector3(x, ductHeight, south), new Vector3(x, ductHeight, north), radius, 14, strips.Along("duct", south, north));
            foreach (var hanger in hangers)
            {
                foreach (var side in new[] { -1f, 1f })
                    Bar(new Vector3(x + side * radius * 0.7f, ductHeight + radius * 0.6f, hanger), new Vector3(x + side * radius * 0.7f, TrussFoot, hanger), Vector3.right, 0.02f, 0.04f, "steelDark");
                var outlet = hanger + 4f;
                if (outlet > north - 1f) continue;
                Bar(new Vector3(x, ductHeight - radius, outlet - 0.45f), new Vector3(x, ductHeight - radius, outlet + 0.45f), Vector3.right, 0.3f, 2f * outletDrop, "grille", true);
            }
        }

        // An open tray along Z on brackets from the wall at `wall`.
        public void CableTray(float wall, float side, float south, float north)
        {
            const float gap = 0.35f, width = 0.4f, depth = 0.1f, bracket = 0.05f, bracketSpacing = 4f;
            var x = wall + side * (gap + width / 2f);
            Bar(new Vector3(x, TrayFoot + depth / 2f, south), new Vector3(x, TrayFoot + depth / 2f, north), Vector3.right, width, depth, "tray");
            for (var z = south + bracketSpacing / 2f; z < north; z += bracketSpacing)
                Bar(new Vector3(wall, TrayFoot - bracket / 2f, z), new Vector3(wall + side * (gap + width), TrayFoot - bracket / 2f, z), Vector3.forward, bracket, bracket, "steelDark", true);
        }

        // A two-door cabinet on the floor with its cables running up to a tray.
        public void Cabinet(Vector3 foot, Vector3 normal, float conduitHead)
        {
            const float width = 1.2f, height = 2f, depth = 0.36f, plinth = 0.1f, door = 0.55f, proud = 0.015f;
            var side = ShellParts.RightOf(normal);
            var middle = foot + normal * (depth / 2f);
            Bar(middle, middle + Vector3.up * plinth, side, width - 0.04f, depth - 0.04f, "steelDark");
            Bar(middle + Vector3.up * plinth, middle + Vector3.up * height, side, width, depth, "steelLight", true);
            foreach (var hand in new[] { -1f, 1f })
            {
                var leaf = foot + normal * (depth + proud / 2f) + side * (hand * (door / 2f + 0.01f));
                Bar(leaf + Vector3.up * (plinth + 0.06f), leaf + Vector3.up * (height - 0.06f), side, door, proud, "steelLight", true);
                var handle = foot + normal * (depth + proud + 0.015f) + side * (hand * 0.06f);
                Bar(handle + Vector3.up * 0.98f, handle + Vector3.up * 1.16f, side, 0.025f, 0.03f, "steelDark", true);
                var conduit = foot + normal * 0.06f + side * (hand * 0.2f);
                Bar(conduit + Vector3.up * height, conduit + Vector3.up * conduitHead, side, 0.05f, 0.05f, "steelLight", true);
            }
            Common.Solid(ColliderRole.Prop, middle + Vector3.up * (height / 2f), Quaternion.LookRotation(normal), new Vector3(width, height, depth));
        }

        public void Bollard(Vector3 foot)
        {
            const float radius = 0.08f, height = 1f;
            Trim.UprightCylinder(foot, radius, height, 12, strips.Along("amber", 0f, 0.5f));
            Common.Solid(ColliderRole.Prop, foot + Vector3.up * (height / 2f), Quaternion.identity, new Vector3(2f * radius, height, 2f * radius));
        }
    }
}
