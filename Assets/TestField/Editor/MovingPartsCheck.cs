using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TestField.Building
{
    // Check Fighting Faces sees things where they stand. This puts every part a graph moves at the end of its travel, or halfway, checks that and puts it back.
    public static class MovingPartsCheck
    {
        const float QuarterTurn = 90f;

        [MenuItem("Tools/Test Field/Check Moving Parts/At The End")]
        static void AtTheEnd() => Run(1f, true);

        [MenuItem("Tools/Test Field/Check Moving Parts/Halfway")]
        static void Halfway() => Run(0.5f, true);

        // The scene stays posed until the check's file ends, so don't save meanwhile; it answers how many parts it moved.
        public static int Run(float share, bool log)
        {
            var (poses, before) = Travel(share);
            foreach (var (part, spot, turn) in poses) part.SetLocalPositionAndRotation(spot, turn);
            FightingFaceCheck.Start(FightingFaceCheck.Drawn(), log);
            EditorApplication.CallbackFunction putBack = null;
            putBack = () =>
            {
                if (!File.ReadAllText(FightingFaceCheck.ResultPath).EndsWith("END")) return;
                foreach (var (part, spot, turn) in before) part.SetLocalPositionAndRotation(spot, turn);
                EditorApplication.update -= putBack;
            };
            EditorApplication.update += putBack;
            return poses.Length;
        }

        static ((Transform part, Vector3 spot, Quaternion turn)[] poses, (Transform part, Vector3 spot, Quaternion turn)[] before) Travel(float share)
        {
            var poses = Poses(share).GroupBy(pose => pose.part).Select(group => group.First()).ToArray();
            return (poses, poses.Select(pose => (pose.part, pose.part.localPosition, pose.part.localRotation)).ToArray());
        }

        // For checks that are done at once: the parts are back before it returns.
        internal static T WhilePosed<T>(float share, Func<T> look)
        {
            var (poses, before) = Travel(share);
            try
            {
                foreach (var (part, spot, turn) in poses) part.SetLocalPositionAndRotation(spot, turn);
                Physics.SyncTransforms();
                return look();
            }
            finally
            {
                foreach (var (part, spot, turn) in before) part.SetLocalPositionAndRotation(spot, turn);
                Physics.SyncTransforms();
            }
        }

        static IEnumerable<(Transform part, Vector3 spot, Quaternion turn)> Poses(float share)
        {
            foreach (var cap in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(piece => piece.name.StartsWith("ButtonCap")))
                yield return Moved(cap.transform, Vector3.down * ControlMeshes.CapTravel * share);
            yield return Moved(Find("AltPlayFrost/Frost crystal 1/Looks/Aim/PG-05/FrostReinsTrigger"), Vector3.back * FrostGun.LeverTravel * share);
            yield return Moved(Find("PhaserRange/Phaser/Aim/Trigger"), Vector3.back * PhaserGraphs.TriggerTravel * share);
            yield return Moved(Find("Latchkey/LatchkeyGun/Aim/LatchkeyTrigger"), Vector3.back * LatchkeyGraphs.TriggerTravel * share);
            yield return Moved(Find("Resizer/ResizerGun/Aim/ResizerTrigger"), Vector3.back * ResizerGraphs.TriggerTravel * share);
            yield return Moved(Find("Resizer/ResizerGun/Aim/ResizerCupTwo"), Vector3.back * ResizerGraphs.CupSlide * share);
            yield return Moved(Find("Resizer/ResizerGun/Aim/ResizerCupThree"), Vector3.back * 2f * ResizerGraphs.CupSlide * share);
            yield return Turned(Find("PhaserRange/Practice dummy/Body"), PhaserGraphs.SlumpDegrees * share, Vector3.right);
            yield return Turned(Find("CatapultGolf/Frame"), QuarterTurn / 6f * share, Vector3.up);
            yield return Turned(Find("CatapultGolf/Frame/Arm"), CatapultGolf.SwingDegrees * share, Vector3.right);
            var door = Find("VaultHeist/Vault door");
            yield return (door, door.localPosition + Vector3.right * VaultHeist.DoorRoll * share, Quaternion.AngleAxis(-VaultHeist.DoorRoll / VaultHeist.DoorRadius * Mathf.Rad2Deg * share, Vector3.forward));
            yield return Moved(Find(PuzzleRoom.RootName + "/Door"), Vector3.up * PuzzleRoom.DoorRise * share);
            foreach (var thing in new[] { "Humming ball", "Ring" }) yield return Moved(Find("HumBall/" + thing), new Vector3(2f * HumBall.HalfRoad, HumBall.Lift, 0f) * share);
            foreach (var letter in new[] { "A", "B" })
            {
                foreach (var name in new[] { "Tram ", "Lift up ", "Lift down " })
                {
                    var deck = Find("MovingFloors/" + name + letter);
                    var way = deck.GetComponent<Variables>().declarations;
                    yield return (deck, deck.parent.InverseTransformPoint(Vector3.Lerp(way.Get<Vector3>("from"), way.Get<Vector3>("to"), share)), deck.localRotation);
                }
                yield return Turned(Find("MovingFloors/Turntable " + letter), QuarterTurn / 4f * share, Vector3.up);
            }
            yield return Turned(Find("ToyTrain/Train"), QuarterTurn / 2f * share, Vector3.up);
            foreach (var values in Object.FindObjectsByType<Variables>(FindObjectsSortMode.None).Select(holder => holder.declarations))
            {
                if (values.IsDefined("mover") && values.IsDefined("to")) yield return (values.Get<Transform>("mover"), Vector3.Lerp(values.Get<Vector3>("from"), values.Get<Vector3>("to"), share), values.Get<Transform>("mover").localRotation);
                if (values.IsDefined("hands") && values.Get("hands") is List<Transform> hands)
                    foreach (var hand in hands) yield return Turned(hand, QuarterTurn * share, Vector3.back);
            }
        }

        static Transform Find(string path) => GameObject.Find(path)?.transform ?? throw new InvalidOperationException($"'{path}' isn't in the scene, so the check can't move it. If it was renamed or removed, change MovingPartsCheck.cs.");

        static (Transform, Vector3, Quaternion) Moved(Transform part, Vector3 by) => (part, part.localPosition + by, part.localRotation);

        static (Transform, Vector3, Quaternion) Turned(Transform part, float degrees, Vector3 about) => (part, part.localPosition, part.localRotation * Quaternion.AngleAxis(degrees, about));
    }
}
