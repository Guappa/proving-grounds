using UnityEngine;

namespace TestField.Building
{
    // A baked light of its own colour. `Down` spreads as a flat lamp does; without it the light goes every way.
    public struct SoftLight
    {
        public Vector3 Spot;
        public float Strength, Reach;
        public Color Colour;
        public bool Down;
    }

    // The lecture theatre's warm light, dimmer than the test halls so the screen reads. Glow lights stand no further apart than from their wall, or they show as dots.
    static class TheatreLights
    {
        public const float LampSpacing = 1.6f, GlowSpacing = 0.3f, WashSpacing = 2f, GlowClear = 0.45f, WashClear = 3f, MarkSpacing = 0.2f, MarkGlowOut = 0.3f;
        const float LampStrength = 3.4f, GlowStrength = 0.045f, SpeakerStrength = 18f, WashStrength = 6f, LampReach = 18f, GlowReach = 5f, LeastByWall = 0.3f, FullFromWall = 8f, FullFromSide = 3f, MarkGlowStrength = 0.015f;
        static readonly Color Warm = new Color(1f, 0.96f, 0.89f);

        // Dimmer toward the entrance and side walls, where the rings hang so close that they would burn the plaster white.
        public static SoftLight CeilingLamp(Vector3 spot, float fromSide) => new SoftLight { Spot = spot, Strength = LampStrength * Mathf.Lerp(LeastByWall, 1f, Mathf.Min(spot.z / FullFromWall, fromSide / FullFromSide)), Reach = LampReach, Colour = Warm, Down = true };

        public static SoftLight OnSpeaker(Vector3 spot) => new SoftLight { Spot = spot, Strength = SpeakerStrength, Reach = LampReach, Colour = Warm, Down = true };

        public static SoftLight OnScreenWall(Vector3 spot) => new SoftLight { Spot = spot, Strength = WashStrength, Reach = LampReach, Colour = Warm, Down = true };

        public static SoftLight WallGlow(Vector3 spot) => new SoftLight { Spot = spot, Strength = GlowStrength, Reach = GlowReach, Colour = Warm };

        public static SoftLight MarkGlow(Vector3 spot) => new SoftLight { Spot = spot, Strength = MarkGlowStrength, Reach = GlowReach, Colour = Warm };
    }
}
