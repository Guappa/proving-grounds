using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Takes the still picture each hall's steel, the arrival hall's floor and each yard's vehicles reflect, from a camera in the middle of the place.
    public static class HallReflections
    {
        public const float EyeHeight = 1.7f;
        // Sharp enough for a polished floor or a mirror under the open sky, and for a mirror a player brings into a room of soft steel.
        const int PolishedFaceSize = 256, RoomFaceSize = 128;
        static readonly string[] Polished = { "Hall", "Area09Vehicles", "Area10Water" };
        const float FarthestSeen = 1000f;

        static readonly Quaternion[] FaceTurns =
        {
            Quaternion.LookRotation(Vector3.right), Quaternion.LookRotation(Vector3.left), Quaternion.LookRotation(Vector3.up, Vector3.back),
            Quaternion.LookRotation(Vector3.down, Vector3.forward), Quaternion.LookRotation(Vector3.forward), Quaternion.LookRotation(Vector3.back),
        };

        // The picture of the vehicle yard, which everything outside the halls and yards reflects.
        public const string Outdoors = "Outdoors";
        static readonly Vector3 OutdoorsSpot = new Vector3(45f, EyeHeight, 90f);

        public static string PathOf(string rootName) => $"Assets/TestField/Textures/{rootName}Reflection.exr";

        // A bake leaves its own empty pictures in the probes, and steel shot before its room's picture is back shows the sky, so every room is shot twice.
        [MenuItem("Tools/Test Field/Take Reflections")]
        public static void TakeAll()
        {
            var loose = LooseThings();
            foreach (var thing in loose) thing.forceRenderingOff = true;
            try
            {
                ShootAll();
                RoomReflections.Place();
            }
            finally
            {
                foreach (var thing in loose) thing.forceRenderingOff = false;
            }
        }

        // A picture is taken once, so anything that can move would stay in it where it stood.
        static Renderer[] LooseThings() =>
            Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(thing => !IsScenery(thing) && !GameObjectUtility.AreStaticEditorFlagsSet(thing.gameObject, StaticEditorFlags.BatchingStatic)).ToArray();

        // The sky and the land never move, though they can't be batched.
        static bool IsScenery(Renderer thing) => thing.name == FacilityBuilder.SkyName || thing.transform.root.name == LandBuilder.RootName;

        static void ShootAll()
        {
            TakeOutdoors();
            var probes = Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None);
            for (var pass = 0; pass < 2; pass++)
                foreach (var probe in probes) Take(probe);
        }

        internal static void Take(ReflectionProbe probe)
        {
            var rootName = probe.transform.root.name;
            Shoot(PathOf(rootName), probe.transform.position, Polished.Contains(rootName) ? PolishedFaceSize : RoomFaceSize);
            probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(PathOf(rootName));
            EditorUtility.SetDirty(probe);
            // An editor in the background keeps drawing the probes it had before.
            ReflectionProbe.UpdateCachedState();
        }

        static void TakeOutdoors()
        {
            Shoot(PathOf(Outdoors), OutdoorsSpot, PolishedFaceSize);
            RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Texture>(PathOf(Outdoors));
        }

        // Six views side by side in Unity's own order: right, left, up, down, front, back.
        static void Shoot(string path, Vector3 spot, int faceSize)
        {
            var holder = new GameObject("ReflectionCamera") { hideFlags = HideFlags.HideAndDontSave };
            var target = new RenderTexture(faceSize * 4, faceSize * 4, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 1 };
            var small = RenderTexture.GetTemporary(faceSize, faceSize, 0, RenderTextureFormat.ARGBHalf);
            var strip = new Texture2D(faceSize * 6, faceSize, TextureFormat.RGBAHalf, false, true);
            try
            {
                var camera = holder.AddComponent<Camera>();
                camera.fieldOfView = 90f;
                camera.aspect = 1f;
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = FarthestSeen;
                camera.allowHDR = true;
                camera.targetTexture = target;
                holder.transform.position = spot;
                for (var face = 0; face < FaceTurns.Length; face++)
                {
                    holder.transform.rotation = FaceTurns[face];
                    camera.Render();
                    Graphics.Blit(target, small);
                    RenderTexture.active = small;
                    strip.ReadPixels(new Rect(0, 0, faceSize, faceSize), face * faceSize, 0);
                }
                File.WriteAllBytes(path, strip.EncodeToEXR(Texture2D.EXRFlags.CompressZIP));
            }
            finally
            {
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(small);
                Object.DestroyImmediate(holder);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(strip);
            }
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureShape = TextureImporterShape.TextureCube;
            settings.generateCubemap = TextureImporterGenerateCubemap.FullCubemap;
            settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
            settings.seamlessCubemap = true;
            settings.mipmapEnabled = true;
            settings.filterMode = FilterMode.Trilinear;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = faceSize * 8;
            importer.SaveAndReimport();
        }
    }
}
