using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // The gun wall's own lamps, all baked: three that wash the wall and its boards, a spot over each gun and a line of light on the header.
    static class GunWallLamps
    {
        const string Name = "Lamps";
        // Above the hanging signs, so the rail never comes before one for a player on the floor.
        const float RailX = -10.3f, RailHeight = 5.95f, RailDeep = 0.08f, RailWide = 0.06f, StayRise = 0.6f, StayRadius = 0.012f;
        static readonly Vector2 RailAlong = new Vector2(-6.5f, 0.5f);
        static readonly float[] Arms = { -6.35f, -4.3f, -1.7f, 0.35f }, Washers = { -5.55f, -3f, -0.45f };
        const float WashLength = 1.3f, WashWide = 0.16f, WashDeep = 0.07f, Rim = 0.025f, Proud = 0.008f, WashAimHeight = 1.7f, WashStrength = 14f, WashReach = 14f;
        // Fades out toward the rail: a lamp's plain light burns the wall white where it hangs closest.
        const float WashAngle = 94f, WashFull = 5f;
        const int WashPoints = 3;
        const float HeadRadius = 0.06f, HeadLong = 0.2f, SpotStrength = 50f, SpotReach = 9f, SpotWide = 24f, SpotFull = 40f, GunHeight = 1.1f;
        const float LineTall = 0.03f, LineDeep = 0.026f, LineStrength = 0.04f, LineReach = 4f, LineSpacing = 0.2f;
        // Before the board and over it, or the glow is a hot stripe right at the wall.
        const float GlowOut = 0.1f, GlowOver = 0.16f;
        static readonly Color Warm = new Color(1f, 0.8f, 0.42f);
        static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f);

        [MenuItem("Tools/Test Field/Experiments/Build Gun Wall Lamps")]
        static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            var root = scene.GetRootGameObjects().First(item => item.name == GunWall.RootName).transform;
            var old = root.Find(Name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Add(root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void Add(Transform root)
        {
            var holder = ExperimentParts.Child(root, Name, Vector3.zero).transform;
            var steel = new MeshDraft();
            steel.StartMetal();
            var glass = new MeshDraft();
            Frame(steel);
            foreach (var along in Washers) Washer(holder, steel, glass, along);
            foreach (var gun in new[] { GunWall.PhaserSpot, GunWall.ResizerSpot }) Spot(holder, steel, glass, gun);
            ExperimentParts.Part(holder, "GunWallLampSteel", steel, FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Part(holder, "GunWallLampGlass", glass, FacilityBuilder.LampMaterial(), false);
            HeaderLine(holder);
            Probes(holder);
        }

        static Rect Dark => ControlMeshes.Paint("steelDark");

        // A rail before the wall on arms, each held up by a stay.
        static void Frame(MeshDraft steel)
        {
            const float arm = 0.05f, plateThick = 0.02f, bite = 0.004f;
            var wall = FacilityLayout.HallWest;
            steel.ChamferedBox(new Vector3(RailX, RailHeight, (RailAlong.x + RailAlong.y) / 2f), new Vector3(RailWide, RailDeep, RailAlong.y - RailAlong.x), 0.004f, (_, __) => Dark);
            foreach (var along in Arms)
            {
                var end = RailX - RailWide / 2f + bite;
                steel.Box(new Vector3((wall + end) / 2f, RailHeight, along), new Vector3(end - wall, arm, arm), (_, __) => Dark);
                steel.ChamferedBox(new Vector3(wall + plateThick / 2f - bite, RailHeight + StayRise / 2f, along), new Vector3(plateThick, StayRise + 0.2f, 0.12f), 0.004f, (_, __) => Dark);
                steel.Rod(new Vector3(wall + plateThick / 2f, RailHeight + StayRise, along), new Vector3(RailX - 0.1f, RailHeight + arm / 2f - bite, along), StayRadius, 8, Dark);
            }
        }

        // A closed housing under the rail, turned toward the boards, its panel just proud of the rim.
        static void Washer(Transform holder, MeshDraft steel, MeshDraft glass, float along)
        {
            var top = new Vector3(RailX, RailHeight - RailDeep / 2f, along);
            var middle = top + Vector3.down * 0.09f;
            var aim = Quaternion.FromToRotation(Vector3.down, new Vector3(FacilityLayout.HallWest, WashAimHeight, along) - middle);
            foreach (var side in new[] { -0.4f, 0.4f })
                steel.Box(top + new Vector3(0f, -0.03f, side), new Vector3(0.03f, 0.09f, 0.05f), (_, __) => Dark);
            var place = Matrix4x4.TRS(middle, aim, Vector3.one);
            steel.Placement = place;
            steel.ChamferedBox(Vector3.zero, new Vector3(WashWide, WashDeep, WashLength), 0.005f, (_, __) => Dark);
            steel.Placement = Matrix4x4.identity;
            glass.Placement = place;
            float width = WashWide - 2f * Rim, length = WashLength - 2f * Rim, foot = -WashDeep / 2f;
            glass.Face(new Vector3(0f, foot - Proud, 0f), Vector3.down, Vector3.forward, width, length, Whole);
            foreach (var side in new[] { -1f, 1f })
            {
                glass.Face(new Vector3(side * width / 2f, foot - Proud / 2f, 0f), Vector3.right * side, Vector3.up, length, Proud, Whole);
                glass.Face(new Vector3(0f, foot - Proud / 2f, side * length / 2f), Vector3.forward * side, Vector3.up, width, Proud, Whole);
            }
            glass.Placement = Matrix4x4.identity;
            for (var point = 0; point < WashPoints; point++)
            {
                var spot = place.MultiplyPoint3x4(new Vector3(0f, foot - Proud - 0.02f, length * ((point + 0.5f) / WashPoints - 0.5f)));
                var light = FacilityBuilder.BakedLight(holder, $"Wash {along} point {point + 1}", spot, FacilityBuilder.LampColour, WashStrength / WashPoints, WashReach);
                light.transform.localRotation = aim * Quaternion.LookRotation(Vector3.down, Vector3.forward);
                BakeryLights.MatchSpot(light, WashAngle, WashFull);
            }
        }

        static void Spot(Transform holder, MeshDraft steel, MeshDraft glass, Vector3 gun)
        {
            const float shade = 0.03f;
            var top = new Vector3(RailX, RailHeight - RailDeep / 2f, gun.z);
            var back = top + Vector3.down * 0.04f;
            var aim = (gun + Vector3.up * GunHeight - back).normalized;
            var front = back + aim * HeadLong;
            steel.Box(top + Vector3.down * 0.02f, new Vector3(0.03f, 0.08f, 0.03f), (_, __) => Dark);
            steel.Rod(back, front, HeadRadius, 20, Dark);
            var turn = Quaternion.LookRotation(aim);
            var face = front + aim * 0.002f;
            glass.Fan(face, aim, Enumerable.Range(0, 20).Select(step => face + turn * (Quaternion.Euler(0f, 0f, step * 18f) * Vector3.up) * (HeadRadius - 0.01f)).ToArray(), _ => Whole.center);
            var light = FacilityBuilder.BakedLight(holder, $"Spot {gun.z}", front + aim * shade, FacilityBuilder.LampColour, SpotStrength, SpotReach);
            light.transform.localRotation = turn;
            BakeryLights.MatchSpot(light, SpotWide, SpotFull);
        }

        // Along the header's top front edge, where the walkway and the spawn side see it; its glow lies on the wall above.
        static void HeaderLine(Transform holder)
        {
            var size = GunWall.HeaderSize;
            var front = FacilityLayout.HallWest + BoardMeshes.HousingDepth;
            var middle = new Vector3(front - 0.004f - LineDeep / 2f, GunWall.HeaderMiddle + size.y / 2f + LineTall / 2f - 0.002f, GunWall.Middle);
            var line = new MeshDraft();
            line.Box(middle, new Vector3(LineDeep, LineTall, size.x - 0.06f), (_, __) => Whole);
            ExperimentParts.Part(holder, "GunWallHeaderLine", line, ControlParts.GlowMaterial(), false);
            var count = Mathf.RoundToInt(size.x / LineSpacing);
            for (var point = 0; point < count; point++)
            {
                var spot = middle + new Vector3(GlowOut, GlowOver, size.x * ((point + 0.5f) / count - 0.5f));
                BakeryLights.MatchGlow(FacilityBuilder.BakedLight(holder, $"Header glow {point + 1}", spot, Warm, LineStrength, LineReach));
            }
        }

        // The guns and whoever holds one take their light from probes: some in each pool of light and some just outside it.
        static void Probes(Transform holder)
        {
            var group = ExperimentParts.Child(holder, "Lamp probes", Vector3.zero).AddComponent<LightProbeGroup>();
            var pools = from gun in new[] { GunWall.PhaserSpot, GunWall.ResizerSpot }
                from aside in new[] { new Vector2(0.4f, 0f), new Vector2(-0.4f, 0f), new Vector2(0f, 0.35f), new Vector2(0f, -0.35f) }
                from height in new[] { 0.15f, 1.2f, 2f } select gun + new Vector3(aside.x, height, aside.y);
            var edges = from along in new[] { -5.6f, GunWall.Middle, -0.4f } from outward in new[] { 0.35f, 2.4f } from height in new[] { 0.15f, 1.2f, 2f }
                select new Vector3(FacilityLayout.HallWest + outward, height, along);
            group.probePositions = pools.Concat(edges).ToArray();
        }
    }
}
