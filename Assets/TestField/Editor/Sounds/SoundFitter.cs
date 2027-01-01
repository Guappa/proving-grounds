using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Gives everything in the open scene its sound. Run it again after adding anything: what has its sounds only gets their values again.
    public static class SoundFitter
    {
        const string RootName = "PlaceSounds";
        // They carry their own sounds, or come by the hundred.
        static readonly string[] LeaveAlone = { "AltPlayFrost" };
        static readonly string[] QuietNames = { "bins", "StunSeat" };

        [MenuItem("Tools/Test Field/Fit Sounds")]
        public static void Fit()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before fitting sounds: changes made while playing are thrown away.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != FacilityBuilder.ScenePath) throw new InvalidOperationException($"Open {FacilityBuilder.ScenePath} first: the sounds are fitted to what stands in that scene.");
            var swimming = GameObject.Find("Swimming");
            if (swimming == null) throw new InvalidOperationException("No 'Swimming' in the scene: the sound under water needs it. Run Tools > Test Field > Experiments > Build Swimming first.");

            WorldSound.ImportAll();
            var root = GameObject.Find(RootName);
            if (root == null) root = new GameObject(RootName);
            PlaceSounds.Fit(FindOrMake(root.transform, "Water sounds"), swimming);
            PlayerSounds.Fit(root.transform, swimming);
            VehicleSounds.Fit();
            var bodies = All<Rigidbody>(scene).Where(IsLoose).ToArray();
            var silent = HitSounds.Fit(bodies);
            HitSounds.Watch(root.transform);
            var buttons = ControlSounds.FitButtons(scene);
            var holds = ControlSounds.FitHolds(scene);
            var doors = ControlSounds.FitDoors(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Sounds fitted: {bodies.Length - silent.Count} loose things, {buttons} buttons, {holds} holds, {doors} doors. " +
                (silent.Count == 0 ? "Nothing loose is silent." : $"Still silent, add their kind in HitSounds.cs: {string.Join(", ", silent)}."));
        }

        static bool IsLoose(Rigidbody body) =>
            !LeaveAlone.Contains(body.transform.root.name) && !body.GetComponentsInParent<Transform>(true).Any(item => QuietNames.Any(item.name.Contains));

        public static IEnumerable<T> All<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

        public static Transform FindOrMake(Transform parent, string name)
        {
            var found = parent.Find(name);
            return found != null ? found : ExperimentParts.Child(parent, name, Vector3.zero).transform;
        }
    }
}
