using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // The Laser Hall as a player sees it, in `Temp/<file>-<view>.png`, with one gate of each pair deadly and the other warning. Outside Play mode.
    public static class LaserPictures
    {
        static readonly (string name, Vector3 from, Vector3 to, float field)[] Views =
        {
            ("start", new Vector3(0f, 1.6f, -0.9f), new Vector3(0f, 1.45f, 6f), 75f), ("start-small", new Vector3(0f, 0.4f, -0.9f), new Vector3(0f, 0.9f, 6f), 75f), ("start-large", new Vector3(0f, 4.9f, -1.5f), new Vector3(0f, 0.8f, 4f), 75f),
            ("top", new Vector3(0.1f, 1.9f, 1.3f), new Vector3(0.35f, 2.38f, 1.9f), 45f), ("foot", new Vector3(0.1f, 0.7f, 1.2f), new Vector3(0.35f, 0.02f, 1.9f), 45f), ("beside", new Vector3(0f, 1.6f, 2.4f), new Vector3(0f, 1.3f, 3.9f), 80f),
        };

        public static string Take(string file, string warning, string deadly)
        {
            var root = GameObject.Find("LaserHall").transform;
            var game = Variables.Object(root.Find("Game").gameObject);
            var lasers = game.Get<GameObject>("lasers");
            var (warnings, deadlies) = (game.Get<List<GameObject>>(warning), game.Get<List<GameObject>>(deadly));
            var were = warnings.Concat(deadlies).Select(light => (light, light.activeSelf)).ToArray();
            lasers.SetActive(true);
            for (var index = 0; index < deadlies.Count; index++)
            {
                warnings[index].SetActive(true);
                deadlies[index].SetActive(index % 3 != 2);
            }
            var camera = new GameObject("Laser pictures") { hideFlags = HideFlags.DontSave }.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            var target = new RenderTexture(1600, 1000, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            foreach (var (name, from, to, field) in Views)
            {
                camera.fieldOfView = field;
                camera.transform.position = root.TransformPoint(from);
                camera.transform.LookAt(root.TransformPoint(to));
                camera.Render();
                Picture.Save(target, $"{file}-{name}");
            }
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(target);
            foreach (var (light, was) in were) light.SetActive(was);
            lasers.SetActive(false);
            return $"{Views.Length} pictures";
        }
    }
}
