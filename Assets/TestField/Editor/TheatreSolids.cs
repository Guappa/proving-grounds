using System.Linq;
using AltspaceVRKit.SceneColliders;
using UnityEngine;

namespace TestField.Building
{
    // What players stand on and bump into in the lecture theatre, all of it boxes. A box may run on under a higher terrace, never over a lower one.
    static class TheatreSolids
    {
        const float Thick = 0.5f, BlockAngle = 5f, Slice = 0.25f, TreadsDeep = 0.9f, SlopeThick = 0.4f;
        static readonly float Side = MeetingHall.Hall.width / 2f, Depth = MeetingHall.Hall.depth, Low = -MeetingHall.Fall;

        public static void Lay(ShellParts parts)
        {
            Ground(parts, Rect.MinMaxRect(-Side, 0f, Side, Depth), Low);
            for (var row = 1; row < MeetingHall.Rows; row++) Terrace(parts, row);
            foreach (var angle in new[] { -MeetingHall.AisleAngle, MeetingHall.AisleAngle }) Stairs(parts, angle);
            StandingRoom(parts);
            Ramp(parts);
            foreach (var (from, to, foot) in TheatreShell.Parapets()) Parapet(parts, from, to, foot);
        }

        static void Ground(ShellParts parts, Rect area, float level) =>
            parts.Solid(ColliderRole.Floor, new Vector3(area.center.x, level - Thick / 2f, area.center.y), Quaternion.identity, new Vector3(area.width, Thick, area.height));

        static void Terrace(ShellParts parts, int row)
        {
            float front = MeetingHall.TierFront(row), level = MeetingHall.LevelOf(row), half = MeetingHall.AisleHalf;
            const float farthest = 75f;
            foreach (var block in MeetingHall.Blocks(front + TreadsDeep / 2f, half, farthest)) Arc(parts, block, front, TreadsDeep, level);
            // Runs on under the next terrace's front, whose aisles are cut open.
            Arc(parts, new Vector2(-farthest, farthest), front + TreadsDeep, MeetingHall.RowSpacing, level);
            foreach (var side in new[] { -1f, 1f }) FillToWall(parts, front, level, side);
        }

        static void Arc(ShellParts parts, Vector2 angles, float inner, float deep, float level)
        {
            var count = Mathf.CeilToInt((angles.y - angles.x) / BlockAngle);
            var step = (angles.y - angles.x) / count;
            var width = 2f * (inner + deep) * Mathf.Tan(step / 2f * Mathf.Deg2Rad);
            for (var index = 0; index < count; index++)
            {
                var angle = angles.x + (index + 0.5f) * step;
                if (!Fits(angle, inner, deep, width)) continue;
                parts.Solid(ColliderRole.Floor, MeetingHall.Spot(angle, inner + deep / 2f, level - Thick / 2f), Quaternion.Euler(0f, -angle, 0f), new Vector3(width, Thick, deep));
            }
        }

        // Boxes that would reach into the ramp, the speaker's floor or the wall are left out, and straight slices fill in for them.
        static bool Fits(float angle, float inner, float deep, float width)
        {
            var across = ArcMeshes.AisleAcross(angle) * (width / 2f);
            return new[] { inner, inner + deep }.SelectMany(radius => new[] { MeetingHall.Spot(angle, radius, 0f) - across, MeetingHall.Spot(angle, radius, 0f) + across })
                .All(corner => corner.x > -Side && corner.x < MeetingHall.RampSide && corner.z < MeetingHall.TerraceEnd);
        }

        static void FillToWall(ShellParts parts, float front, float level, float side)
        {
            var wall = side < 0f ? Side : MeetingHall.RampSide;
            var last = Enumerable.Range(0, 80).Last(angle => Fits(angle, front, TreadsDeep + MeetingHall.RowSpacing, (front + TreadsDeep) * BlockAngle * Mathf.Deg2Rad));
            for (var x = MeetingHall.Spot(last, front, 0f).x - 0.3f; x < wall - 0.01f; x += Slice)
            {
                var width = Mathf.Min(Slice, wall - x);
                Slab(parts, x, width, side, front, level);
            }
        }

        // A straight slice from the back of the room to the arc at `front`, never past it.
        static void Slab(ShellParts parts, float x, float width, float side, float front, float level)
        {
            var end = Mathf.Min(MeetingHall.TerraceEnd, MeetingHall.Focus.z - Mathf.Sqrt(Mathf.Max(0f, front * front - x * x)));
            var start = Mathf.Min(MeetingHall.RampWidth, end - 0.1f);
            var middle = side * (x + width / 2f);
            Ground(parts, Rect.MinMaxRect(middle - width / 2f, start, middle + width / 2f, end), level);
        }

        static void StandingRoom(ShellParts parts)
        {
            var back = MeetingHall.TierFront(MeetingHall.Rows - 1) + TreadsDeep;
            Ground(parts, Rect.MinMaxRect(-Side, 0f, MeetingHall.RampStart, MeetingHall.RampWidth), 0f);
            // Up to where the innermost ring of boxes has already taken over.
            foreach (var side in new[] { -1f, 1f })
                for (var x = 0f; x < 12f; x += 1f) Slab(parts, x, 1f, side, back, 0f);
        }

        static void Stairs(ShellParts parts, float angle)
        {
            const float ahead = 0.3f;
            for (var row = 1; row < MeetingHall.Rows; row++)
            {
                var front = MeetingHall.TierFront(row);
                Slope(parts, MeetingHall.Spot(angle, front - ahead, MeetingHall.LevelOf(row - 1)), MeetingHall.Spot(angle, front + TreadsDeep, MeetingHall.LevelOf(row)), 2f * MeetingHall.AisleHalf);
            }
        }

        static void Slope(ShellParts parts, Vector3 low, Vector3 high, float width)
        {
            var turn = Quaternion.LookRotation(high - low);
            parts.Solid(ColliderRole.Floor, (low + high) / 2f + turn * Vector3.down * (SlopeThick / 2f), turn, new Vector3(width, SlopeThick, (high - low).magnitude));
        }

        static void Ramp(ShellParts parts)
        {
            float width = MeetingHall.RampWidth, half = width / 2f, corner = MeetingHall.RampCorner, side = MeetingHall.RampSide;
            Slope(parts, new Vector3(side, corner, half), new Vector3(MeetingHall.RampStart, 0f, half), width);
            Ground(parts, Rect.MinMaxRect(side, 0f, side + width, width), corner);
            Slope(parts, new Vector3(side + half, Low, MeetingHall.RampEnd), new Vector3(side + half, corner, width), width);
            // The entrance wall goes on down beside the ramp.
            var behind = FacilityLayout.PartitionThickness / 2f;
            parts.Solid(ColliderRole.Wall, new Vector3((MeetingHall.RampStart + Side) / 2f, Low / 2f, -behind / 2f), Quaternion.identity, new Vector3(Side - MeetingHall.RampStart, -Low, behind));
        }

        static void Parapet(ShellParts parts, Vector3 from, Vector3 to, float foot)
        {
            const float thick = 0.12f;
            var pieces = Mathf.Approximately(from.y, to.y) ? 1 : Mathf.CeilToInt((to - from).magnitude);
            for (var piece = 0; piece < pieces; piece++)
            {
                Vector3 left = Vector3.Lerp(from, to, piece / (float)pieces), right = Vector3.Lerp(from, to, (piece + 1f) / pieces);
                var middle = (left + right) / 2f;
                var flat = Vector3.ProjectOnPlane(right - left, Vector3.up);
                parts.Solid(ColliderRole.Wall, new Vector3(middle.x, (middle.y + foot) / 2f, middle.z), Quaternion.LookRotation(flat), new Vector3(thick, middle.y - foot, flat.magnitude));
            }
        }
    }
}
