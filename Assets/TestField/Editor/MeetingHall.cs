using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // The lecture theatre's plan in its area's frame: curved rows round one point near the screen, each a step above the one before it.
    public static class MeetingHall
    {
        public const string Name = "Lecture hall";
        public const int Rows = 6;
        // With this step and the screen this high, a short player sees the whole screen over tall ones in every row in front.
        public const float RowStep = 0.56f, ScreenFoot = 2.2f;
        public const float Fall = (Rows - 1) * RowStep;
        public const float FirstRow = 9.5f, RowSpacing = 1.5f, TierReach = 0.75f;
        public const float AisleAngle = 13f, AisleHalf = 0.6f, RowsEnd = 38.2f;
        // Where the terraces stop and the speaker's open floor begins.
        public const float TerraceEnd = 21.3f;
        // The way down without steps: along the entrance wall from RampStart, round the corner and along the side wall, never steeper than 1 to 12.
        public const float RampSide = 13f, RampWidth = 2f, RampStart = 5f, RampSlope = 1f / 12f;
        public const float RampCorner = -(RampSide - RampStart) * RampSlope;
        public const float RampEnd = RampWidth + (Fall + RampCorner) / RampSlope;
        public const float RailHeight = 0.92f;
        public static readonly Vector3 Focus = new Vector3(0f, 0f, 28f);
        public static readonly Vector2 ScreenSize = new Vector2(12f, 6.75f);
        public const float BackingDepth = 0.05f;
        public static readonly FacilityLayout.Area Hall = FacilityLayout.Load().Single(area => area.name == Name);

        public static Rect LowFloor => Rect.MinMaxRect(-Hall.width / 2f, TerraceEnd, Hall.width / 2f, Hall.depth);

        // Rows count from the front, where row 0 stands on the speaker's floor and the last is level with the way in.
        public static float LevelOf(int row) => row * RowStep - Fall;

        public static float RowRadius(int row) => FirstRow + row * RowSpacing;

        public static float TierFront(int row) => RowRadius(row) - TierReach;

        // `angle` is measured from the middle line, looking from the focus toward the way in; positive is the ramp's side.
        public static Vector3 Spot(float angle, float radius, float height)
        {
            var turn = angle * Mathf.Deg2Rad;
            return Focus + new Vector3(Mathf.Sin(turn) * radius, height, -Mathf.Cos(turn) * radius);
        }

        // The three blocks of seats between and beside the aisles, `clearance` in from each aisle's middle line.
        public static Vector2[] Blocks(float radius, float clearance, float end)
        {
            var aside = Mathf.Asin(clearance / radius) * Mathf.Rad2Deg;
            return new[] { new Vector2(-end, -AisleAngle - aside), new Vector2(-AisleAngle + aside, AisleAngle - aside), new Vector2(AisleAngle + aside, end) };
        }

        public static float RampHeight(float along) => Mathf.Lerp(RampCorner, -Fall, Mathf.InverseLerp(RampWidth, RampEnd, along));
    }
}
