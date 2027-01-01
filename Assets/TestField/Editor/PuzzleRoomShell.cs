using System;
using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using UnityEngine;
using Hole = TestField.Building.HallParts.Hole;

namespace TestField.Building
{
    // Area 16: a hall cut in three by cross walls, with two pits and three ledges (docs/puzzle-room.md). Off-white takes a doorway, slate steel refuses it.
    // X runs right and Z in from the way in, whose middle is zero.
    public static class PuzzleRoomShell
    {
        public const int Number = 16;
        internal const float DeepestPit = 3f;
        internal const float Half = 10.5f, Depth = 48f;
        // How far the steel stands out from the off-white panels, and how thick a cross wall is over its steel.
        const float Skin = 0.06f, CrossThick = 0.3f, CoreThick = 0.5f, FloorThick = 0.5f, BehindCorner = 0.1f;
        const float FirstCross = 17f, SecondCross = 32f;
        const float LineWidth = 0.12f, RimWidth = 0.1f, RimProud = 0.03f, RimBuried = 0.01f;
        const float StairFrom = 7.6f, Tread = 0.32f, BelowTread = 0.03f;
        const float SlabThick = 0.3f, PostSide = 0.12f;

        internal const float DoorFrom = 5f, DoorTo = 8f, DoorHigh = 3f, DoorAlong = SecondCross;
        // The launch is higher than the ledge, so the flight carries well past what a jump off the ledge reaches.
        internal const float FirstLedge = 3.5f, SecondLedge = 4.5f, LaunchLedge = 6f;
        internal static readonly Rect FirstLedgeArea = Rect.MinMaxRect(-Half, 26.5f, -2f, SecondCross - CrossThick / 2f);
        internal static readonly Rect ScreenWall = Rect.MinMaxRect(-4f, 3f, 4f, 3.25f);
        internal const float ScreenHigh = 4.4f;

        static readonly Rect Room = Rect.MinMaxRect(-Half, 0f, Half, Depth);
        // Both are wider than a sprinting jump: 3 m from the floor, 6.1 m from the ledge over the second.
        internal static readonly Rect FirstPit = Rect.MinMaxRect(-Half, 8f, Half, 13f), SecondPit = Rect.MinMaxRect(-Half, 36f, Half, 42.8f);
        const float FirstPitDeep = 2.5f;
        const int FirstStairs = 11, SecondStairs = 13;
        static readonly Rect SecondLedgeArea = Rect.MinMaxRect(-Half, SecondCross + CrossThick / 2f, -5.5f, SecondPit.yMin), LaunchArea = Rect.MinMaxRect(-3.2f, SecondCross + CrossThick / 2f, 1.4f, 33.9f);
        static readonly Rect LedgeScreen = Rect.MinMaxRect(-Half, 26.5f, -5.2f, 26.7f);
        const float LedgeScreenHigh = 6.6f;
        static readonly Rect FallFloor = Rect.MinMaxRect(5.3f, 4.6f, 8.7f, 7.6f), PitTarget = Rect.MinMaxRect(-9.7f, 37.2f, -6.3f, 42.3f);
        const float CanopyLow = 5.6f, CanopyHigh = 6.1f;
        static readonly float[] Trusses = { 8.4f, 24.5f, 40f };

        // A wall's plane; `Along` turns a plan spot into metres from its viewer's left end.
        readonly struct Facing
        {
            public readonly Vector3 Start, Normal;
            readonly float origin, way;

            Facing(Vector3 start, Vector3 normal, float origin, float way) { Start = start; Normal = normal; this.origin = origin; this.way = way; }

            public static Facing Right(float x) => new Facing(new Vector3(x, 0f, 0f), Vector3.right, 0f, 1f);
            public static Facing Left(float x) => new Facing(new Vector3(x, 0f, Depth), Vector3.left, Depth, -1f);
            public static Facing WayIn(float z) => new Facing(new Vector3(-Half, 0f, z), Vector3.back, -Half, 1f);
            public static Facing FarEnd(float z) => new Facing(new Vector3(Half, 0f, z), Vector3.forward, Half, -1f);

            float Along(float plan) => (plan - origin) * way;

            public Hole Spot(float one, float other, float low, float high) =>
                new Hole { From = Mathf.Min(Along(one), Along(other)), To = Mathf.Max(Along(one), Along(other)), Low = low, High = high };

            public Vector3 At(float along, float up, float behind) => Start + ShellParts.RightOf(Normal) * along + Vector3.up * up - Normal * behind;
        }

        static readonly Hole[] None = Array.Empty<Hole>();

        public static HallParts Build(FacilityLayout.Area area)
        {
            // Dark steel sends little light back, so at the other halls' strength the floor gets half their light.
            var parts = new HallParts(area.height, false) { LampShare = 2f };
            Walls(parts, area);
            Cross(parts, FirstCross, Facing.WayIn(0f).Spot(2.5f, 5.5f, 0f, DoorHigh), new[] { Facing.WayIn(0f).Spot(-8.6f, -4.2f, 0f, 3.4f) }, None);
            Cross(parts, SecondCross, Facing.WayIn(0f).Spot(DoorFrom, DoorTo, 0f, DoorHigh), None,
                new[] { Facing.FarEnd(0f).Spot(1.7f, 4.7f, 0f, 3.4f), Facing.FarEnd(0f).Spot(-2.7f, 0.9f, LaunchLedge, 9f) });
            Screen(parts, ScreenWall, 0f, ScreenHigh, true);
            Screen(parts, LedgeScreen, FirstLedge, LedgeScreenHigh, false);
            Floor(parts);
            Pit(parts, FirstPit, FirstPitDeep, FirstStairs, null);
            Pit(parts, SecondPit, DeepestPit, SecondStairs, PitTarget);
            Ledge(parts, FirstLedgeArea, FirstLedge, Facing.WayIn(FirstLedgeArea.yMin), true);
            Ledge(parts, SecondLedgeArea, SecondLedge, Facing.FarEnd(SecondLedgeArea.yMax), false);
            Launch(parts);
            Canopy(parts);
            Overhead(parts);
            return parts;
        }

        static void Walls(HallParts parts, FacilityLayout.Area area)
        {
            var height = parts.Height;
            Facing entry = Facing.FarEnd(0f), end = Facing.WayIn(Depth), left = Facing.Right(-Half), right = Facing.Left(Half);
            var way = new[] { HallShells.Doorway(Half, area.OpeningWide) };
            Steel(parts, entry, -Half - BehindCorner, Half + BehindCorner, 0f, height, None, way);
            Core(parts, entry, 0f, height, FacilityLayout.PartitionThickness / 2f - Skin, way);
            parts.Common.Threshold(area.OpeningWide);
            parts.Common.WaySigns(area);

            Steel(parts, end, -Half - BehindCorner, Half + BehindCorner, 0f, height, None, None);
            Steel(parts, left, -BehindCorner, Depth + BehindCorner, 0f, height,
                new[] { left.Spot(4.6f, 7.7f, 0f, 3.4f), left.Spot(27.6f, 31.2f, FirstLedge, 6.9f), left.Spot(32.6f, 35.7f, SecondLedge, 7.7f) }, None);
            Steel(parts, right, -BehindCorner, Depth + BehindCorner, 0f, height, new[] { right.Spot(20f, 24f, 0f, 3.4f) }, None);
            foreach (var wall in new[] { end, left, right }) Core(parts, wall, -DeepestPit - FloorThick, height, CoreThick, None);
            foreach (var (pit, deep) in new[] { (FirstPit, FirstPitDeep), (SecondPit, DeepestPit) })
                foreach (var wall in new[] { left, right }) Steel(parts, wall, pit.yMin, pit.yMax, -deep, 0f, None, None);
        }

        // Steel plates from one plan spot to another, with a framed off-white panel in each of `whites`.
        static void Steel(HallParts parts, Facing wall, float one, float other, float low, float high, Hole[] whites, Hole[] openings)
        {
            var whole = wall.Spot(one, other, low, high);
            var holes = whites.Concat(openings).ToArray();
            parts.SteelPlates(wall.Start, wall.Normal, whole.From, whole.To, low, high, low == 0f, holes);
            foreach (var piece in Pieces(whole, holes)) parts.Common.RefusingSolid(ColliderRole.Wall, wall.At(piece.center.x, piece.center.y, Skin / 2f), Quaternion.LookRotation(wall.Normal), new Vector3(piece.width, piece.height, Skin));
            foreach (var white in whites) White(parts, wall, white);
        }

        // What stands behind the steel, and in the off-white panels is met first.
        static void Core(HallParts parts, Facing wall, float low, float high, float thick, Hole[] openings)
        {
            var isSide = Mathf.Abs(wall.Normal.x) > 0.5f;
            foreach (var piece in Pieces(isSide ? wall.Spot(-CoreThick, Depth + CoreThick, low, high) : wall.Spot(-Half, Half, low, high), openings))
                parts.Common.Solid(ColliderRole.Wall, wall.At(piece.center.x, piece.center.y, Skin + thick / 2f), Quaternion.LookRotation(wall.Normal), new Vector3(piece.width, piece.height, thick));
        }

        static IEnumerable<Rect> Pieces(Hole whole, Hole[] holes) => holes.Aggregate(new[] { Upright(whole) }.AsEnumerable(), (left, hole) => left.SelectMany(rect => HallParts.Without(rect, Upright(hole))).ToArray());

        static Rect Upright(Hole hole) => Rect.MinMaxRect(hole.From, hole.Low, hole.To, hole.High);

        // Set back behind the steel, so a doorway has to fit inside its frame.
        static void White(HallParts parts, Facing wall, Hole white)
        {
            const float depth = RimProud + Skin + RimBuried, middle = depth / 2f - RimProud, sill = 0.03f, sillProud = 0.012f;
            var right = ShellParts.RightOf(wall.Normal);
            parts.WhitePanels(wall.Start - wall.Normal * Skin, wall.Normal, white.From, white.To, white.Low, white.High);
            foreach (var along in new[] { white.From - RimWidth / 2f, white.To + RimWidth / 2f })
                parts.Bar(wall.At(along, white.Low, middle), wall.At(along, white.High + RimWidth, middle), right, RimWidth, depth, "steelDark", true);
            parts.Bar(wall.At(white.From, white.High + RimWidth / 2f, middle), wall.At(white.To, white.High + RimWidth / 2f, middle), Vector3.up, RimWidth, depth, "steelDark");
            // The floor ends at the steel, so the sill also closes the gap at the panel's foot.
            var foot = white.Low + sillProud - sill / 2f;
            parts.Bar(wall.At(white.From, foot, middle), wall.At(white.To, foot, middle), Vector3.up, sill, depth, "steelDark");
        }

        // `whitesNear` face the way in, `whitesFar` the far end.
        static void Cross(HallParts parts, float along, Hole opening, Hole[] whitesNear, Hole[] whitesFar)
        {
            Facing near = Facing.WayIn(along - CrossThick / 2f), far = Facing.FarEnd(along + CrossThick / 2f);
            var openingFar = new Hole { From = 2f * Half - opening.To, To = 2f * Half - opening.From, High = opening.High };
            Steel(parts, near, -Half - BehindCorner, Half + BehindCorner, 0f, parts.Height, whitesNear, new[] { opening });
            Steel(parts, far, -Half - BehindCorner, Half + BehindCorner, 0f, parts.Height, whitesFar, new[] { openingFar });
            Core(parts, near, 0f, parts.Height, CrossThick - 2f * Skin, new[] { opening });
            parts.HoleFrame(near.Start, near.Normal, opening, 0f, CrossThick);
        }

        // A free-standing wall; `isOpenLeft` when its left end is not against the hall's wall.
        static void Screen(HallParts parts, Rect area, float low, float high, bool isOpenLeft)
        {
            const float post = 0.16f, proud = 0.03f;
            var depth = area.height + 2f * proud;
            Facing near = Facing.WayIn(area.yMin), far = Facing.FarEnd(area.yMax);
            foreach (var side in new[] { near, far })
            {
                var spot = side.Spot(area.xMin, area.xMax, low, high);
                parts.SteelPlates(side.Start, side.Normal, spot.From, spot.To, low, high, low == 0f);
            }
            Block(parts, ColliderRole.Wall, area, low, high);
            Vector3 At(float x, float up) => new Vector3(x, up, area.center.y);
            var ends = isOpenLeft ? new[] { area.xMin, area.xMax } : new[] { area.xMax };
            foreach (var x in ends) parts.Bar(At(x, low), At(x, high + proud), Vector3.right, post, depth, "steelDark", true);
            parts.Bar(At(isOpenLeft ? area.xMin + post / 2f : area.xMin, high - post / 2f + proud), At(area.xMax - post / 2f, high - post / 2f + proud), Vector3.up, post, depth, "steelDark");
        }

        static void Block(HallParts parts, ColliderRole role, Rect area, float low, float high) =>
            parts.Common.RefusingSolid(role, new Vector3(area.center.x, (low + high) / 2f, area.center.y), Quaternion.identity, new Vector3(area.width, high - low, area.height));

        static Rect Rimmed(Rect white) => Rect.MinMaxRect(white.xMin - RimWidth, white.yMin - RimWidth, white.xMax + RimWidth, white.yMax + RimWidth);

        static IEnumerable<Rect> Less(Rect whole, params Rect[] holes) => holes.Aggregate(new[] { whole }.AsEnumerable(), (left, hole) => left.SelectMany(rect => HallParts.Without(rect, hole)).ToArray());

        static void Floor(HallParts parts)
        {
            var lines = new[]
            {
                new Rect(-Half, FirstPit.yMin - LineWidth, 2f * Half, LineWidth), new Rect(-Half, FirstPit.yMax, 2f * Half, LineWidth),
                Rect.MinMaxRect(SecondLedgeArea.xMax, SecondPit.yMin - LineWidth, Half, SecondPit.yMin), new Rect(-Half, SecondPit.yMax, 2f * Half, LineWidth),
            };
            parts.FloorFaces(Room, 0f, lines, Enumerable.Empty<(Rect, string, Vector3)>(), FirstPit, SecondPit, FirstLedgeArea, SecondLedgeArea, Rimmed(FallFloor));
            var ground = HallParts.UnderWalls(Room);
            Rect Across(Rect pit) => Rect.MinMaxRect(ground.xMin, pit.yMin, ground.xMax, pit.yMax);
            foreach (var piece in Less(ground, Across(FirstPit), Across(SecondPit)))
            {
                parts.FloorUnderlay(piece);
                foreach (var solid in Less(piece, FallFloor)) Block(parts, ColliderRole.Floor, solid, -FloorThick, 0f);
            }
            WhiteFloor(parts, FallFloor, 0f);
        }

        // The one kind of floor a doorway opens in, level with the floor round it.
        static void WhiteFloor(HallParts parts, Rect white, float height)
        {
            var rim = Rimmed(white);
            parts.Sheet(white, height, Vector3.up, "wallPanel");
            foreach (var side in Less(rim, white)) parts.Sheet(side, height, Vector3.up, "steelDark");
            parts.Common.Solid(ColliderRole.Floor, new Vector3(white.center.x, height - FloorThick / 2f, white.center.y), Quaternion.identity, new Vector3(white.width, FloorThick, white.height));
        }

        static void Pit(HallParts parts, Rect pit, float deep, int steps, Rect? target)
        {
            Facing near = Facing.FarEnd(pit.yMin), far = Facing.WayIn(pit.yMax);
            Hole nearSide = near.Spot(-Half, StairFrom, -deep, 0f), farSide = far.Spot(-Half, Half, -deep, 0f);
            parts.SteelPlates(near.Start, near.Normal, nearSide.From, nearSide.To, -deep, 0f, false);
            parts.SteelPlates(far.Start, far.Normal, farSide.From, farSide.To, -deep, 0f, false);
            Block(parts, ColliderRole.Wall, new Rect(-Half, pit.yMin - CoreThick, 2f * Half, CoreThick), -deep, -FloorThick);
            Block(parts, ColliderRole.Wall, new Rect(-Half, pit.yMax, 2f * Half, CoreThick), -deep, -FloorThick);

            var stairs = Rect.MinMaxRect(StairFrom, pit.yMin, Half, pit.yMin + (steps - 1) * Tread);
            var gaps = target.HasValue ? new[] { stairs, Rimmed(target.Value) } : new[] { stairs };
            parts.FloorFaces(pit, -deep, Enumerable.Empty<Rect>(), Enumerable.Empty<(Rect, string, Vector3)>(), gaps);
            var ground = HallParts.UnderWalls(pit);
            parts.FloorUnderlay(ground, -deep);
            foreach (var solid in target.HasValue ? Less(ground, target.Value) : new[] { ground }) Block(parts, ColliderRole.Floor, solid, -deep - FloorThick, -deep);
            if (target.HasValue) WhiteFloor(parts, target.Value, -deep);
            parts.LowFloors.Add((pit, -deep));
            Stairs(parts, pit.yMin, deep, steps);
        }

        // The way out of a pit, back to the side it was entered from.
        static void Stairs(HallParts parts, float top, float deep, int steps)
        {
            const float slopeThick = 0.4f;
            float rise = deep / steps, wide = Half - StairFrom, middle = (StairFrom + Half) / 2f;
            for (var step = 0; step < steps; step++)
            {
                float height = -step * rise, edge = top + step * Tread;
                parts.Plate(new Vector3(middle, height - rise / 2f, edge), Vector3.forward, Vector3.up, wide, rise, "steelDark");
                if (step == 0) continue;
                parts.Plate(new Vector3(middle, height, edge - Tread / 2f), Vector3.up, Vector3.forward, wide, Tread, "steelLight");
                parts.Plate(new Vector3(StairFrom, (height - deep) / 2f, edge - Tread / 2f), Vector3.left, Vector3.up, Tread, height + deep, "steelDark");
                Block(parts, ColliderRole.Wall, new Rect(StairFrom, edge - Tread, wide, Tread), -deep, height - BelowTread);
            }
            Vector3 low = new Vector3(middle, -deep, top + steps * Tread), high = new Vector3(middle, 0f, top);
            var turn = Quaternion.LookRotation(high - low);
            parts.Common.RefusingSolid(ColliderRole.Floor, (low + high) / 2f + turn * Vector3.down * (slopeThick / 2f), turn, new Vector3(wide, slopeThick, (high - low).magnitude));
        }

        // Against the left wall and a cross wall, open on its right and on the side `front` looks to.
        static void Ledge(HallParts parts, Rect area, float height, Facing front, bool isScreened)
        {
            var side = Facing.Right(area.xMax);
            foreach (var (wall, spot) in new[] { (front, front.Spot(area.xMin, area.xMax, 0f, height)), (side, side.Spot(area.yMin, area.yMax, 0f, height)) })
                parts.SteelPlates(wall.Start, wall.Normal, spot.From, spot.To, 0f, height, true);
            Block(parts, ColliderRole.Wall, area, 0f, height - FloorThick);
            Block(parts, ColliderRole.Floor, area, height - FloorThick, height);
            var frontLine = front.Normal == Vector3.back ? area.yMin : area.yMax - LineWidth;
            var lines = new[]
            {
                Rect.MinMaxRect(isScreened ? LedgeScreen.xMax : area.xMin, frontLine, area.xMax, frontLine + LineWidth),
                front.Normal == Vector3.back ? Rect.MinMaxRect(area.xMax - LineWidth, area.yMin + LineWidth, area.xMax, area.yMax) : Rect.MinMaxRect(area.xMax - LineWidth, area.yMin, area.xMax, area.yMax - LineWidth),
            };
            parts.FloorFaces(area, height, lines, Enumerable.Empty<(Rect, string, Vector3)>());
            parts.FloorUnderlay(area, height);
        }

        // Where the flight starts: a slab on the cross wall and two posts.
        static void Launch(HallParts parts)
        {
            float low = LaunchLedge - SlabThick, middle = LaunchLedge - SlabThick / 2f, post = LaunchArea.yMax - 0.15f;
            parts.FloorFaces(LaunchArea, LaunchLedge, new[] { Rect.MinMaxRect(LaunchArea.xMin, LaunchArea.yMax - LineWidth, LaunchArea.xMax, LaunchArea.yMax) }, Enumerable.Empty<(Rect, string, Vector3)>());
            parts.FloorUnderlay(LaunchArea, LaunchLedge);
            parts.Sheet(LaunchArea, low, Vector3.down, "steelLight");
            parts.Plate(new Vector3(LaunchArea.center.x, middle, LaunchArea.yMax), Vector3.forward, Vector3.up, LaunchArea.width, SlabThick, "steelDark");
            foreach (var (x, normal) in new[] { (LaunchArea.xMin, Vector3.left), (LaunchArea.xMax, Vector3.right) })
                parts.Plate(new Vector3(x, middle, LaunchArea.center.y), normal, Vector3.up, LaunchArea.height, SlabThick, "steelDark");
            Block(parts, ColliderRole.Floor, LaunchArea, low, LaunchLedge);
            foreach (var x in new[] { LaunchArea.xMin + 0.2f, LaunchArea.xMax - 0.2f })
            {
                parts.Bar(new Vector3(x, 0f, post), new Vector3(x, low, post), Vector3.right, PostSide, PostSide, "steelDark");
                Block(parts, ColliderRole.Wall, new Rect(x - PostSide / 2f, post - PostSide / 2f, PostSide, PostSide), 0f, low);
            }
        }

        // The off-white ceiling over the fall floor, hung from the roof.
        static void Canopy(HallParts parts)
        {
            const float proud = 0.015f, hanger = 0.04f, inset = 0.2f;
            var rim = Rimmed(FallFloor);
            parts.Sheet(FallFloor, CanopyLow, Vector3.down, "wallPanel");
            parts.Sheet(FallFloor, CanopyHigh - proud, Vector3.up, "steelLight");
            float height = (CanopyLow - proud + CanopyHigh) / 2f, tall = CanopyHigh - CanopyLow + proud, half = RimWidth / 2f;
            foreach (var x in new[] { rim.xMin + half, rim.xMax - half })
                parts.Bar(new Vector3(x, height, rim.yMin), new Vector3(x, height, rim.yMax), Vector3.right, RimWidth, tall, "steelDark", true);
            foreach (var z in new[] { rim.yMin + half, rim.yMax - half })
                parts.Bar(new Vector3(FallFloor.xMin, height, z), new Vector3(FallFloor.xMax, height, z), Vector3.forward, RimWidth, tall, "steelDark");
            foreach (var x in new[] { rim.xMin + inset, rim.xMax - inset })
                foreach (var z in new[] { rim.yMin + inset, rim.yMax - inset })
                    parts.Bar(new Vector3(x, CanopyHigh - 2f * proud, z), new Vector3(x, parts.Height, z), Vector3.right, hanger, hanger, "steelDark");
            parts.Common.Solid(ColliderRole.Wall, new Vector3(rim.center.x, (CanopyLow + CanopyHigh) / 2f, rim.center.y), Quaternion.identity, new Vector3(rim.width, CanopyHigh - CanopyLow, rim.height));
        }

        static void Overhead(HallParts parts)
        {
            const float ductSpot = 9.2f;
            const float reach = CrossThick / 2f;
            HallShells.Roof(parts, Room, Trusses, new[] { -9f, -3.75f, 3.75f, 9f }, new[] { -7.5f, 0f, 7.5f }, Array.Empty<float>(),
                new[] { new Vector2(0f, FirstCross - reach), new Vector2(FirstCross + reach, SecondCross - reach), new Vector2(SecondCross + reach, Depth) }, false);
            parts.CableTray(Half, -1f, 0f, Depth);
            parts.Duct(ductSpot, 0f, Depth, Trusses);
        }
    }
}
