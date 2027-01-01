using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // A baked lamp's light is in the lightmaps and the probes, so a build leaves out the lamp itself: over a thousand objects no player has to load.
    public sealed class BakedLampsStayHome : IProcessSceneWithReport
    {
        // Transform, Light and Bakery's own light.
        const int MostParts = 3;

        // After every guard that reads the lamps.
        public int callbackOrder => 1000;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var lamps = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light>(true)).Where(IsOnlyALamp).ToArray();
            foreach (var lamp in lamps) Object.DestroyImmediate(lamp.gameObject);
            Debug.Log($"Baked lamps: {lamps.Length} left out of the build of {scene.name}, as their light is in its lightmaps.");
        }

        // The sun stays: the SDK's shaders take a highlight from a baked one.
        public static bool IsOnlyALamp(Light light) => light.type != LightType.Directional && light.lightmapBakeType == LightmapBakeType.Baked && light.bakingOutput.isBaked
            && light.transform.childCount == 0 && light.GetComponents<Component>().Length <= MostParts;
    }
}
