using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // The phaser as a held object: the library's model, its colliders, and the hand closed round its grip.
    public static class PhaserGun
    {
        const string ModelPath = "Assets/TestField/Models/Weapons/Ranged/PhaserGun.fbx";
        const string TextureStart = "Assets/TestField/Textures/Weapons/Ranged/PhaserGun";
        internal const string HeadsetGrip = "headsetGrip", FlatScreenGrip = "flatScreenGrip";
        const string TriggerPart = "PhaserTrigger", GlassMaterial = "PhaserGlass";
        const float Kilograms = 0.9f, ReturnSeconds = ExperimentParts.LeftBehindSeconds;
        // Measured on the model, whose own origin is the middle of the grip.
        const float GripLean = 14f, GripHalfWidth = 0.0146f, GripHalfDepth = 0.018f, GripLength = 0.116f, FootDepth = 0.0825f;
        static readonly Vector3 GripMiddle = new Vector3(0f, -0.0112f, -0.0038f);
        static readonly Vector3 GripUp = Quaternion.Euler(GripLean, 0f, 0f) * Vector3.up;
        public static readonly Vector3 TriggerFace = new Vector3(0f, 0.037f, 0.042f);
        public static readonly Vector3 Muzzle = new Vector3(0f, 0.0695f, 0.111f);

        internal static GripFit.Handle Handle => new GripFit.Handle(GripMiddle, GripUp, GripHalfWidth, GripHalfDepth, GripLength);

        // Three draws: all that is solid, the glass, and the trigger, which moves.
        public static GameObject Make(Transform parent, string name, Vector3 spot, float turn)
        {
            var gun = ExperimentParts.Child(parent, name, spot, turn);
            var body = Joined("PhaserGunBody", filter => filter.name != TriggerPart && !IsGlass(filter));
            Part(gun.transform, "Body", body, Paint());
            Part(gun.transform, "Glass", Joined("PhaserGunGlass", IsGlass), Glass());
            Part(gun.transform, "Trigger", Joined("PhaserGunTrigger", filter => filter.name == TriggerPart), Paint());
            var weight = gun.AddComponent<Rigidbody>();
            weight.mass = Kilograms;
            weight.interpolation = RigidbodyInterpolation.Interpolate;
            weight.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            gun.AddComponent<BSWorldObject>();
            FacilityBuilder.Set(gun.AddComponent<BSSyncedObject>(), synced =>
            {
                synced.FindProperty("kinematicIfNotOwned").boolValue = true;
                synced.FindProperty("resetAfterSeconds").floatValue = ReturnSeconds;
            });
            return gun;
        }

        internal static void PutOnStand(Transform gun) => GunDock.Seat(gun, GunWall.PhaserSpot, GunWall.Turn, Vector3.zero, GripUp, FootDepth);

        // After the graph is on the gun, which hears both grips by these names.
        internal static void FitGrips(Transform gun)
        {
            var (headset, flatScreen) = GunGrips.Fit(gun, Vector3.zero, Solids, Handle, GunAim.Parts(gun, "Body", "Glass", "Trigger"), TriggerFace);
            var variables = Variables.Object(gun.gameObject);
            variables.Set(HeadsetGrip, headset);
            variables.Set(FlatScreenGrip, flatScreen);
        }

        static bool IsGlass(MeshFilter filter) => filter.GetComponent<MeshRenderer>().sharedMaterial.name == GlassMaterial;

        static Mesh Joined(string name, System.Func<MeshFilter, bool> wanted)
        {
            var path = $"Assets/TestField/Meshes/{name}.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved != null) return saved;
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            if (!importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).GetComponentsInChildren<MeshFilter>().Where(wanted)
                .Select(filter => new CombineInstance { mesh = filter.sharedMesh, transform = filter.transform.localToWorldMatrix }).ToArray();
            var joined = new Mesh { name = name };
            joined.CombineMeshes(parts, true, true);
            joined.RecalculateBounds();
            AssetDatabase.CreateAsset(joined, path);
            return joined;
        }

        static void Part(Transform gun, string name, Mesh mesh, Material material)
        {
            var part = ExperimentParts.Child(gun, name, Vector3.zero);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveGI = ReceiveGI.LightProbes;
        }

        // The grip's own shape comes first: the hand is placed on the first collider found.
        static void Solids(GameObject holder)
        {
            var grip = holder.AddComponent<BoxCollider>();
            grip.center = new Vector3(0f, -0.018f, -0.005f);
            grip.size = new Vector3(2f * GripHalfWidth, 0.124f, 0.062f);
            var barrel = holder.AddComponent<BoxCollider>();
            barrel.center = new Vector3(0f, 0.081f, 0.006f);
            barrel.size = new Vector3(0.05f, 0.074f, 0.212f);
        }

        static Material Paint() => ExperimentParts.MaterialOnce("Phaser", "Universal Render Pipeline/Lit", made =>
        {
            made.SetTexture("_BaseMap", Map("BaseColor"));
            made.SetTexture("_BumpMap", Map("Normal"));
            made.SetTexture("_MetallicGlossMap", Map("MetallicSmoothness"));
            made.SetFloat("_Smoothness", 1f);
            foreach (var keyword in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP" }) made.EnableKeyword(keyword);
        });

        static Material Glass() => ExperimentParts.MaterialOnce("PhaserGlass", "Universal Render Pipeline/Lit", made =>
        {
            made.SetColor("_BaseColor", new Color(0.07f, 0.05f, 0.19f, 0.35f).gamma);
            made.SetFloat("_Smoothness", 0.95f);
            made.SetFloat("_Surface", 1f);
            made.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            made.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            made.SetFloat("_ZWrite", 0f);
            made.SetOverrideTag("RenderType", "Transparent");
            made.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            made.renderQueue = (int)RenderQueue.Transparent;
        });

        static Texture2D Map(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureStart}{name}.png");
    }
}
