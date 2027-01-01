using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TestField.Building
{
    // Holds each soft shadow against its piece as seen from above: the card is drawn alone, in poses the piece can land in, and
    // may not be dark further past the piece's own outline than its softness explains, nor pale where the piece touches down.
    static class ShadowOutlines
    {
        const int Pixels = 192, Alone = 31;
        const float DarkShare = 0.4f, PaleShare = 0.3f, Touching = 0.01f, Allowed = 0.03f, MostPale = 0.1f, Margin = 0.35f;
        // Share of the softness at which the shadow has faded to DarkShare.
        const float FadedAt = 0.37f, Softness = 0.2f, SoftnessForHeight = 1.2f, WiderForHeight = 0.4f;
        static readonly Vector3 Spot = new Vector3(0f, 0f, 20f);
        static readonly Vector3[] AnyPose = { Vector3.zero, new Vector3(0f, 30f, 90f), new Vector3(90f, 20f, 0f), new Vector3(25f, 50f, 60f), new Vector3(180f, 0f, 20f) };
        static readonly Vector3[] Upright = { Vector3.zero };

        // What is wrong with the shadow, or null.
        public static string Fault(Transform shadow)
        {
            var cards = shadow.GetComponent<MeshFilter>().sharedMesh.vertexCount / 4;
            var poses = shadow.name == OutlineShadows.Name ? Upright : AnyPose;
            var points = ContactShadows.AllPoints(shadow.parent.gameObject);
            var found = poses.Select(pose => Measure(shadow, points, Quaternion.Euler(pose))).ToArray();
            float past = found.Max(item => item.past), pale = found.Max(item => item.pale);
            var faults = new List<string>();
            if (cards > 1) faults.Add($"made of {cards} boxes");
            if (past > Allowed) faults.Add($"dark {past * 100f:F0} cm too far past its outline");
            if (pale > MostPale) faults.Add($"pale under {pale:P0} of where it touches");
            return faults.Count == 0 ? null : string.Join(", ", faults);
        }

        internal static (float past, float pale) Measure(Transform shadow, Vector3[] points, Quaternion pose)
        {
            var turned = points.Select(point => pose * point).ToArray();
            var lowest = turned.Min(point => point.y);
            float left = turned.Min(point => point.x), right = turned.Max(point => point.x), near = turned.Min(point => point.z), far = turned.Max(point => point.z);
            var middle = new Vector2(left + right, near + far) / 2f;
            var half = Mathf.Max(right - left, far - near) / 2f + Margin;
            var dark = Drawn(shadow, pose, Spot - Vector3.up * lowest, middle, half);
            var under = Silhouette.Undersides(turned.Select(point => new Vector3(point.x - middle.x, point.z - middle.y, point.y - lowest)).ToArray(), half, Pixels);
            var distance = Silhouette.Distances(under, 2f * half / Pixels, out var nearest);

            var darkest = dark.Max();
            if (darkest < 0.05f) return (0f, 1f);
            var soft = Mathf.Min(Softness, SoftnessForHeight * turned.Max(point => point.y - lowest));
            var past = Enumerable.Range(0, dark.Length).Where(index => dark[index] > DarkShare * darkest).Max(index => distance[index] - WiderForHeight * under[nearest[index]]) - FadedAt * soft;
            var touching = Enumerable.Range(0, dark.Length).Where(index => under[index] < Touching).ToArray();
            return (past, touching.Count(index => dark[index] < PaleShare * darkest) / (float)Mathf.Max(touching.Length, 1));
        }

        // How dark the card is, seen straight from above without its piece.
        static float[] Drawn(Transform shadow, Quaternion pose, Vector3 at, Vector2 middle, float half)
        {
            var area = Shader.GetGlobalVector("_LiveShadowArea");
            var piece = new GameObject("Shadow alone") { hideFlags = HideFlags.HideAndDontSave };
            var eye = new GameObject("Shadow eye") { hideFlags = HideFlags.HideAndDontSave };
            var target = new RenderTexture(Pixels, Pixels, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var picture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false, true);
            try
            {
                Shader.SetGlobalVector("_LiveShadowArea", Vector4.zero);
                piece.transform.SetPositionAndRotation(at, pose);
                var card = new GameObject("Card", typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.HideAndDontSave, layer = Alone };
                card.transform.SetParent(piece.transform, false);
                card.GetComponent<MeshFilter>().sharedMesh = shadow.GetComponent<MeshFilter>().sharedMesh;
                card.GetComponent<MeshRenderer>().sharedMaterial = shadow.GetComponent<MeshRenderer>().sharedMaterial;
                var camera = eye.AddComponent<Camera>();
                camera.transform.SetPositionAndRotation(new Vector3(at.x + middle.x, 5f, at.z + middle.y), Quaternion.Euler(90f, 0f, 0f));
                camera.orthographic = true;
                camera.orthographicSize = half;
                camera.cullingMask = 1 << Alone;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.white;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, Pixels, Pixels), 0, 0);
                return picture.GetPixels().Select(pixel => 1f - pixel.r).ToArray();
            }
            finally
            {
                Shader.SetGlobalVector("_LiveShadowArea", area);
                RenderTexture.active = null;
                Object.DestroyImmediate(piece);
                Object.DestroyImmediate(eye);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(picture);
            }
        }
    }
}
