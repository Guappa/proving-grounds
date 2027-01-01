using System;
using AltspaceVRKit.SceneColliders;
using BS;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // A gun has a grip for each kind of device, and a Platform Filter keeps the device's own, so either can be turned alone.
    internal static class GunGrips
    {
        internal const string Headset = "Grip", FlatScreen = "Flat screen grip";
        // Degrees the barrel stands up from the line of the fingers. The app's own pointer leaves a hand along that line, and a barrel that doesn't looks bent beside it.
        static readonly Vector3 InTheOpen = new Vector3(0f, 3f, -20f);
        const float Rake = 0f;

        [MenuItem("Tools/Test Field/Experiments/Fit Gun Grips")]
        static void FitAll()
        {
            FrostGun.FitGrips();
            PhaserGun.FitGrips(GameObject.Find("PhaserRange/Phaser").transform);
            Latchkey.FitGrips(GameObject.Find($"{Latchkey.Root}/{Latchkey.GunName}").transform);
            Resizer.FitGrips(GameObject.Find($"{Resizer.Root}/{Resizer.GunName}").transform);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        internal static (GameObject headset, GameObject flatScreen) Fit(Transform gun, Vector3 spot, Action<GameObject> solids, GripFit.Handle handle, Transform[] parts, Vector3 triggerFace)
        {
            GameObject Make(string name, bool inHeadset)
            {
                var found = gun.Find(name);
                var grip = found != null ? found.gameObject : ExperimentParts.Child(gun, name, spot);
                grip.layer = ColliderRoles.GrabbableLayer;
                foreach (var old in grip.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(old);
                solids(grip);
                var hold = Part<BSGrabHandle>(grip);
                FacilityBuilder.Set(hold, held =>
                {
                    held.FindProperty("grabType").intValue = (int)BSGrabType.Point;
                    held.FindProperty("grabRadius").floatValue = handle.radius;
                    held.FindProperty("customPointPose.enabled").boolValue = true;
                    held.FindProperty("customPointPose.separateLeft").boolValue = false;
                });
                FacilityBuilder.Set(Part<BSHeldEvents>(grip), held =>
                {
                    held.FindProperty("blockLeftTrigger").boolValue = true;
                    held.FindProperty("blockRightTrigger").boolValue = true;
                });
                var filter = Part<BSPlatformFilter>(grip);
                filter.includeInVR = inHeadset;
                filter.includeInNonVR = !inHeadset;
                EditorUtility.SetDirty(filter);
                return grip;
            }
            var grips = (headset: Make(Headset, true), flatScreen: Make(FlatScreen, false));
            var fit = PistolFit.Search(grips.headset.GetComponent<BSGrabHandle>(), handle, parts, triggerFace, Rake);
            GripFit.Apply(grips.flatScreen.GetComponent<BSGrabHandle>(), fit);
            foreach (var grip in new[] { grips.headset, grips.flatScreen }) PistolFit.Check(grip.GetComponent<BSGrabHandle>(), handle, parts, triggerFace);
            return grips;
        }

        // Both hands on a gun from its holder's eye and from every side, into `Captures`. It is lifted out into the hall for them, clear of its stand.
        internal static void Picture(Transform gun, string name)
        {
            var grip = gun.Find(FlatScreen);
            var eye = new Vector3(-0.16f, 0.2f, -0.4f);
            const float away = 0.42f;
            var (home, turned) = (gun.localPosition, gun.localRotation);
            gun.SetPositionAndRotation(InTheOpen, Quaternion.identity);
            try
            {
                foreach (var isLeft in new[] { false, true })
                    HandRenders.Render(grip.GetComponent<BSGrabHandle>(), isLeft, new Vector3(0f, 0.03f, 0.02f),
                        new[] { isLeft ? Vector3.Scale(eye, new Vector3(-1f, 1f, 1f)) : eye, Vector3.left * away, Vector3.right * away, Vector3.forward * away, Vector3.back * away, new Vector3(0f, -away, -0.05f) },
                        $"Captures/{name}-{(isLeft ? "left" : "right")}-hand.jpg");
            }
            finally
            {
                gun.localPosition = home;
                gun.localRotation = turned;
            }
        }

        static T Part<T>(GameObject grip) where T : Component => grip.TryGetComponent<T>(out var part) ? part : grip.AddComponent<T>();
    }
}
