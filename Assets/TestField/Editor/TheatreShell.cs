using System;
using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using UnityEngine;

namespace TestField.Building
{
    // The lecture theatre's fixed parts: carpeted terraces, the ramp, oak and plaster walls, and the ceiling's curved baffles with their lamps.
    static class TheatreShell
    {
        public const string TexturePath = "Assets/TestField/Textures/TheatreTrim.png", CarpetPath = "Assets/TestField/Textures/TheatreCarpet.png";
        const string LayoutPath = "Assets/TestField/Textures/TheatreTrim.json";
        // The aisles climb each terrace in this many risers, their treads cut into its front.
        const int Risers = 4;
        const float Tread = 0.3f, TreadsDeep = (Risers - 1) * Tread, FarRing = 33f, Tuck = 0.02f;
        const float ParapetThick = 0.12f, ParapetFoot = 7.5f, CapHeight = 0.04f, CapOverhang = 0.02f;
        const float SlatTop = 4.2f, PanelProud = 0.06f, WalnutHalf = 7.4f, PieceLength = 4f;
        const float LineLow = 0.03f, LineHigh = 0.012f, LineProud = 0.004f, LineDeep = 0.03f;
        const float FirstBaffle = 6f, BaffleSpacing = 1.9f, LastBaffle = 27.2f, BaffleFoot = 8f, BaffleHeight = 0.42f, BaffleThick = 0.07f, LampWidth = 0.05f, LampDrop = 0.02f;
        static readonly float Side = MeetingHall.Hall.width / 2f, Depth = MeetingHall.Hall.depth, Ceiling = MeetingHall.Hall.height, Low = -MeetingHall.Fall;
        static readonly ArcMeshes.Cut[] Terraces =
        {
            ArcMeshes.Above(Vector3.right, -Side - Tuck), ArcMeshes.Below(Vector3.right, MeetingHall.RampSide), ArcMeshes.Below(Vector3.forward, MeetingHall.TerraceEnd),
        };

        public static HallTrim Strips() => HallTrim.Load(LayoutPath);

        public static HallParts Build(HallParts parts, HallParts.Hole wayIn)
        {
            var strips = Strips();
            LayTerraces(parts, strips);
            LaySpeakerFloor(parts);
            LayRamp(parts, strips);
            LayParapets(parts, strips);
            TheatreSolids.Lay(parts.Common);
            Walls(parts, strips, wayIn);
            CeilingAndBaffles(parts, strips);
            StopDaylight(parts, strips);
            return parts;
        }

        static Vector2 Carpet(Vector3 point) => new Vector2(point.x, point.z) / HallTrim.FloorMetres;

        static Vector2 CarpetUp(float along, float up) => new Vector2(along, up) / HallTrim.FloorMetres;

        static ArcMeshes.Cut[] And(params ArcMeshes.Cut[] more) => Terraces.Concat(more).ToArray();

        static void LayTerraces(HallParts parts, HallTrim strips)
        {
            float half = MeetingHall.AisleHalf, aisle = MeetingHall.AisleAngle;
            var blocks = new[]
            {
                new[] { Beyond(-aisle, -1f) },
                new[] { Beyond(-aisle, 1f), Beyond(aisle, -1f) },
                new[] { Beyond(aisle, 1f) },
            };
            ArcMeshes.Cut[] Within(float angle, float reach) => new[] { ArcMeshes.AisleSide(angle, 1f, reach), ArcMeshes.AisleSide(angle, -1f, reach) };

            var top = MeetingHall.Rows - 1;
            for (var row = 1; row <= top; row++)
            {
                float front = MeetingHall.TierFront(row), level = MeetingHall.LevelOf(row), below = MeetingHall.LevelOf(row - 1);
                foreach (var block in blocks)
                {
                    ArcMeshes.Ring(parts.Floor, front, front + TreadsDeep, level, Carpet, And(block));
                    ArcMeshes.Band(parts.Floor, front, below, level, CarpetUp, And(block));
                }
                // The open ends of the terraces, past the desks, show their edge as the aisles' steps do.
                foreach (var side in new[] { -1f, 1f })
                    StepEdge(parts, front, level, And(ArcMeshes.AisleSide(side * (MeetingHall.RowsEnd + 0.8f), -side, 0f)));
                foreach (var angle in new[] { -aisle, aisle })
                {
                    for (var step = 0; step < Risers; step++)
                    {
                        float radius = front + step * Tread, foot = below + step * MeetingHall.RowStep / Risers, head = foot + MeetingHall.RowStep / Risers;
                        ArcMeshes.Band(parts.Floor, radius, foot, head, CarpetUp, And(Within(angle, half)));
                        StepEdge(parts, radius, head, And(Within(angle, half - 0.08f)));
                        if (step == Risers - 1) continue;
                        ArcMeshes.Ring(parts.Floor, radius, radius + Tread, head, Carpet, And(Within(angle, half)));
                        foreach (var side in new[] { -1f, 1f }) Cheek(parts.Floor, angle, side, radius, head, level);
                    }
                }
                if (row < top) ArcMeshes.Ring(parts.Floor, front + TreadsDeep, MeetingHall.TierFront(row + 1), level, Carpet, Terraces);
            }
            // The top terrace runs on as the standing room, round the ramp's first stretch.
            var back = MeetingHall.TierFront(top) + TreadsDeep;
            ArcMeshes.Ring(parts.Floor, back, FarRing, 0f, Carpet, And(ArcMeshes.Above(Vector3.forward, MeetingHall.RampWidth)));
            ArcMeshes.Ring(parts.Floor, back, FarRing, 0f, Carpet, And(ArcMeshes.Below(Vector3.forward, MeetingHall.RampWidth), ArcMeshes.Above(Vector3.forward, 0f), ArcMeshes.Below(Vector3.right, MeetingHall.RampStart)));
            ArcMeshes.Ring(parts.Floor, 1f, MeetingHall.TierFront(1), Low, Carpet, Terraces);

            ArcMeshes.Cut Beyond(float angle, float side) => ArcMeshes.AisleSide(angle, -side, -half);
        }

        // One line of light on the riser for who climbs, one on the tread for who comes down and sees no riser.
        static void StepEdge(HallParts parts, float radius, float level, ArcMeshes.Cut[] cuts)
        {
            ArcMeshes.Band(parts.Common.Lamps, radius - LineProud, level - LineLow, level - LineHigh, Whole, cuts);
            ArcMeshes.Ring(parts.Common.Lamps, radius, radius + LineDeep, level + LineProud, point => Whole(0f, 0f), cuts);
        }

        // The side of the slot the steps climb through.
        static void Cheek(MeshDraft draft, float angle, float side, float radius, float foot, float head)
        {
            var across = ArcMeshes.AisleAcross(angle);
            var limit = Vector3.Dot(MeetingHall.Focus, across) + side * MeetingHall.AisleHalf;
            Vector3 near = ArcMeshes.Crossing(radius, across, limit), far = ArcMeshes.Crossing(radius + Tread, across, limit);
            draft.Patch(new[] { near + Vector3.up * foot, near + Vector3.up * head, far + Vector3.up * head, far + Vector3.up * foot }, -across * side,
                new[] { CarpetUp(radius, foot), CarpetUp(radius, head), CarpetUp(radius + Tread, head), CarpetUp(radius + Tread, foot) });
        }

        static Vector2 Whole(float along, float up) => new Vector2(0.5f, 0.5f);

        static void LaySpeakerFloor(HallParts parts)
        {
            float end = Depth + Tuck, side = Side + Tuck, ramp = MeetingHall.RampSide;
            Flat(parts.Floor, Rect.MinMaxRect(-side, MeetingHall.TerraceEnd, ramp, MeetingHall.RampEnd), Low);
            Flat(parts.Floor, Rect.MinMaxRect(-side, MeetingHall.RampEnd, ramp, end), Low);
            Flat(parts.Floor, Rect.MinMaxRect(ramp, MeetingHall.RampEnd, side, end), Low);
            // Behind the hairlines where straight and curved carpet meet.
            Flat(parts.Underlay, Rect.MinMaxRect(-side, 8f, side, end), Low - 0.02f);
        }

        static void Flat(MeshDraft draft, Rect area, float height)
        {
            var corners = new[] { new Vector3(area.xMin, height, area.yMin), new Vector3(area.xMin, height, area.yMax), new Vector3(area.xMax, height, area.yMax), new Vector3(area.xMax, height, area.yMin) };
            draft.Patch(corners, Vector3.up, Array.ConvertAll(corners, Carpet));
        }

        static void LayRamp(HallParts parts, HallTrim strips)
        {
            float start = MeetingHall.RampStart, side = MeetingHall.RampSide, wall = Side + Tuck, corner = MeetingHall.RampCorner, width = MeetingHall.RampWidth, end = MeetingHall.RampEnd;
            void Lay(params Vector3[] points) => parts.Floor.Patch(points, Vector3.up, Array.ConvertAll(points, Carpet));
            Lay(new Vector3(start, 0f, -Tuck), new Vector3(start, 0f, width), new Vector3(side, corner, width), new Vector3(side, corner, -Tuck));
            Lay(new Vector3(side, corner, -Tuck), new Vector3(side, corner, width), new Vector3(wall, corner, width), new Vector3(wall, corner, -Tuck));
            Lay(new Vector3(side, corner, width), new Vector3(side, Low, end), new Vector3(wall, Low, end), new Vector3(wall, corner, width));

            // A handrail along both outer walls.
            const float clear = 0.07f, thick = 0.045f, spacing = 2f;
            var inset = PanelProud + clear;
            foreach (var (from, to, wallSide) in new[]
            {
                (new Vector3(start, 0f, inset), new Vector3(Side - inset, corner, inset), Vector3.back),
                (new Vector3(Side - inset, corner, inset), new Vector3(Side - inset, corner, width), Vector3.right),
                (new Vector3(Side - inset, corner, width), new Vector3(Side - inset, Low, end), Vector3.right),
            })
            {
                var up = Vector3.up * MeetingHall.RailHeight;
                Beam(parts.Trim, strips, "walnut", from + up, to + up, thick, thick);
                var stays = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / spacing));
                for (var stay = 0; stay < stays; stay++)
                {
                    var spot = Vector3.Lerp(from, to, (stay + 0.5f) / stays) + up + Vector3.down * 0.012f;
                    Beam(parts.Trim, strips, "black", spot, spot + wallSide * (clear + 0.01f), 0.02f, 0.02f);
                }
            }
        }

        // The top of the low walls that guard the terraces' ends and the ramp: rail height over whichever terrace lies behind.
        static float CheekTop(float across) => Mathf.LerpUnclamped(MeetingHall.LevelOf(1) + MeetingHall.RailHeight, MeetingHall.RailHeight, (Mathf.Abs(across) - ParapetFoot) / 7.26f);

        const float RampTopFrom = 18.25f;

        public static IEnumerable<(Vector3 from, Vector3 to, float foot)> Parapets()
        {
            float half = ParapetThick / 2f, end = MeetingHall.TerraceEnd + half, side = MeetingHall.RampSide, ramp = side + half, rail = MeetingHall.RailHeight, turn = CheekTop(side);
            yield return (new Vector3(-ParapetFoot, CheekTop(ParapetFoot), end), new Vector3(-Side, CheekTop(Side), end), Low);
            yield return (new Vector3(ParapetFoot, CheekTop(ParapetFoot), end), new Vector3(side, turn, end), Low);
            yield return (new Vector3(MeetingHall.RampStart, rail, MeetingHall.RampWidth - half), new Vector3(side, rail, MeetingHall.RampWidth - half), MeetingHall.RampCorner);
            yield return (new Vector3(ramp, rail, MeetingHall.RampWidth - ParapetThick), new Vector3(ramp, rail, RampTopFrom), Low);
            yield return (new Vector3(ramp, rail, RampTopFrom), new Vector3(ramp, turn, end + half), Low);
            yield return (new Vector3(ramp, MeetingHall.RampHeight(end + half) + rail, end + half), new Vector3(ramp, Low + rail, MeetingHall.RampEnd), Low);
        }

        static void LayParapets(HallParts parts, HallTrim strips)
        {
            foreach (var (from, to, foot) in Parapets())
            {
                var flat = Vector3.ProjectOnPlane(to - from, Vector3.up);
                var across = Vector3.Cross(Vector3.up, flat.normalized) * (ParapetThick / 2f);
                Vector3 Down(Vector3 point) => new Vector3(point.x, foot, point.z);
                var pieces = Mathf.CeilToInt(flat.magnitude / PieceLength);
                for (var piece = 0; piece < pieces; piece++)
                {
                    Vector3 left = Vector3.Lerp(from, to, piece / (float)pieces), right = Vector3.Lerp(from, to, (piece + 1f) / pieces);
                    var uv = strips.Along("oakPanel", flat.magnitude * piece / pieces, flat.magnitude * (piece + 1f) / pieces);
                    foreach (var face in new[] { across, -across })
                        parts.Trim.Patch(new[] { Down(left) + face, left + face, right + face, Down(right) + face }, face, uv);
                }
                foreach (var (end, toward) in new[] { (from, -flat), (to, flat) })
                    parts.Trim.Patch(new[] { Down(end) - across, end - across, end + across, Down(end) + across }, toward, strips.Along("oakPanel", 0f, ParapetThick));
                Beam(parts.Trim, strips, "walnut", from + Vector3.up * (CapHeight / 2f), to + Vector3.up * (CapHeight / 2f), ParapetThick + 2f * CapOverhang, CapHeight);
            }
        }

        // A closed bar, `width` across and `height` up.
        static void Beam(MeshDraft draft, HallTrim strips, string strip, Vector3 from, Vector3 to, float width, float height)
        {
            var length = (to - from).magnitude;
            draft.Placement = Matrix4x4.TRS((from + to) / 2f, Quaternion.LookRotation(to - from), Vector3.one);
            var along = strips.Along(strip, 0f, length, 0.1f, 0.9f);
            var end = strips.Along(strip, 0f, width, 0.1f, 0.9f);
            foreach (var normal in new[] { Vector3.up, Vector3.down }) draft.Face(normal * (height / 2f), normal, Vector3.right, length, width, along);
            foreach (var normal in new[] { Vector3.left, Vector3.right }) draft.Face(normal * (width / 2f), normal, Vector3.up, length, height, along);
            foreach (var normal in new[] { Vector3.back, Vector3.forward }) draft.Face(normal * (length / 2f), normal, Vector3.up, width, height, end);
            draft.Placement = Matrix4x4.identity;
        }

        static void Walls(HallParts parts, HallTrim strips, HallParts.Hole wayIn)
        {
            float width = 2f * Side, corner = MeetingHall.RampCorner;
            float SouthFoot(float z) => z < MeetingHall.RampWidth ? corner : MeetingHall.RampHeight(z);
            SideWall(parts, strips, new Vector3(Side, 0f, 0f), Vector3.forward, width, along => Mathf.Clamp(EntryFoot(Side - along), corner, 0f),
                new[] { Side - MeetingHall.RampSide, Side - MeetingHall.RampStart }, wayIn);
            SideWall(parts, strips, new Vector3(-Side, 0f, 0f), Vector3.right, Depth, along => along > MeetingHall.TerraceEnd ? Low : 0f, new[] { MeetingHall.TerraceEnd });
            SideWall(parts, strips, new Vector3(Side, 0f, Depth), Vector3.left, Depth, along => SouthFoot(Depth - along), new[] { Depth - MeetingHall.RampEnd, Depth - MeetingHall.RampWidth });
            ScreenWall(parts, strips);
            Casing(parts, strips, wayIn);

            float EntryFoot(float x) => -(x - MeetingHall.RampStart) * MeetingHall.RampSlope;
        }

        // Oak panels down to the floor, slats over them, a line of light along their top and plaster above.
        static void SideWall(HallParts parts, HallTrim strips, Vector3 start, Vector3 normal, float length, Func<float, float> footAt, float[] bends, params HallParts.Hole[] holes)
        {
            const float ledge = 0.05f, line = 0.03f;
            var right = ShellParts.RightOf(normal);
            Vector3 At(float along, float up, float proud) => start + right * along + Vector3.up * up + normal * proud;
            var cuts = ShellParts.Steps(length, PieceLength).Concat(bends).Concat(holes.SelectMany(hole => new[] { hole.From, hole.To })).Distinct().OrderBy(cut => cut).ToArray();
            for (var index = 0; index < cuts.Length - 1; index++)
            {
                float from = cuts[index], to = cuts[index + 1];
                if (to - from < 0.001f) continue;
                // A little inside the piece, as the floor may drop at its very edge.
                float leftFoot = footAt(from + 0.001f), rightFoot = footAt(to - 0.001f);
                var open = holes.Any(hole => hole.Covers((from + to) / 2f, 1f));
                void Panel(string strip, float leftLow, float rightLow, float high, float proud) => parts.Trim.Patch(
                    new[] { At(from, leftLow, proud), At(from, high, proud), At(to, high, proud), At(to, rightLow, proud) }, normal, strips.Along(strip, from, to));
                if (!open)
                {
                    if (leftFoot < -0.001f || rightFoot < -0.001f) Panel("oakPanel", leftFoot, rightFoot, 0f, PanelProud);
                    Panel("slats", 0f, 0f, SlatTop, PanelProud);
                    parts.Trim.Patch(new[] { At(from, SlatTop, 0f), At(from, SlatTop, PanelProud), At(to, SlatTop, PanelProud), At(to, SlatTop, 0f) }, Vector3.up, strips.Along("oak", from, to));
                }
                Panel("plaster", SlatTop, SlatTop, Ceiling, 0f);
            }
            // The light lies on the panels' top edge, so its cap runs over the way in as one line.
            const float cap = PanelProud + ledge;
            // The long walls' caps end at the entrance wall's, so no two lie in one plane in a corner.
            var isEntrance = normal == Vector3.forward;
            float capFrom = !isEntrance && start.z < 0.01f ? cap : 0f, capTo = !isEntrance && start.z > 0.01f ? length - cap : length;
            Beam(parts.Trim, strips, "oak", At(capFrom, SlatTop + 0.02f, cap / 2f), At(capTo, SlatTop + 0.02f, cap / 2f), cap, 0.04f);
            parts.Common.Lamps.Patch(new[] { At(0f, SlatTop + 0.04f, line), At(0f, SlatTop + 0.04f + line, line), At(length, SlatTop + 0.04f + line, line), At(length, SlatTop + 0.04f, line) }, normal, new Rect(0f, 0f, 1f, 1f));
            parts.Common.Lamps.Patch(new[] { At(0f, SlatTop + 0.04f + line, 0f), At(0f, SlatTop + 0.04f + line, line), At(length, SlatTop + 0.04f + line, line), At(length, SlatTop + 0.04f + line, 0f) }, Vector3.up, new Rect(0f, 0f, 1f, 1f));
            // Clear of the walls at either end, or the last lamp lights them as a dot.
            for (var along = TheatreLights.GlowClear; along < length - TheatreLights.GlowClear + 0.01f; along += TheatreLights.GlowSpacing) parts.SoftLights.Add(TheatreLights.WallGlow(At(along, SlatTop + 0.25f, 0.3f)));
        }

        static void ScreenWall(HallParts parts, HallTrim strips)
        {
            var layers = new[] { Low, Low + 4f, Low + 8f, Ceiling };
            for (var layer = 0; layer < layers.Length - 1; layer++)
            {
                float low = layers[layer], high = layers[layer + 1];
                Piece("slats", -Side, -WalnutHalf, low, high, PanelProud);
                Piece("walnutPanel", -WalnutHalf, 0f, low, high, 0f);
                Piece("walnutPanel", 0f, WalnutHalf, low, high, 0f);
                Piece("slats", WalnutHalf, Side, low, high, PanelProud);
            }
            foreach (var side in new[] { -1f, 1f })
                parts.Trim.Patch(new[] { new Vector3(side * WalnutHalf, Low, Depth - PanelProud), new Vector3(side * WalnutHalf, Ceiling, Depth - PanelProud), new Vector3(side * WalnutHalf, Ceiling, Depth), new Vector3(side * WalnutHalf, Low, Depth) },
                    Vector3.left * side, strips.Along("oakPanel", 0.1f, 0.1f + PanelProud));
            var frame = strips.Along("black", 0f, 1f, 0.2f, 0.8f);
            parts.Trim.ChamferedBox(new Vector3(0f, Low + MeetingHall.ScreenFoot + MeetingHall.ScreenSize.y / 2f, Depth - MeetingHall.BackingDepth / 2f),
                new Vector3(MeetingHall.ScreenSize.x + 0.3f, MeetingHall.ScreenSize.y + 0.3f, MeetingHall.BackingDepth), 0.01f, (_, __) => frame);

            void Piece(string strip, float from, float to, float low, float high, float proud) => parts.Trim.Face(
                new Vector3((from + to) / 2f, (low + high) / 2f, Depth - proud), Vector3.back, Vector3.up, to - from, high - low, strips.Along(strip, from, to, 0.02f, 0.98f));
        }

        // Oak over the room's half of the steel frame round the way in.
        static void Casing(HallParts parts, HallTrim strips, HallParts.Hole wayIn)
        {
            const float lap = 0.055f, behind = 0.1f, proud = 0.08f, width = 0.24f;
            var half = (wayIn.To - wayIn.From) / 2f;
            var depth = behind + proud;
            var middle = (proud - behind) / 2f;
            foreach (var side in new[] { -1f, 1f })
                Box(new Vector3(side * (half - lap + width / 2f), (SlatTop - 0.005f) / 2f, middle), new Vector3(width, SlatTop - 0.005f, depth));
            var foot = wayIn.High - lap;
            Box(new Vector3(0f, (foot + SlatTop - 0.005f) / 2f, middle), new Vector3(2f * (half - lap), SlatTop - 0.005f - foot, depth));

            void Box(Vector3 centre, Vector3 size) => parts.Trim.Box(centre, size, (_, face) => strips.Along("oak", 0f, face.x, 0.1f, 0.9f));
        }

        static void CeilingAndBaffles(HallParts parts, HallTrim strips)
        {
            const float strip = 2f;
            for (var x = -Side; x < Side - 0.01f; x += strip)
                for (var z = 0f; z < Depth - 0.01f; z += PieceLength * 2f)
                    parts.Trim.Face(new Vector3(x + strip / 2f, Ceiling, z + PieceLength), Vector3.down, Vector3.left, PieceLength * 2f, strip, strips.Along("ceiling", z, z + PieceLength * 2f));
            parts.Common.Solid(ColliderRole.Wall, new Vector3(0f, Ceiling + 0.25f, Depth / 2f), Quaternion.identity, new Vector3(2f * Side, 0.5f, Depth));

            var lit = false;
            for (var radius = FirstBaffle; radius < LastBaffle; radius += BaffleSpacing, lit = !lit)
            {
                const float wallClear = 0.35f;
                var end = Mathf.Min(84f, Mathf.Asin(Mathf.Min(1f, (Side - wallClear) / radius)) * Mathf.Rad2Deg);
                ArcMeshes.Bent(parts.Trim, new Vector2(radius, radius + BaffleThick), new Vector2(BaffleFoot, BaffleFoot + BaffleHeight), new Vector2(-end, end), (from, to) => strips.Along("oak", from, to));
                if (!lit) continue;
                var lamp = radius + (BaffleThick - LampWidth) / 2f;
                ArcMeshes.Bent(parts.Common.Lamps, new Vector2(lamp, lamp + LampWidth), new Vector2(BaffleFoot - LampDrop, BaffleFoot - 0.0005f), new Vector2(-end * 0.92f, end * 0.92f), (_, __) => new Rect(0f, 0f, 1f, 1f));
                var spots = Mathf.CeilToInt(2f * end * 0.92f * Mathf.Deg2Rad * radius / TheatreLights.LampSpacing);
                for (var spot = 0; spot < spots; spot++)
                {
                    var hung = MeetingHall.Spot(Mathf.Lerp(-end, end, (spot + 0.5f) / spots) * 0.92f, lamp + LampWidth / 2f, BaffleFoot - LampDrop - 0.03f);
                    parts.SoftLights.Add(TheatreLights.CeilingLamp(hung, Side - Mathf.Abs(hung.x)));
                }
            }
            foreach (var x in new[] { -3f, 0f, 3f }) parts.SoftLights.Add(TheatreLights.OnSpeaker(new Vector3(x, BaffleFoot - 0.1f, 23.5f)));
            const float washOut = 2f;
            for (var x = -Side + TheatreLights.WashClear; x < Side - TheatreLights.WashClear + 0.01f; x += TheatreLights.WashSpacing) parts.SoftLights.Add(TheatreLights.OnScreenWall(new Vector3(x, Ceiling - 0.3f, Depth - washOut)));
            foreach (var spot in BrandMarks.GlowOverScreen(TheatreLights.MarkSpacing, TheatreLights.MarkGlowOut)) parts.SoftLights.Add(TheatreLights.MarkGlow(spot));
        }

        // The walls and the ceiling are single faces, so daylight would bake into their rims. Solid pieces behind the outer edges keep it out.
        static void StopDaylight(HallParts parts, HallTrim strips)
        {
            const float thick = 0.3f, gap = 0.01f;
            var swatch = strips.Along("ceiling", 0f, thick);
            float outside = gap + thick / 2f, over = Ceiling + outside, below = Ceiling - (thick - gap) / 2f, foot = Low - thick, columnTop = Ceiling - thick;
            foreach (var side in new[] { -1f, 1f })
            {
                Piece(new Vector3(side * Side, over, Depth / 2f), new Vector3(2f * thick, thick, Depth));
                Piece(new Vector3(side * (Side + outside), below, Depth / 2f), new Vector3(thick, thick + gap, Depth));
                Piece(new Vector3(side * (Side + outside), (foot + columnTop) / 2f, Depth), new Vector3(thick, columnTop - foot, 2f * thick));
                Piece(new Vector3(side * (Side - thick / 2f), (foot + columnTop) / 2f, Depth + outside), new Vector3(thick + 2f * gap, columnTop - foot, thick));
            }
            Piece(new Vector3(0f, over, Depth), new Vector3(2f * (Side - thick), thick, 2f * thick));
            Piece(new Vector3(0f, below, Depth + outside), new Vector3(2f * (Side + thick), thick + gap, thick));

            void Piece(Vector3 centre, Vector3 size) => parts.Trim.Box(centre, size, (_, __) => swatch);
        }
    }
}
