using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // The arrival hall and the test halls beside it.
    public static class HallShells
    {
        const float Partition = FacilityLayout.PartitionThickness;
        const float WindowFoot = 1f, WindowHead = 3.4f, PaneWidth = 1.15f;
        const float LineWidth = 0.1f, NumberSize = 1.4f;
        const float RooflightInset = 1.5f;
        static readonly float[] RooflightStrips = { -5f, 5f };
        static readonly float[] ArrivalTrusses = Enumerable.Range(0, 13).Select(index => -31f + 8f * index).ToArray();

        internal static HallParts.Hole Doorway(float middle, float width) => new HallParts.Hole { From = middle - width / 2f, To = middle + width / 2f, High = FacilityLayout.OpeningHeight };

        static HallParts.Hole Window(float from, float to) => new HallParts.Hole { From = from, To = to, Low = WindowFoot, High = WindowHead };

        public static HallParts Arrival()
        {
            const float west = FacilityLayout.HallWest, east = FacilityLayout.HallEast, south = FacilityLayout.HallSouth, north = FacilityLayout.HallNorth, height = FacilityLayout.HallHeight;
            var parts = new HallParts(height, true);
            var areas = FacilityLayout.Load().Where(area => !area.InGallery).ToArray();
            var ways = areas.Append(FacilityLayout.Gallery()).ToArray();
            // Seen from inside, the west wall runs from south on the left to north, the east wall the other way.
            HallWall(parts, new Vector3(west, 0f, south), Vector3.right, north - south, height, Holes(ways, "west", along => along - south));
            HallWall(parts, new Vector3(east, 0f, north), Vector3.left, north - south, height, Holes(ways, "east", along => north - along));
            HallWall(parts, new Vector3(west, 0f, north), Vector3.back, east - west, height, Holes(ways, "north", along => along - west));
            HallWall(parts, new Vector3(east, 0f, south), Vector3.forward, east - west, height, Holes(ways, "south", along => east - along));

            // The coating runs on under the partitions to where each area's own floor starts.
            parts.CoatedFloor(Rect.MinMaxRect(west - Partition, south - Partition, east + Partition, north + Partition),
                new[] { -2f, 2f }.Select(x => new Rect(x - LineWidth / 2f, south, LineWidth, north - south)),
                areas.Select(area => FloorNumber(area)));

            Roof(parts, Rect.MinMaxRect(west, south, east, north), ArrivalTrusses, new[] { -10f, -3f, 3f, 10f }, new[] { -7f, 0f, 7f }, RooflightStrips);
            foreach (var spot in new[] { -31f, -23f, -7f, 1f, 17f, 33f, 49f, 65f })
            {
                parts.Column(new Vector3(west, 0f, spot), Vector3.right);
                parts.Column(new Vector3(east, 0f, spot), Vector3.left);
            }
            parts.CableTray(west, 1f, south, north);
            parts.Duct(10f, south, north, ArrivalTrusses);
            foreach (var spot in new[] { -10f, 19.4f, 47f }) parts.Cabinet(new Vector3(west, 0f, spot), Vector3.right, parts.TrayFoot);
            foreach (var spot in new[] { -10f, 14.4f, 31f }) parts.Cabinet(new Vector3(east, 0f, spot), Vector3.left, FacilityLayout.HallHeight);
            foreach (var way in ways) Bollards(parts, way, Matrix4x4.identity);
            return parts;
        }

        // A post at each side of a way in; `place` takes the world into the hall's own frame.
        static void Bollards(HallParts parts, FacilityLayout.Area way, Matrix4x4 place)
        {
            foreach (var side in new[] { -1f, 1f })
                parts.Bollard(place.MultiplyPoint3x4(way.Origin + way.Turn * new Vector3(side * (way.OpeningWide / 2f + 0.25f), 0f, -Partition - 0.45f)));
        }

        static void HallWall(HallParts parts, Vector3 start, Vector3 normal, float length, float height, HallParts.Hole[] holes)
        {
            parts.Wall(start, normal, length, height, holes);
            parts.WallSolids(start, normal, length, height, Partition / 2f, holes);
            foreach (var hole in holes) parts.HoleFrame(start, normal, hole, PaneWidth);
        }

        static HallParts.Hole[] Holes(FacilityLayout.Area[] areas, string side, Func<float, float> alongWall) =>
            areas.Where(area => area.side == side).SelectMany(area =>
            {
                var middle = alongWall(area.along);
                return new[] { Doorway(middle, area.OpeningWide) }.Concat(area.windows.Select(window => Window(middle + window.x, middle + window.y)));
            }).ToArray();

        static (Rect, string, Vector3) FloorNumber(FacilityLayout.Area area)
        {
            var spot = area.Origin + area.Turn * new Vector3(0f, 0f, -Partition - 0.5f - NumberSize / 2f);
            return (new Rect(spot.x - NumberSize / 2f, spot.z - NumberSize / 2f, NumberSize, NumberSize), "number" + area.Label, area.Turn * Vector3.forward);
        }

        // The stretches along Z a rooflight may take, clear of the trusses.
        static IEnumerable<Vector2> BetweenTrusses(float[] trusses) =>
            trusses.Zip(trusses.Skip(1), (spot, next) => new Vector2(spot + RooflightInset, next - RooflightInset));

        // The holes the arrival hall's rooflights need in the roof over it, seen from above.
        public static IEnumerable<Rect> Rooflights() =>
            RooflightStrips.SelectMany(strip => BetweenTrusses(ArrivalTrusses).Select(stretch =>
                Rect.MinMaxRect(strip - HallParts.DeckStrip / 2f, stretch.x, strip + HallParts.DeckStrip / 2f, stretch.y)));

        // Trusses across X at the given spots, with purlins, deck, rooflights and lamps running along Z; `lit` names the deck strips with rooflights.
        // `lampBays` are the stretches of Z that inner walls leave for a row of lamps, all of it when null.
        internal static void Roof(HallParts parts, Rect room, float[] trusses, float[] plainPurlins, float[] lampPurlins, float[] lit, Vector2[] lampBays = null, bool takesDoorways = true)
        {
            foreach (var spot in trusses) parts.Truss(new Vector3(room.xMin, 0f, spot), new Vector3(room.xMax, 0f, spot), 2 * Mathf.RoundToInt(room.width / 4f));
            foreach (var x in plainPurlins.Concat(lampPurlins))
            {
                var height = (parts.TrussHead + parts.Height) / 2f;
                parts.Bar(new Vector3(x, height, room.yMin), new Vector3(x, height, room.yMax), Vector3.right, 0.1f, parts.Height - parts.TrussHead, "steelDark");
            }
            // Reaches in over the walls out of sight, so no light slips in along the edge.
            var reach = Rect.MinMaxRect(room.xMin - Partition / 2f, room.yMin - Partition / 2f, room.xMax + Partition / 2f, room.yMax + Partition / 2f);
            parts.Deck(reach, lit, BetweenTrusses(trusses), takesDoorways);
            parts.EavesBeam(new Vector3(room.xMin, 0f, room.yMin), new Vector3(room.xMin, 0f, room.yMax), Vector3.right);
            parts.EavesBeam(new Vector3(room.xMax, 0f, room.yMin), new Vector3(room.xMax, 0f, room.yMax), Vector3.left);
            foreach (var bay in lampBays ?? new[] { new Vector2(room.yMin, room.yMax) })
                foreach (var x in lampPurlins) parts.LampRow(x, bay.x, bay.y, trusses);
        }

        // The showcase's own hall, built in its frame: the way in from the arrival hall at zero, west along +Z.
        public static HallParts Gallery()
        {
            var gallery = FacilityLayout.Gallery();
            float half = gallery.width / 2f, depth = gallery.depth, height = gallery.height;
            var parts = new HallParts(height, false);
            var home = Matrix4x4.TRS(gallery.Origin, gallery.Turn, Vector3.one).inverse;
            var rooms = FacilityLayout.Load().Where(area => area.InGallery).ToArray();
            var room = new Rect(-half, 0f, gallery.width, depth);
            float Middle(float x) => gallery.Origin.x - x;

            // The arrival hall frames the way in.
            var entry = new Vector3(half, 0f, 0f);
            var way = Doorway(half, gallery.OpeningWide);
            parts.Wall(entry, Vector3.forward, gallery.width, height, way);
            parts.WallSolids(entry, Vector3.forward, gallery.width, height, Partition / 2f, way);
            HallWall(parts, new Vector3(-half, 0f, 0f), Vector3.right, depth, height, Holes(rooms, "gallerySouth", Middle));
            HallWall(parts, new Vector3(half, 0f, depth), Vector3.left, depth, height, Holes(rooms, "galleryNorth", x => depth - Middle(x)));
            var end = new Vector3(-half, 0f, depth);
            parts.Wall(end, Vector3.back, gallery.width, height);
            parts.WallSolids(end, Vector3.back, gallery.width, height, 0.5f);

            // The coating runs on under the partitions to where each room's own floor starts.
            parts.CoatedFloor(Rect.MinMaxRect(room.xMin - Partition, 0f, room.xMax + Partition, depth),
                new[] { -1.6f, 1.6f }.Select(x => new Rect(x - LineWidth / 2f, 0f, LineWidth, depth)),
                rooms.Select(area => InGallery(FloorNumber(area), home)));
            parts.Common.Threshold(gallery.OpeningWide);

            // Clear of every opening, as the columns stand under them.
            var trusses = new[] { 8f, 16f, 24f, 32f, 40f };
            Roof(parts, room, trusses, new[] { -2.3f, 2.3f }, new[] { 0f }, Array.Empty<float>());
            foreach (var spot in trusses)
            {
                parts.Column(new Vector3(-half, 0f, spot), Vector3.right);
                parts.Column(new Vector3(half, 0f, spot), Vector3.left);
            }
            parts.CableTray(-half, 1f, 0f, depth);
            parts.Duct(half - 1.2f, 0f, depth, trusses);
            foreach (var area in rooms) Bollards(parts, area, home);
            parts.Common.WaySigns(gallery);
            return parts;
        }

        static (Rect, string, Vector3) InGallery((Rect spot, string region, Vector3 up) number, Matrix4x4 home)
        {
            var middle = home.MultiplyPoint3x4(new Vector3(number.spot.center.x, 0f, number.spot.center.y));
            return (new Rect(middle.x - number.spot.width / 2f, middle.z - number.spot.height / 2f, number.spot.width, number.spot.height), number.region, home.MultiplyVector(number.up));
        }

        // A test hall has a closed roof, so only its own lamps light it and every test looks the same at any time.
        public static HallParts Test(FacilityLayout.Area area)
        {
            const float lineInset = 2f;
            var meeting = area.name == MeetingHall.Name;
            var parts = new HallParts(area.height, false);
            var half = area.width / 2f;
            var room = new Rect(-half, 0f, area.width, area.depth);
            var holes = new[] { Doorway(half, area.OpeningWide) }.Concat(area.windows.Select(window => Window(half - window.y, half - window.x))).ToArray();
            var entry = new Vector3(half, 0f, 0f);
            if (!meeting) parts.Wall(entry, Vector3.forward, area.width, area.height, holes);
            parts.WallSolids(entry, Vector3.forward, area.width, area.height, Partition / 2f, holes);
            foreach (var hole in holes.Where(hole => hole.Glazed)) parts.Pane(entry, Vector3.forward, hole);
            foreach (var (start, normal, length) in new[]
            {
                (new Vector3(-half, 0f, area.depth), Vector3.back, area.width),
                (new Vector3(-half, 0f, 0f), Vector3.right, area.depth),
                (new Vector3(half, 0f, area.depth), Vector3.left, area.depth),
            })
            {
                if (!meeting) parts.Wall(start, normal, length, area.height);
                var drop = meeting ? MeetingHall.Fall : 0f;
                parts.WallSolids(start + Vector3.down * drop, normal, length, area.height + drop, area.SolidBehindWalls);
            }
            parts.Common.Threshold(area.OpeningWide);
            parts.Common.WaySigns(area);
            if (meeting)
            {
                parts.LowFloors.Add((MeetingHall.LowFloor, -MeetingHall.Fall));
                return TheatreShell.Build(parts, holes[0]);
            }
            parts.CoatedFloor(room, ZoneLines(Rect.MinMaxRect(room.xMin + lineInset, room.yMin + lineInset, room.xMax - lineInset, room.yMax - lineInset)), Enumerable.Empty<(Rect, string, Vector3)>());

            var bays = Mathf.RoundToInt(area.depth / 8f);
            // On whole metres, where no lamp's rods hang.
            var trusses = Enumerable.Range(0, bays).Select(index => Mathf.Round(area.depth / bays * (index + 0.5f))).ToArray();
            var lamps = LampRows(area.width);
            Roof(parts, room, trusses, lamps.Zip(lamps.Skip(1), (left, right) => (left + right) / 2f).Concat(new[] { 1.5f - half, half - 1.5f }).ToArray(), lamps, Array.Empty<float>());
            foreach (var spot in trusses)
            {
                parts.Column(new Vector3(-half, 0f, spot), Vector3.right);
                parts.Column(new Vector3(half, 0f, spot), Vector3.left);
            }
            parts.CableTray(-half, 1f, 0f, area.depth);
            parts.Duct(half - 1.8f, 0f, area.depth, trusses);
            foreach (var spot in Cabinets(area, trusses)) parts.Cabinet(new Vector3(-half, 0f, spot), Vector3.right, parts.TrayFoot);
            return parts;
        }

        // Side by side against the wall, clear of the columns.
        static float[] Cabinets(FacilityLayout.Area area, float[] trusses)
        {
            if (area.depth > 20f) return new[] { 14f, 16f };
            var middle = (trusses[0] + trusses[1]) / 2f;
            return new[] { middle - 1f, middle + 1f };
        }

        static float[] LampRows(float width)
        {
            var outer = width / 2f - 3f;
            if (width > 28f) return new[] { -outer, -outer / 3f, outer / 3f, outer };
            return width < 14f ? new[] { -outer, outer } : new[] { -outer, 0f, outer };
        }

        static IEnumerable<Rect> ZoneLines(Rect zone)
        {
            yield return new Rect(zone.xMin, zone.yMin, zone.width, LineWidth);
            yield return new Rect(zone.xMin, zone.yMax - LineWidth, zone.width, LineWidth);
            yield return new Rect(zone.xMin, zone.yMin + LineWidth, LineWidth, zone.height - 2f * LineWidth);
            yield return new Rect(zone.xMax - LineWidth, zone.yMin + LineWidth, LineWidth, zone.height - 2f * LineWidth);
        }
    }
}
