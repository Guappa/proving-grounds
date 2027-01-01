using UnityEngine;

namespace TestField.Building
{
    // How high the land lies at any spot: level along the building and a little up its walls, rolling further out, then hills that fall away behind their crest.
    static class LandShape
    {
        public const float Foot = 0.04f, Lowest = -3f, Reach = 700f;
        const float LevelWithin = 2f, RollingFrom = 22f, HillsFrom = 20f, CrestAt = 300f, HillRise = 62f;
        public static readonly Rect Plot = Rect.MinMaxRect(-70f, -100f, 106f, 149f);

        // Kept, because it is asked for millions of times and comes from a file.
        static readonly Rect[] Building = SiteMeshes.Footprints();

        public static float FromBuilding(float x, float z) => FromAny(Building, x, z);

        public static float FromHalls(float x, float z) => FromAny(FacilityPlan.Halls, x, z);

        static float FromAny(Rect[] rects, float x, float z)
        {
            var nearest = float.MaxValue;
            foreach (var rect in rects)
            {
                var aside = Mathf.Max(rect.xMin - x, x - rect.xMax, 0f);
                var along = Mathf.Max(rect.yMin - z, z - rect.yMax, 0f);
                nearest = Mathf.Min(nearest, aside * aside + along * along);
            }
            return Mathf.Sqrt(nearest);
        }

        public static float Height(float x, float z)
        {
            var away = FromBuilding(x, z);
            var rolling = Smooth(LevelWithin, RollingFrom, away) * (0.9f * Wave(x, z, 0.035f, 3f) + 0.35f * Wave(x, z, 0.09f, 17f));
            var lift = 0.75f + 0.55f * Wave(x, z, 0.0085f, 31f) + 0.16f * Wave(x, z, 0.024f, 53f);
            var hills = HillRise * Mathf.Pow(Smooth(HillsFrom, CrestAt, away), 1.4f) * Mathf.Max(0.2f, lift);
            var behind = 1f - Smooth(310f, 560f, away);
            return Mathf.Max(Lowest, Foot + rolling + hills * behind);
        }

        public static Vector3 OnLand(float x, float z) => new Vector3(x, Height(x, z), z);

        public static Vector3 Normal(float x, float z)
        {
            var step = 0.5f + 0.012f * FromBuilding(x, z);
            return new Vector3(Height(x - step, z) - Height(x + step, z), 2f * step, Height(x, z - step) - Height(x, z + step)).normalized;
        }

        // Perlin noise around zero, from about -1 to 1.
        public static float Wave(float x, float z, float often, float shift) => Mathf.PerlinNoise(x * often + 100f + shift, z * often + 100f - shift) * 2f - 1f;

        public static float Smooth(float from, float to, float value)
        {
            var share = Mathf.Clamp01((value - from) / (to - from));
            return share * share * (3f - 2f * share);
        }

        public static float Roll(System.Random dice, float from, float to) => Mathf.Lerp(from, to, (float)dice.NextDouble());
    }
}
