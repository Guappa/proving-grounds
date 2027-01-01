using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // Curved pieces round the lecture theatre's focus. Everything bends at the same angles, so neighbours share every corner.
    static class ArcMeshes
    {
        const float CellAngle = 2.5f, Widest = 80f;

        // Keeps what lies on the near side: Normal · point <= Limit.
        public struct Cut { public Vector3 Normal; public float Limit; }

        public static Cut Below(Vector3 axis, float limit) => new Cut { Normal = axis, Limit = limit };

        public static Cut Above(Vector3 axis, float limit) => new Cut { Normal = -axis, Limit = -limit };

        // To one side of an aisle's middle line, `offset` metres from it.
        public static Vector3 AisleAcross(float angle) => new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));

        public static Cut AisleSide(float angle, float side, float offset)
        {
            var across = AisleAcross(angle) * side;
            return new Cut { Normal = across, Limit = Vector3.Dot(MeetingHall.Focus, across) + offset };
        }

        static IEnumerable<float> Angles() => Enumerable.Range(0, Mathf.RoundToInt(2f * Widest / CellAngle)).Select(index => index * CellAngle - Widest);

        // A flat ring at one height, cut to shape.
        public static void Ring(MeshDraft draft, float inner, float outer, float height, Func<Vector3, Vector2> uvOf, params Cut[] cuts)
        {
            foreach (var angle in Angles())
                Piece(draft, new[] { MeetingHall.Spot(angle, inner, height), MeetingHall.Spot(angle, outer, height), MeetingHall.Spot(angle + CellAngle, outer, height), MeetingHall.Spot(angle + CellAngle, inner, height) }, Vector3.up, uvOf, cuts);
        }

        // An upright band facing the focus.
        public static void Band(MeshDraft draft, float radius, float low, float high, Func<float, float, Vector2> uvOf, params Cut[] cuts)
        {
            foreach (var angle in Angles())
            {
                Vector3 left = MeetingHall.Spot(angle, radius, 0f), right = MeetingHall.Spot(angle + CellAngle, radius, 0f);
                var along = (right - left).normalized;
                var start = angle * Mathf.Deg2Rad * radius;
                Piece(draft, new[] { left + Vector3.up * low, left + Vector3.up * high, right + Vector3.up * high, right + Vector3.up * low }, (MeetingHall.Focus - (left + right) / 2f).normalized,
                    point => uvOf(start + Vector3.Dot(point - left, along), point.y), cuts);
            }
        }

        static void Piece(MeshDraft draft, Vector3[] outline, Vector3 normal, Func<Vector3, Vector2> uvOf, Cut[] cuts)
        {
            foreach (var cut in cuts) outline = Trimmed(outline, cut);
            outline = outline.Where((point, index) => (point - outline[(index + 1) % outline.Length]).sqrMagnitude > 1e-8f).ToArray();
            if (outline.Length < 3) return;
            draft.Fan(outline.Aggregate((sum, point) => sum + point) / outline.Length, normal, outline, uvOf);
        }

        static Vector3[] Trimmed(Vector3[] outline, Cut cut)
        {
            var kept = new List<Vector3>();
            for (var index = 0; index < outline.Length; index++)
            {
                Vector3 from = outline[index], to = outline[(index + 1) % outline.Length];
                float before = Vector3.Dot(from, cut.Normal) - cut.Limit, after = Vector3.Dot(to, cut.Normal) - cut.Limit;
                if (before <= 0f) kept.Add(from);
                if (before * after < 0f) kept.Add(Vector3.Lerp(from, to, before / (before - after)));
            }
            return kept.ToArray();
        }

        // Where the bent edge at `radius` crosses the line `across · point = limit`.
        public static Vector3 Crossing(float radius, Vector3 across, float limit)
        {
            foreach (var angle in Angles())
            {
                Vector3 from = MeetingHall.Spot(angle, radius, 0f), to = MeetingHall.Spot(angle + CellAngle, radius, 0f);
                float before = Vector3.Dot(from, across) - limit, after = Vector3.Dot(to, across) - limit;
                if (before * after <= 0f) return Vector3.Lerp(from, to, before / (before - after));
            }
            throw new InvalidOperationException($"The arc at radius {radius} never reaches the line; check the aisle's angle and width in MeetingHall.cs.");
        }

        // A closed bar bent round the focus between two radii, two heights and two angles; the texture runs along it.
        public static void Bent(MeshDraft draft, Vector2 radii, Vector2 heights, Vector2 angles, Func<float, float, Rect> uvOf)
        {
            var steps = Mathf.Max(1, Mathf.CeilToInt((angles.y - angles.x) / CellAngle));
            float At(int step) => Mathf.Lerp(angles.x, angles.y, step / (float)steps);
            for (var step = 0; step < steps; step++)
            {
                float from = At(step), to = At(step + 1);
                var uv = uvOf(from * Mathf.Deg2Rad * radii.y, to * Mathf.Deg2Rad * radii.y);
                var towardFocus = MeetingHall.Focus - MeetingHall.Spot((from + to) / 2f, 1f, 0f);
                Quad(radii.x, heights.x, radii.x, heights.y, towardFocus);
                Quad(radii.y, heights.x, radii.y, heights.y, -towardFocus);
                Quad(radii.x, heights.y, radii.y, heights.y, Vector3.up);
                Quad(radii.x, heights.x, radii.y, heights.x, Vector3.down);

                void Quad(float firstRadius, float firstHeight, float secondRadius, float secondHeight, Vector3 toward) => draft.Patch(new[]
                {
                    MeetingHall.Spot(from, firstRadius, firstHeight), MeetingHall.Spot(from, secondRadius, secondHeight), MeetingHall.Spot(to, secondRadius, secondHeight), MeetingHall.Spot(to, firstRadius, firstHeight),
                }, toward, uv);
            }
            foreach (var (angle, side) in new[] { (angles.x, -1f), (angles.y, 1f) })
                draft.Patch(new[] { MeetingHall.Spot(angle, radii.x, heights.x), MeetingHall.Spot(angle, radii.x, heights.y), MeetingHall.Spot(angle, radii.y, heights.y), MeetingHall.Spot(angle, radii.y, heights.x) },
                    AisleAcross(angle) * side, uvOf(0f, radii.y - radii.x));
        }
    }
}
