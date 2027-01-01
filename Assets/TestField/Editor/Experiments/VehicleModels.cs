using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Puts a craft modelled by tools/craft on its look: every painted part in one material, the glass in another.
    static class VehicleModels
    {
        const string Folder = "Assets/TestField/Models/Vehicles", Maps = "Assets/TestField/Textures/Vehicles", Glass = "Glass";
        const float GlowStrength = 1.6f;

        public static void Add(Transform look, string model)
        {
            foreach (var filter in AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{model}.fbx").GetComponentsInChildren<MeshFilter>())
                Part(look, model, filter.sharedMesh.name);
        }

        public static Transform Part(Transform look, string model, string name) => Part(look, model, name, model);

        // From another file of the same craft, on the same maps.
        public static Transform Part(Transform look, string model, string name, string file)
        {
            var mesh = MeshOf(file, name);
            var part = ExperimentParts.Child(look, name, Vector3.zero);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            Dress(part, name.EndsWith(Glass) ? Windscreen() : Paint(model));
            return part.transform;
        }

        public static Mesh MeshOf(string file, string name)
        {
            var mesh = AssetDatabase.LoadAllAssetsAtPath($"{Folder}/{file}.fbx").OfType<Mesh>().FirstOrDefault(found => found.name == name);
            return mesh != null ? mesh : throw new InvalidOperationException($"{file}.fbx has no part named {name}. Build it again with tools/craft/build.py.");
        }

        public static void Dress(GameObject part, Material look)
        {
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = look;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveGI = ReceiveGI.LightProbes;
        }

        // From `height` of the view down, one simple part stands for the near ones.
        public static void SetLevels(Transform look, float height, Renderer[] near, Transform far)
        {
            var levels = look.TryGetComponent<LODGroup>(out var there) ? there : look.gameObject.AddComponent<LODGroup>();
            levels.SetLODs(new[] { new LOD(height, near), new LOD(0f, new[] { far.GetComponent<Renderer>() }) });
            levels.RecalculateBounds();
            EditorUtility.SetDirty(levels);
        }

        [MenuItem("Tools/Test Field/Experiments/Fit Far Vehicles")]
        static void FitFar()
        {
            TestBoat.FitLevels(GameObject.Find("TestBoat").GetComponentsInChildren<Transform>().First(part => part.name == "Look"));
            ToyTrain.FitLevels(GameObject.Find("ToyTrain/Train/Cars").transform);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        public static Material Paint(string model) => ExperimentParts.MaterialOnce(model, "Universal Render Pipeline/Lit", made =>
        {
            made.SetTexture("_BaseMap", Map("BaseColor"));
            made.SetTexture("_MetallicGlossMap", Map("MetallicSmoothness"));
            made.SetTexture("_EmissionMap", Map("Emission"));
            made.SetColor("_EmissionColor", Color.white * GlowStrength);
            made.SetFloat("_Smoothness", 1f);
            made.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            foreach (var keyword in new[] { "_METALLICSPECGLOSSMAP", "_EMISSION" }) made.EnableKeyword(keyword);

            Texture2D Map(string kind) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Maps}/{model}{kind}.png");
        });

        static Material Windscreen() => ExperimentParts.MaterialOnce("CraftGlass", "Universal Render Pipeline/Lit", made =>
        {
            made.SetColor("_BaseColor", new Color(0.35f, 0.62f, 0.66f, 0.22f));
            made.SetFloat("_Smoothness", 0.95f);
            made.SetFloat("_Surface", 1f);
            made.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            made.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            made.SetFloat("_ZWrite", 0f);
            made.SetOverrideTag("RenderType", "Transparent");
            made.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            made.renderQueue = (int)RenderQueue.Transparent;
        });
    }
}
