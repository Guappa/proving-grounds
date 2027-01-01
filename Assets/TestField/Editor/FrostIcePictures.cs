using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // The frost gun's ice as a player sees it, in `Temp/<file>-<view>.png`, on a track laid for the pictures alone. Outside Play mode.
    public static class FrostIcePictures
    {
        const int Places = 256, Laid = 40;
        const float Apart = 1.6f, SecondsApart = 0.08f, YoungestAge = 3f;

        // Where each track starts and heads, and what is looked at from where, in metres along it, up and to its right.
        static readonly (string name, Vector3 start, float heading, float bend, (string name, Vector3 from, Vector3 to, float field)[] views)[] Tracks =
        {
            ("yard", new Vector3(20f, 0.9f, 84f), 90f, 0.25f, new[]
            {
                ("standing", new Vector3(1.9f, 0.8f, -1.2f), new Vector3(-1.6f, 0.0f, 4f), 75f), ("start", new Vector3(1.2f, 0.7f, -1.4f), new Vector3(0f, -0.1f, 0.5f), 60f),
                ("edge", new Vector3(2.2f, 0.25f, 5f), new Vector3(0.9f, -0.15f, 5.6f), 50f), ("below", new Vector3(2.4f, -0.6f, 7f), new Vector3(0f, 0f, 9f), 70f),
                ("far", new Vector3(8f, 1.5f, 6f), new Vector3(0f, 0f, 16f), 70f), ("small", new Vector3(1.7f, -0.5f, 3f), new Vector3(0.6f, 0f, 5f), 75f),
            }),
            ("hall", new Vector3(0f, 0.9f, 10f), 0f, 0f, new[] { ("standing", new Vector3(1.9f, 0.8f, -1.2f), new Vector3(-1.6f, 0.0f, 4f), 75f), ("edge", new Vector3(2.2f, 0.25f, 5f), new Vector3(0.9f, -0.15f, 5.6f), 50f) }),
            ("pool", new Vector3(-25f, 0.9f, 87f), 90f, 0f, new[] { ("standing", new Vector3(3f, 1.4f, 2f), new Vector3(-0.5f, 0f, 7f), 75f) }),
            ("land", new Vector3(80f, 0.9f, 10f), 0f, 0.15f, new[] { ("standing", new Vector3(3f, 0.9f, -1f), new Vector3(-0.5f, 0f, 6f), 75f) }),
        };

        public static string Take(string file, bool asOnQuest)
        {
            var original = GameObject.Find("AltPlayFrost").GetComponentsInChildren<MeshRenderer>(true).Single(item => item.name == "Ribbon");
            var shown = Object.Instantiate(original.gameObject);
            shown.hideFlags = HideFlags.DontSave;
            shown.SetActive(true);
            var renderer = shown.GetComponent<MeshRenderer>();
            renderer.enabled = true;
            var looks = renderer.sharedMaterials.Select(look => new Material(look)).ToArray();
            if (asOnQuest) foreach (var look in looks) look.EnableKeyword("SEEN_ON_QUEST");
            renderer.sharedMaterials = looks;
            var places = new Texture2D(Places, 2, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point };
            foreach (var look in looks) look.SetTexture("_Ring", places);
            var camera = new GameObject("Ice pictures") { hideFlags = HideFlags.DontSave }.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 1500f;
            var target = new RenderTexture(1600, 1000, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            var taken = 0;
            foreach (var (name, start, heading, bend, views) in Tracks)
            {
                Lay(places, start, heading, bend);
                var frame = Matrix4x4.TRS(start, Quaternion.Euler(0f, heading, 0f), Vector3.one);
                foreach (var view in views)
                {
                    camera.fieldOfView = view.field;
                    camera.transform.position = frame.MultiplyPoint3x4(view.from);
                    camera.transform.LookAt(frame.MultiplyPoint3x4(view.to));
                    camera.Render();
                    Picture.Save(target, $"{file}-{name}-{view.name}");
                    taken++;
                }
            }
            foreach (var made in new Object[] { shown, camera.gameObject, target, places }.Concat(looks)) Object.DestroyImmediate(made);
            return $"{taken} pictures";
        }

        // As AltPlay's graph writes it: where and when in the first row, lean, metres along and kind in the second.
        static void Lay(Texture2D places, Vector3 start, float heading, float bend)
        {
            var now = Time.realtimeSinceStartup;
            var spot = start;
            for (var index = 0; index < Places; index++)
            {
                var when = index < Laid ? now - YoungestAge - (Laid - index) * SecondsApart : 0f;
                var kind = index == 0 ? 1f : index == Laid - 1 ? 2f : 0f;
                places.SetPixel(index, 0, new Color(spot.x, spot.y, spot.z, when));
                places.SetPixel(index, 1, new Color(0f, index * Apart, kind, 0f));
                spot += Quaternion.Euler(0f, heading + Mathf.Sin(index * 0.35f) * bend * Mathf.Rad2Deg, 0f) * Vector3.forward * Apart;
            }
            places.Apply(false, false);
        }
    }
}
