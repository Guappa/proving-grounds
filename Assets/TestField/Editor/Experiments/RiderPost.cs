using System.Linq;
using BS;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Where a rider sits and steers in a craft from tools/craft, whose seat and grips lie at these places: the seat, the click and the plaque that says who rides.
    public static class RiderPost
    {
        const float SeatTop = 0.375f;
        // A seat pose places the wrist, and a hand's own forward runs along its fingers: the palm lies on the grip from above, thumbs inward.
        const float WristToPalm = 0.085f, PalmDepth = 0.026f, HandDown = 18f, HandInward = 6f;
        static readonly Vector3 ElbowFromWrist = new Vector3(0.13f, -0.12f, -0.22f);

        // `exit` counts from the ride's own middle, not from the seat.
        public static void Fit(Transform look, VariableDeclarations variables, string model, string name, float floor, Vector3 exit, Pose plaque)
        {
            var pose = SeatPose.Default;
            pose.leftFootPosition = new Vector3(-0.13f, -0.36f, 0.42f);
            pose.rightFootPosition = new Vector3(0.13f, -0.36f, 0.42f);
            pose.leftKneeHint = new Vector3(-0.2f, 0.12f, 0.4f);
            pose.rightKneeHint = new Vector3(0.2f, 0.12f, 0.4f);
            var rise = Vector3.up * floor;
            var spot = rise + new Vector3(0f, SeatTop, -0.3f);
            Mounts.Seat(look, variables, name + "Seat", spot, exit - Vector3.up * (floor + SeatTop), Holding(pose, model, spot));
            Mounts.Target(look, name + "Ride", rise + new Vector3(0f, 0.5f, -0.36f), Quaternion.identity, new Vector3(0.52f, 0.66f, 0.56f));

            var label = ExperimentParts.Words(look, "Label", "Press the seat to ride", 0.42f, Color.white, plaque.position, new Vector2(0.48f, 0.12f), TextAlignmentOptions.Center);
            label.transform.localRotation = plaque.rotation;
            label.richText = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.15f;
            label.fontSizeMax = 0.5f;
            variables.Set("label", label);
        }

        // Run it after moving a grip in tools/craft.
        [MenuItem("Tools/Test Field/Experiments/Fit Riders' Hands")]
        public static void FitHands()
        {
            foreach (var seat in Mounts.EverySeat())
                foreach (var model in new[] { "HillCart", "TestBoat" })
                {
                    if (!seat.transform.parent.GetComponentsInChildren<MeshFilter>(true).Any(part => part.name == model + "Body")) continue;
                    seat.Pose = Holding(seat.Pose, model, seat.transform.localPosition);
                    EditorUtility.SetDirty(seat);
                }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        // On flat screens; in VR the hands follow the controllers.
        static SeatPose Holding(SeatPose pose, string model, Vector3 seat)
        {
            var grips = CraftSpots.Of(model).grips.OrderBy(grip => grip.at.x).ToArray();
            (pose.leftHandPosition, pose.leftHandRotation, pose.leftElbowHint) = Hold(grips[0], -1f);
            (pose.rightHandPosition, pose.rightHandRotation, pose.rightElbowHint) = Hold(grips[1], 1f);
            return pose;

            (Vector3, Quaternion, Vector3) Hold(CraftSpots.Spot grip, float side)
            {
                var turn = Quaternion.Euler(HandDown, -side * HandInward, 0f);
                var wrist = grip.at - seat + turn * new Vector3(0f, grip.radius + PalmDepth, -WristToPalm);
                return (wrist, turn, wrist + Vector3.Scale(ElbowFromWrist, new Vector3(side, 1f, 1f)));
            }
        }
    }
}
