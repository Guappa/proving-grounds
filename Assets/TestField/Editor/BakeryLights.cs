using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Gives every baked light the Bakery light that matches it. Without Bakery installed the facility still builds, only unbaked.
    static class BakeryLights
    {
        const int SunSamples = 16, SkySamples = 64;
        // More samples spread over a small ball, and a quarter of the ball lies inside the lamp's housing.
        const int LampPointSamples = 1;
        const float LampCoreRadius = 0.05f;
        // Light that falls with the cosine of the angle, as a flat panel's does.
        const string PanelProfile = "Assets/TestField/Lighting/FlatPanel.ies";
        // In radians, a little over the sun's own half width (0.0047), which draws a thin post's shadow in steps: crisp where it stands, softer further out.
        const float SunSpread = 0.007f;

#if BAKERY_INCLUDED
        // Bakery joins point lights without pooling their light. Light Meshes that share a launch do pool it, so a wall gets the light
        // of the lamps behind it too.
        public static void MatchLamp(Light lamp)
        {
            var baked = MatchPoint(lamp);
            baked.projMode = BakeryPointLight.ftLightProjectionMode.IES;
            baked.iesFile = AssetDatabase.LoadMainAssetAtPath(PanelProfile);
            baked.directionMode = BakeryPointLight.Direction.NegativeY;
        }

        // Light that goes every way, for a glow along a wall.
        public static void MatchGlow(Light glow) => MatchPoint(glow).projMode = BakeryPointLight.ftLightProjectionMode.Omni;

        // A round pool along the light's own forward: `wide` is the whole cone in degrees, `full` the share of it, in percent, before the light fades.
        public static void MatchSpot(Light spot, float wide, float full)
        {
            var baked = MatchPoint(spot);
            baked.projMode = BakeryPointLight.ftLightProjectionMode.Cone;
            baked.directionMode = BakeryPointLight.Direction.PositiveZ;
            (baked.angle, baked.innerAngle) = (wide, full);
        }

        static BakeryPointLight MatchPoint(Light lamp)
        {
            var baked = Matching<BakeryPointLight>(lamp.gameObject);
            baked.color = lamp.color;
            baked.intensity = lamp.intensity;
            baked.cutoff = lamp.range;
            baked.realisticFalloff = true;
            baked.falloffMinRadius = LampCoreRadius;
            baked.shadowSpread = 0f;
            baked.samples = LampPointSamples;
            baked.legacySampling = false;
            baked.UID = IdOf(lamp.gameObject);
            return baked;
        }

        public static void MatchSun(Light sun)
        {
            var baked = Matching<BakeryDirectLight>(sun.gameObject);
            baked.color = sun.color;
            baked.intensity = sun.intensity;
            baked.shadowSpread = SunSpread;
            baked.samples = SunSamples;
            baked.UID = IdOf(sun.gameObject);
        }

        public static void PlaceSky(GameObject holder, Color colour)
        {
            var baked = Matching<BakerySkyLight>(holder);
            baked.color = colour;
            baked.intensity = 1f;
            baked.samples = SkySamples;
            baked.UID = IdOf(holder);
        }

        static T Matching<T>(GameObject holder) where T : Component
        {
            var found = holder.GetComponent<T>();
            return found != null ? found : holder.AddComponent<T>();
        }

        // Bakery gives a light without an id a random one later, which the ledger would read as someone's edit.
        static int IdOf(GameObject holder) => Animator.StringToHash(holder.transform.root.name + "/" + holder.name);
#else
        public static void MatchLamp(Light lamp) { }

        public static void MatchGlow(Light glow) { }

        public static void MatchSpot(Light spot, float wide, float full) { }

        public static void MatchSun(Light sun) { }

        public static void PlaceSky(GameObject holder, Color colour) { }
#endif
    }
}
