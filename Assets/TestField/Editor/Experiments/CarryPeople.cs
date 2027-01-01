using System;
using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // Players at half their size or less can be picked up, carried and thrown by whoever is at least twice as big (docs/carry-people.md). Each small
    // player walks about inside a body of their own that hands can take, and sits on a seat that follows it once somebody does. Let go at the
    // holder's head or shoulder, they ride there.
    static class CarryPeople
    {
        internal const string Root = "CarryPeople", GripName = "Grip";
        internal const int Slots = 6;
        // For a player of size 1. The body's middle hangs this far under the eyes, and the rest counts from there.
        internal const float UnderEyes = 0.65f, FeetUnder = 0.95f, GripTall = 1.5f, GripRadius = 0.22f;
        const float HandAround = 0.05f, Kilograms = 1f, Inertia = 0.02f, ParkedUnder = -20f, ParkedApart = 2f;
        static readonly Vector3 ParkedAt = new Vector3(-40f, ParkedUnder, 17f);
        const string AnchorName = "RideAnchor";
        // Right, up and ahead for a bearer of size 1; their head, left and right shoulder. Their own copy hangs a head's anchor on the camera, every other on the head bone, which sits lower and further back.
        static readonly Vector3 OnShoulder = new Vector3(0.04f, 0.07f, 0f), ShoulderFromEyes = new Vector3(0.21f, -0.18f, -0.08f), OverEyes = new Vector3(0f, 0.11f, -0.09f), OverHeadBone = new Vector3(0f, 0.195f, 0f);

        [MenuItem("Tools/Test Field/Experiments/Build Carry People")]
        static void Build()
        {
            ExperimentParts.BuildOnce(Root, Fill);
            Fit();
        }

        static void Fill(Transform root)
        {
            for (var slot = 0; slot < Slots; slot++)
            {
                var spot = ParkedAt + Vector3.left * (slot * ParkedApart);
                Body(root, $"Carried{slot + 1}", spot);
                Seat(root, $"CarriedSeat{slot + 1}", spot);
            }
        }

        // Writes the graph again and tells every graph that asks where its player sits about these seats.
        [MenuItem("Tools/Test Field/Experiments/Fit Carry People")]
        static void Fit()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before fitting how people are carried: changes made while playing are thrown away.");
            var root = GameObject.Find(Root);
            if (root == null) throw new InvalidOperationException($"No {Root} in the open scene: run Build Carry People first.");
            for (var slot = 0; slot < Slots; slot++)
                if (root.transform.Find(AnchorName + (slot + 1)) == null) Anchor(root.transform, AnchorName + (slot + 1), ParkedAt + Vector3.left * (slot * ParkedApart));
            foreach (var seat in root.GetComponentsInChildren<BSSeat>(true))
            {
                seat.Pose = Held();
                EditorUtility.SetDirty(seat);
            }
            Know(SoundGraphs.Attach(root, CarryGraphs.Graph()), root.transform);
            EditorUtility.SetDirty(root.GetComponent<Variables>());
            Swimming.KnowSeats();
            LatchkeyDoorways.KnowSeats();
            PlayerSize.KnowSeats();
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        static void Know(VariableDeclarations variables, Transform root)
        {
            var seats = root.GetComponentsInChildren<BSSeat>(true);
            var bodies = root.GetComponentsInChildren<BSSyncedObject>(true).Select(synced => synced.GetComponent<Rigidbody>()).ToList();
            variables.Set(CarryGraphs.Bodies, bodies);
            variables.Set(CarryGraphs.Syncs, bodies.Select(body => body.GetComponent<BSSyncedObject>()).ToList());
            variables.Set(CarryGraphs.Grips, bodies.Select(body => body.GetComponentInChildren<Collider>(true)).ToList());
            variables.Set(CarryGraphs.Seats, seats.ToList());
            variables.Set(CarryGraphs.SeatBodies, seats.Select(seat => seat.GetComponent<Rigidbody>()).ToList());
            variables.Set(CarryGraphs.Parks, bodies.Select(body => body.transform.position).ToList());
            variables.Set(CarryGraphs.Anchors, Enumerable.Range(1, Slots).Select(number => root.Find(AnchorName + number).GetComponent<BSAttachedObject>()).ToList());
            variables.Set(CarryGraphs.Root, root);
            variables.Set(CarryGraphs.OwnPlaces, Places(OverEyes, OnShoulder));
            variables.Set(CarryGraphs.SeenPlaces, Places(OverHeadBone, OnShoulder));
            variables.Set(CarryGraphs.ReachedPlaces, Places(OverEyes, ShoulderFromEyes));
            foreach (var list in new[] { CarryGraphs.Rides, CarryGraphs.Bears, CarryGraphs.RidesSince, CarryGraphs.BearerSizes, CarryGraphs.Sizes, CarryGraphs.Hands, CarryGraphs.AloneSince, CarryGraphs.BeatsAt, CarryGraphs.FarSince, CarryGraphs.UsedAt, CarryGraphs.TendedUntil }) variables.Set(list, bodies.Select(_ => 0f).ToList());
            variables.Set(CarryGraphs.Swings, bodies.Select(_ => Vector3.zero).ToList());
            for (var slot = 0; slot < Slots; slot++) variables.Set(GripName + slot, bodies[slot].transform.Find(GripName).gameObject);
            foreach (var number in CarryGraphs.Numbers) variables.Set(number, 0f);
            foreach (var flag in CarryGraphs.Flags) variables.Set(flag, false);
            foreach (var vector in CarryGraphs.Vectors) variables.Set(vector, Vector3.zero);
            foreach (var slot in new[] { CarryGraphs.At, CarryGraphs.Heard }) variables.Set(slot, 0);
            variables.Set(CarryGraphs.Mine, CarryGraphs.NoSlot);
            variables.Set(CarryGraphs.EverySeat, Mounts.EverySeat());
            variables.Set(CarryGraphs.Player, GameObject.Find(PlayerSize.Root));
            variables.Set(CarryGraphs.Stun, GameObject.Find("PhaserRange/Stun"));
            variables.Set(CarryGraphs.Water, GameObject.Find(Swimming.RootName));
        }

        static List<Vector3> Places(Vector3 head, Vector3 rightShoulder) => new List<Vector3> { head, Vector3.Scale(rightShoulder, new Vector3(-1f, 1f, 1f)), rightShoulder };

        // Put on its bearer's avatar by the bearer's own copy, and so by the app on every other. Nothing else moves it, so it can't be the synced body or the seat.
        static void Anchor(Transform root, string name, Vector3 spot)
        {
            var anchor = ExperimentParts.Child(root, name, spot);
            anchor.AddComponent<BSObjectId>();
            FacilityBuilder.Set(anchor.AddComponent<BSAttachedObject>(), tied =>
            {
                tied.FindProperty("avatarAttachmentType").intValue = (int)AvatarAttachmentType.AttachToAvatar;
                tied.FindProperty("attachmentType").intValue = (int)AttachmentType.NonPhysics;
                tied.FindProperty("autoSync").boolValue = true;
                tied.FindProperty("autoAttach").boolValue = false;
            });
        }

        // Nothing solid, so it never pushes the player inside it, and no weight to drag the hand down.
        static void Body(Transform root, string name, Vector3 spot)
        {
            var body = ExperimentParts.Child(root, name, spot);
            body.AddComponent<BSObjectId>();
            var rigid = body.AddComponent<Rigidbody>();
            (rigid.mass, rigid.useGravity) = (Kilograms, false);
            // A body with only triggers has no weight of its own to turn about.
            (rigid.automaticCenterOfMass, rigid.centerOfMass) = (false, Vector3.zero);
            (rigid.automaticInertiaTensor, rigid.inertiaTensor) = (false, Vector3.one * Inertia);
            body.AddComponent<BSWorldObject>();
            FacilityBuilder.Set(body.AddComponent<BSSyncedObject>(), synced =>
            {
                foreach (var way in new[] { "takeOwnershipOnCollision", "takeOwnershipOnProximity", "takeFromHand" }) synced.FindProperty(way).boolValue = false;
                foreach (var way in new[] { "takeOwnershipOnGrab", "kinematicIfNotOwned" }) synced.FindProperty(way).boolValue = true;
                synced.FindProperty("resetAfterSeconds").floatValue = 0f;
            });

            var grip = ExperimentParts.Child(body.transform, GripName, Vector3.zero);
            grip.layer = ColliderRoles.GrabbableLayer;
            grip.AddComponent<BSObjectId>();
            var reach = grip.AddComponent<CapsuleCollider>();
            (reach.isTrigger, reach.enabled, reach.height, reach.radius) = (true, false, GripTall, GripRadius);
            FacilityBuilder.Set(grip.AddComponent<BSGrabHandle>(), held =>
            {
                // Closes at the middle; a Cylinder closes anywhere along the line, also over their head.
                held.FindProperty("grabType").intValue = (int)BSGrabType.Ball;
                held.FindProperty("grabRadius").floatValue = HandAround;
                held.FindProperty("showRuntimeVisual").boolValue = false;
            });
            grip.AddComponent<BSHeldEvents>();
        }

        // Not synced: whoever sits on a shared thing takes it over, and that would pull it out of the hand. Every copy moves its own after the body.
        static void Seat(Transform root, string name, Vector3 spot)
        {
            var item = ExperimentParts.Child(root, name, spot);
            item.AddComponent<BSObjectId>();
            var still = item.AddComponent<Rigidbody>();
            (still.isKinematic, still.useGravity, still.interpolation) = (true, false, RigidbodyInterpolation.Interpolate);
            Mounts.TieToBody(item);
            Mounts.SeatOn(item, Vector3.down * FeetUnder, Held(), jumpsOff: true).ViewMode = SeatViewMode.UprightIndependent;
        }

        // Knees drawn up, as a pose is read when somebody sits down and this one has to do both in a hand and on a head, where dangling legs hang before the bearer's eyes.
        // The pose shrinks with the player.
        static SeatPose Held()
        {
            var pose = SeatPose.Default;
            pose.pelvisPosition = new Vector3(0f, -0.05f, 0f);
            pose.leftFootPosition = new Vector3(-0.09f, -0.15f, 0.3f);
            pose.rightFootPosition = new Vector3(0.09f, -0.15f, 0.33f);
            pose.leftFootRotation = pose.rightFootRotation = Quaternion.identity;
            pose.leftKneeHint = new Vector3(-0.13f, 0.5f, 0.35f);
            pose.rightKneeHint = new Vector3(0.13f, 0.5f, 0.35f);
            return pose;
        }

        internal static bool IsCarrier(Component part) => part.transform.root.name == Root;
    }
}
