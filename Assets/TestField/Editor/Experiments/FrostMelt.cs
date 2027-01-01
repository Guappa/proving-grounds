using System.Collections.Generic;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // The water that runs off the frost gun's melting ice: one mesh of cards for PC and a lighter one for Quest, laid by FrostWater.shader along
    // the places the ice is laid along. It draws only while there is ice, and until the last spot has dried.
    public static class FrostMelt
    {
        const string ShaderName = "TestField/FrostWater", RootName = "FrostWater", WakerName = "FrostWaterWaker", Water = "water", Ice = "ice";
        const string GroundPath = "Assets/TestField/Textures/FrostGround.asset";
        // Longer than a spot takes to dry, as FrostWater.shader has it.
        const float DriesWithin = 3.5f;
        const float SeenFromPC = 30f, SeenFromQuest = 14f;

        // Cards as the shader numbers them, under the icicles and under the slab's edge between them, that many a side of each place. Quest does without the splashes and most of the edge.
        const int Drop = 0, Ring = 1, Spot = 2, Splash = 3;
        static readonly int[] UnderIciclesOnPC = { Spot, Ring, Drop, Splash }, UnderIciclesOnQuest = { Spot, Ring, Drop }, UnderEdge = { Spot, Ring, Drop };
        const int EdgeOnPC = 8, EdgeOnQuest = 2;

        // The ground under the ice.
        const int GroundSize = 512;
        const float RaysFrom = 60f, RaysReach = 90f, HighestStep = 3f, FlattestSlope = 0.6f;

        [MenuItem("Tools/Test Field/Experiments/Build Frost Water")]
        public static void Build()
        {
            var frost = GameObject.Find("AltPlayFrost");
            if (frost == null) throw new System.InvalidOperationException("No AltPlayFrost in the open scene: open TestField.unity first.");
            MapGround();
            var ribbon = frost.GetComponentsInChildren<MeshRenderer>(true).Single(item => item.name == FrostIce.Track).transform;
            foreach (var old in frost.GetComponentsInChildren<Transform>(true).Where(part => part.name == RootName || part.name == WakerName).ToArray()) Object.DestroyImmediate(old.gameObject);

            var root = ExperimentParts.Child(frost.transform, RootName, Vector3.zero);
            root.AddComponent<BSObjectId>();
            Cards(root.transform, "PC", UnderIciclesOnPC, EdgeOnPC, SeenFromPC).includeOnMobile = false;
            Cards(root.transform, "Quest", UnderIciclesOnQuest, EdgeOnQuest, SeenFromQuest).includeOnDesktop = false;
            ExperimentParts.Run(root, Drying()).Set(Ice, ribbon.gameObject);
            root.SetActive(false);

            var waker = ExperimentParts.Child(ribbon, WakerName, Vector3.zero);
            waker.AddComponent<BSObjectId>();
            ExperimentParts.Run(waker, Waking()).Set(Water, root);
            EditorSceneManager.MarkSceneDirty(frost.scene);
        }

        static BSPlatformFilter Cards(Transform root, string device, int[] underIcicles, int onEdge, float seenFrom)
        {
            var name = "FrostWater" + device;
            var part = ExperimentParts.Child(root, name, Vector3.zero);
            part.AddComponent<BSObjectId>();
            part.AddComponent<MeshFilter>().sharedMesh = SaveCards(name, underIcicles, onEdge);
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ExperimentParts.MaterialOnce(name, ShaderName, look =>
            {
                var ice = AssetDatabase.LoadAssetAtPath<Material>($"{ExperimentParts.MaterialFolder}/FrostIceTrack.mat");
                foreach (var picture in new[] { "_Detail", "_Ring", "_LightMap" }) look.SetTexture(picture, ice.GetTexture(picture));
                look.SetTexture("_View", ice.GetTexture("_InsideView"));
                look.SetTexture("_Ground", AssetDatabase.LoadAssetAtPath<Texture2D>(GroundPath));
                look.SetVector("_LightArea", ice.GetVector("_LightArea"));
                look.SetFloat("_Thickness", ice.GetFloat("_Thickness"));
                look.SetFloat("_SeenFrom", seenFrom);
            });
            (renderer.shadowCastingMode, renderer.receiveShadows) = (ShadowCastingMode.Off, false);
            (renderer.lightProbeUsage, renderer.reflectionProbeUsage) = (LightProbeUsage.Off, ReflectionProbeUsage.Off);
            return part.AddComponent<BSPlatformFilter>();
        }

        static Mesh SaveCards(string name, int[] underIcicles, int onEdge)
        {
            var icicles = FrostIce.Icicles().ToArray();
            var edge = new[] { -1f, 1f }.SelectMany(side => Enumerable.Range(0, onEdge).Select(number =>
            {
                var own = icicles.Length + 1 + number + (side > 0f ? onEdge : 0);
                return (side, share: (number + Mathf.Repeat(own * 0.618f, 1f)) / onEdge, own);
            })).ToArray();
            var spots = new List<Vector3>();
            var cards = new List<Vector4>();
            var triangles = new List<int>();
            // Every spot first, so drops and rings show on top of them.
            foreach (var kind in underIcicles)
                for (var place = 0; place < FrostIce.Places; place++)
                    foreach (var (side, share, own) in UnderEdge.Contains(kind) ? icicles.Concat(edge) : icicles)
                    {
                        var first = spots.Count;
                        foreach (var corner in new[] { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) })
                        {
                            spots.Add(new Vector3(place, share, side));
                            cards.Add(new Vector4(corner.x, corner.y, kind, own));
                        }
                        triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                    }

            var path = $"{ExperimentParts.MeshFolder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) AssetDatabase.CreateAsset(mesh = new Mesh(), path);
            mesh.Clear();
            mesh.indexFormat = spots.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(spots);
            mesh.SetUVs(0, cards);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = FrostIce.Everywhere;
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }

        static ScriptGraphAsset Waking()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/FrostWaterWaking.asset");
            writer.Flow(writer.Add(new OnEnable()).trigger, writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get(Water), true).enter);
            return writer.Save();
        }

        // Two looks apart, so a spot that began to dry just before the first is dry by the second.
        static ScriptGraphAsset Drying()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/FrostWaterDrying.asset");
            var isIce = writer.Read(typeof(GameObject), "activeInHierarchy", writer.Get(Ice));
            var first = writer.When(isIce);
            writer.Flow(Resting.Every(writer, DriesWithin), first.enter);
            var second = writer.When(isIce);
            writer.Flow(Resting.Wait(writer, first.ifFalse, DriesWithin), second.enter);
            writer.Flow(second.ifFalse, writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Read(typeof(Component), "gameObject"), false).enter);
            return writer.Save();
        }

        // How high the ground lies, so a drop knows when it lands without touching anything. Run again after changing floors or the land.
        [MenuItem("Tools/Test Field/Experiments/Map Frost Ground")]
        public static void MapGround()
        {
            var grounds = FrostIce.Grounds;
            var pool = TestBoat.Pool;
            var pixels = new Color[GroundSize * GroundSize];
            for (var index = 0; index < pixels.Length; index++)
            {
                var spot = new Vector2(Mathf.Lerp(grounds.xMin, grounds.xMax, (index % GroundSize + 0.5f) / GroundSize), Mathf.Lerp(grounds.yMin, grounds.yMax, (index / GroundSize + 0.5f) / GroundSize));
                var fromPool = spot - pool.Middle;
                if (Mathf.Abs(fromPool.x) < pool.HalfSize.x && Mathf.Abs(fromPool.y) < pool.HalfSize.y)
                {
                    pixels[index] = new Color(pool.Level, 0f, 0f, 1f);
                    continue;
                }
                var stands = Physics.RaycastAll(new Vector3(spot.x, RaysFrom, spot.y), Vector3.down, RaysReach, ~0, QueryTriggerInteraction.Ignore)
                    .Where(hit => hit.rigidbody == null && hit.normal.y > FlattestSlope && hit.transform.root.name != "Bounds").ToArray();
                if (stands.Length == 0) continue;
                var lowest = stands.Min(hit => hit.point.y);
                var ground = stands.Where(hit => hit.point.y < lowest + HighestStep).OrderByDescending(hit => hit.point.y).First();
                pixels[index] = new Color(ground.point.y, -ground.normal.x / ground.normal.y, -ground.normal.z / ground.normal.y, 0f);
            }
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(GroundPath);
            if (map == null) AssetDatabase.CreateAsset(map = new Texture2D(GroundSize, GroundSize, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point }, GroundPath);
            map.SetPixels(pixels);
            map.Apply(false, false);
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssetIfDirty(map);
        }
    }
}
