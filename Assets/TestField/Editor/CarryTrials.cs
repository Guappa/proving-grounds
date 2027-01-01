using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using SideQuest.FlexaBody;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TestField.Building
{
    // Carries things through the Latchkey's doorways in Play mode, facing each way, and checks that the player walks on with them: one line a trip in `Temp`, END last.
    public static class CarryTrials
    {
        const float StartsAt = 2f, Settle = 0.7f, GivesUpAfter = 5f, WalksOn = 1.2f, JumpLength = 1f, GetsAway = 1.5f, Dragged = 7f, ArmsReach = 1.3f, PicksUpIn = 1f, RoomForSmall = 0.1f;
        internal static readonly Vector3 PicksUpFrom = new Vector3(0.2f, -0.3f, 0.45f);

        // The turn from the way the player looks to the way they walk, and the key that walks there.
        static readonly (string name, float turn, Key key)[] Ways = { ("ahead", 0f, Key.W), ("backwards", 180f, Key.S), ("to the right", 90f, Key.D), ("to the left", -90f, Key.A) };

        // `items` are scene paths of the colliders to hold, "" for empty hands; `approaches` the angles to the straight way in.
        public static void Start(string file, string[] items, float[] approaches, bool[] running)
        {
            var path = DoorwayTrials.Prepare(file);
            DoorwayTrials.Run(path, Trips(path, items, approaches, running));
        }

        static IEnumerator<IEnumerator> Trips(string path, string[] items, float[] approaches, bool[] running)
        {
            foreach (var item in items)
                foreach (var doorway in GameObject.Find(Latchkey.Root).GetComponentsInChildren<BSTeleporter>())
                    foreach (var way in Ways)
                        foreach (var approach in approaches)
                            foreach (var isRunning in running)
                                yield return Trip(path, item, doorway, way, approach, isRunning);
        }

        static IEnumerator Trip(string path, string item, BSTeleporter doorway, (string name, float turn, Key key) way, float approach, bool isRunning)
        {
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            var exit = doorway.LinkedPortal.transform;
            var label = $"{(item == "" ? "empty hands" : item)} | {doorway.name} | {way.name} | {approach:0} deg | {(isRunning ? "run" : "walk")} | ";
            void Say(bool isRight, string words) => File.AppendAllText(path, $"{label}{(isRight ? "ok" : "FAIL")} {words}\n");

            DoorwayTrials.Keys();
            if (hand.IsGrabbing) hand.ReleaseGrab();
            var into = Quaternion.Euler(0f, approach, 0f) * doorway.transform.forward;
            PlaySteps.Teleport(doorway.transform.position - into * StartsAt, Quaternion.Euler(0f, -way.turn, 0f) * into);
            yield return Settle;
            var held = item == "" ? null : GameObject.Find(item).GetComponent<Collider>();
            if (held != null)
            {
                for (var taking = PickUp(held); taking.MoveNext();) yield return taking.Current;
                if (!Holds(held))
                {
                    Say(false, "the hand didn't take it, so nothing was tried");
                    yield break;
                }
            }

            DoorwayTrials.Keys(isRunning ? new[] { way.key, Key.LeftShift } : new[] { way.key });
            var head = Camera.main.transform;
            var began = Time.time;
            var last = head.position;
            while (Vector3.Distance(head.position, last) < JumpLength && Time.time - began < GivesUpAfter)
            {
                last = head.position;
                yield return 0f;
            }
            if (Vector3.Distance(head.position, last) < JumpLength)
            {
                DoorwayTrials.Keys();
                Say(false, $"never went through, stopped {-DoorwayTrials.Depth(doorway.transform, head.position):0.00} m in front");
                yield break;
            }
            var landed = held != null ? DoorwayTrials.Depth(exit, held.bounds.center) : 0f;
            yield return WalksOn;
            DoorwayTrials.Keys();
            var away = -DoorwayTrials.Depth(exit, head.position);
            var hands = BSFlexaPlayer.Instance.Hands.GrabHands.Where(each => each != null).Max(each => Vector3.Distance(each.PhysicsHand.RB.position, head.position));
            var isCarried = held == null || hand.IsGrabbing && Vector3.Distance(held.bounds.center, head.position) < ArmsReach && DoorwayTrials.Depth(exit, held.bounds.center) < 0f;
            Say(away > GetsAway && away < Dragged && hands < ArmsReach && isCarried, $"walked {away:0.00} m out, hands {hands:0.00} m from the head"
                + (held == null ? "" : $", it landed {landed:0.00} m behind the film and is {-DoorwayTrials.Depth(exit, held.bounds.center):0.00} m out, {Vector3.Distance(held.bounds.center, head.position):0.00} m from the head"
                + $"{(hand.IsGrabbing ? "" : ", let go")}, passes layers {held.attachedRigidbody.excludeLayers.value}"));
        }

        // As a PC player does, out of the air in front of them. Hands back the seconds to wait.
        internal static IEnumerator PickUp(Collider held)
        {
            var eyes = Camera.main.transform;
            var body = held.attachedRigidbody;
            (body.linearVelocity, body.angularVelocity) = (Vector3.zero, Vector3.zero);
            body.transform.rotation = Quaternion.Euler(0f, eyes.eulerAngles.y, 0f);
            Physics.SyncTransforms();
            var room = Mathf.Max(0f, held.bounds.extents.z - RoomForSmall);
            body.transform.position += eyes.TransformPoint(PicksUpFrom + Vector3.forward * room) - held.bounds.center;
            Physics.SyncTransforms();
            ScreenGrabSystem.RequestPickupAt(held.bounds.center);
            yield return PicksUpIn;
        }

        internal static bool Holds(Collider held)
        {
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            return hand.IsGrabbing && hand.GrabbedCollider.attachedRigidbody == held.attachedRigidbody;
        }
    }
}
