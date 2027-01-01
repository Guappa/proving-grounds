using System.Reflection;
using BS;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Pictures of either hand closed on a held object the way its grab pose closes it, taken where the object is.
    public static class HandRenders
    {
        const int Panel = 900;
        static readonly Color Skin = new Color(0.95f, 0.75f, 0.6f);
        static readonly MethodInfo FitHand = typeof(BSGripHologram).GetMethod("Fit", BindingFlags.NonPublic | BindingFlags.Instance);

        // Each view is where the camera stands from the target, both in the object's own space.
        public static void Render(Component grab, bool left, Vector3 target, Vector3[] views, string file)
        {
            var hologram = new BSGripHologram();
            var hand = Hand(hologram, grab, left);
            hologram.Dispose();
            var camera = new GameObject("Hand camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            var shot = new RenderTexture(Panel, Panel, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var sheet = new Texture2D(Panel * views.Length, Panel, TextureFormat.RGB24, false);
            ReflectionProbe.UpdateCachedState();
            camera.enabled = false;
            camera.fieldOfView = 34f;
            camera.nearClipPlane = 0.01f;
            camera.targetTexture = shot;
            for (var view = 0; view < views.Length; view++)
            {
                camera.transform.position = grab.transform.TransformPoint(target + views[view]);
                camera.transform.LookAt(grab.transform.TransformPoint(target), grab.transform.up);
                camera.Render();
                RenderTexture.active = shot;
                sheet.ReadPixels(new Rect(0, 0, Panel, Panel), view * Panel, 0);
                RenderTexture.active = null;
            }
            System.IO.File.WriteAllBytes(file, sheet.EncodeToJPG(92));
            Object.DestroyImmediate(hand.GetComponent<MeshRenderer>().sharedMaterial);
            Object.DestroyImmediate(hand.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(hand);
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(shot);
            Object.DestroyImmediate(sheet);
        }

        static GameObject Hand(BSGripHologram hologram, Component grab, bool left)
        {
            var pose = BSPointGrabPose.For(grab);
            var collider = grab.GetComponent<Collider>();
            var approach = new Pose(grab.transform.position + grab.transform.right * (left ? -0.3f : 0.3f), grab.transform.rotation);
            Pose wrist;
            using (var solver = new EditorGrabPosePreview(collider))
                wrist = solver.Evaluate(global::BSGrabType.Point, new SerializedObject(grab).FindProperty("grabRadius").floatValue, left, approach, pose);
            var mesh = (Mesh)FitHand.Invoke(hologram, new object[] { wrist, left, collider, false, pose.GetHand(left) });
            var hand = new GameObject("Posed hand") { hideFlags = HideFlags.HideAndDontSave };
            hand.AddComponent<MeshFilter>().sharedMesh = Object.Instantiate(mesh);
            hand.AddComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = Skin };
            hand.transform.SetPositionAndRotation(wrist.position, wrist.rotation);
            hand.transform.localScale = new Vector3(left ? -1f : 1f, 1f, 1f);
            return hand;
        }
    }
}
