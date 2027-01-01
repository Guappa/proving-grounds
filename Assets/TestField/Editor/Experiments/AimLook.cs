using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // The guns' aiming line: a thin round line of light a metre long, soft at its outline, stretched to where the shot lands.
    static class AimLook
    {
        const string Folder = "Assets/TestField/Meshes", ShaderName = "TestField/AimLine", NameStart = "AimLine";
        const float Width = 0.012f, Opacity = 0.5f, FadeIn = 0.2f, RimDepth = 3f, CrossWidth = 0.35f, CrossArm = 1.6f, RingWidth = 0.05f;
        const int LineSides = 16, LineSpans = 8, RingSides = 10, RingSteps = 72;
        // Tells the shader that a shape is round, so its outline is where it curves away.
        const float Round = -1f;
        internal static readonly Color Spark = new Color32(0xff, 0xf1, 0xa8, 0xff);

        internal static bool Is(Material material) => material.name.StartsWith(NameStart);

        internal static Material Look(string name, Color colour)
        {
            var kept = ExperimentParts.MaterialOnce(NameStart + name, ShaderName, _ => { });
            var plain = colour / Mathf.Max(1f, colour.maxColorComponent);
            var made = new Material(Shader.Find(ShaderName)) { name = kept.name };
            made.SetColor("_BaseColor", new Color(plain.r, plain.g, plain.b, Opacity));
            // A deeper shade of the same colour, which shows on a white wall where the pale middle doesn't.
            made.SetColor("_RimColor", new Color(Mathf.Pow(plain.r, RimDepth), Mathf.Pow(plain.g, RimDepth), Mathf.Pow(plain.b, RimDepth)));
            made.SetFloat("_FadeIn", FadeIn);
            EditorUtility.CopySerialized(made, kept);
            Object.DestroyImmediate(made);
            AssetDatabase.SaveAssetIfDirty(kept);
            return kept;
        }

        internal static MeshRenderer Show(Transform aim, string name, Mesh mesh, Material look)
        {
            var found = aim.Find(name);
            var shown = found != null ? found.gameObject : ExperimentParts.Child(aim, name, Vector3.zero);
            var filter = shown.TryGetComponent<MeshFilter>(out var has) ? has : shown.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = shown.TryGetComponent<MeshRenderer>(out var had) ? had : shown.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = look;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;
            return renderer;
        }

        // Its spans are shorter near the muzzle, where the eye is.
        internal static Mesh Line()
        {
            var draft = new MeshDraft();
            float At(int span) => span * span / (float)(LineSpans * LineSpans);
            for (var span = 0; span < LineSpans; span++) draft.Tube(Vector3.forward * At(span), Vector3.forward * At(span + 1), Width / 2f, LineSides, new Rect(Width / 2f, Round, 0f, 0f));
            return Save(draft, "AimLineBar", _ => new Vector4(0f, 0f, 1f, 1f));
        }

        // The size of the doorway it stands for.
        internal static Mesh Doorway()
        {
            var draft = new MeshDraft();
            var points = Enumerable.Range(0, RingSteps).Select(step => Quaternion.AngleAxis(360f * step / RingSteps, Vector3.forward) * Vector3.up * LatchkeyDoorways.Radius).ToArray();
            draft.Loop(points, RingWidth / 2f, RingSides, new Rect(RingWidth / 2f, Round, 0f, 0f));
            return Save(draft, "AimLineDoorway", point => Vector3.Cross(Vector3.forward, point).normalized);
        }

        // A flat cross over +Z, one piece, so that see-through arms don't show double where they meet. Each arm fades from a ridge down its middle to its outline.
        internal static Mesh Cross()
        {
            const float half = CrossWidth / 2f;
            var draft = new MeshDraft();
            Vector2 ridge = new Vector2(0f, 1f), outline = Vector2.zero;
            foreach (var angle in new[] { 45f, 135f, 225f, 315f })
            {
                var turn = Quaternion.AngleAxis(angle, Vector3.forward);
                Vector3 At(float across, float up) => turn * new Vector3(across, up);
                var end = At(0f, CrossArm - half);
                foreach (var side in new[] { -half, half }) draft.Patch(new[] { Vector3.zero, end, At(side, CrossArm), At(side, half) }, Vector3.forward, new[] { ridge, ridge, outline, outline });
                draft.Patch(new[] { end, At(-half, CrossArm), At(half, CrossArm) }, Vector3.forward, new[] { ridge, outline, outline });
            }
            return Save(draft, "AimLineCross", _ => Vector3.right);
        }

        static Mesh Save(MeshDraft draft, string name, System.Func<Vector3, Vector4> along)
        {
            var mesh = draft.Save($"{Folder}/{name}.asset", false);
            mesh.SetTangents(draft.Points.Select(along).ToArray());
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }
    }
}
