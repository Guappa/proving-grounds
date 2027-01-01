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
    // Meets the player's body and hand with things that can be picked up, in Play mode: one line a check in `Temp`, END last.
    public static class HandsOnlyTrials
    {
        const float Settle = 0.8f, FallsWithin = 3f, Ahead = 1f, WalkSeconds = 1f, Watched = 0.8f, ThrownAt = 8f, ThrownFrom = 1.5f, ChestUnder = 0.25f, AtHand = 3f, HandGap = 0.25f, FallsFrom = 0.4f;
        // The SDK feels for the ground under a player with a ray, which takes a passing thing for a floor: the view bobs, whatever it weighs.
        const float BobsAtMost = 0.2f;
        // Hands hang in front of the body and may catch what falls there.
        const float BehindHands = 0.2f;
        const float RisesAtMost = 0.06f, SlowsAtMost = 0.2f, MovesAtMost = 0.06f, StaysWithin = 0.05f, SinksAtMost = 0.03f, TurnedBy = 0.5f;
        static readonly Vector3 Hall = new Vector3(-6f, 0f, 14f);

        static Transform Head => Camera.main.transform;
        static GrabHand Hand => BSFlexaPlayer.Instance.RightGrabHand;

        // Walks at one large thing with each weight, to find what a player's hands can push along. `ThingSize` has to be off.
        public static void StartWeights(string file, string thing, params float[] kilograms)
        {
            var path = DoorwayTrials.Prepare(file);
            DoorwayTrials.Run(path, Weights(path, GameObject.Find(thing).GetComponent<Rigidbody>(), kilograms));
        }

        static IEnumerator<IEnumerator> Weights(string path, Rigidbody body, float[] kilograms)
        {
            foreach (var weight in kilograms)
            {
                body.mass = weight;
                yield return ResizerTrials.Flat(WalksThrough(path, body));
            }
        }

        // `parts` separated by commas: walk, under, drop, throw, chest (small things only), carry, hand, ghost. `things` are scene paths of their bodies.
        public static void Start(string file, string parts, params string[] things)
        {
            var path = DoorwayTrials.Prepare(file);
            DoorwayTrials.Run(path, Trials(path, parts.Split(','), things));
        }

        static IEnumerator<IEnumerator> Trials(string path, string[] parts, string[] things)
        {
            var trials = new Dictionary<string, Func<string, Rigidbody, IEnumerator>>
                { ["walk"] = WalksThrough, ["under"] = StandsIn, ["drop"] = FallsOnHead, ["throw"] = HitsChest, ["chest"] = HeldAtChest, ["carry"] = Carried, ["hand"] = MeetsHand, ["ghost"] = Ghost };
            foreach (var thing in things)
            {
                var body = GameObject.Find(thing).GetComponent<Rigidbody>();
                foreach (var part in parts) yield return ResizerTrials.Flat(trials[part](path, body));
                yield return PutAside(body);
            }
        }

        static void Say(string path, bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");

        static IEnumerator PutAside(Rigidbody body)
        {
            Stand(body, Hall + new Vector3(0f, 0.5f, 6f), body.rotation);
            yield return 0f;
        }

        static float PlayerSize => BSScene.Instance().settings.PlayerScale;

        // Out of the way, however large it is: up, as whatever falls under the land is sent home.
        static void PutAway(Rigidbody body)
        {
            Stand(body, Hall + Vector3.up * 50f, Quaternion.identity);
            body.isKinematic = true;
        }

        static Bounds Solid(Rigidbody body)
        {
            var solids = body.GetComponentsInChildren<Collider>().Where(solid => !solid.isTrigger && solid.enabled).ToArray();
            var box = solids[0].bounds;
            foreach (var solid in solids) box.Encapsulate(solid.bounds);
            return box;
        }

        static void Stand(Rigidbody body, Vector3 spot, Quaternion turn)
        {
            var synced = body.GetComponent<BSSyncedObject>();
            if (synced != null) synced._TakeOwnership();
            body.isKinematic = false;
            body.transform.SetPositionAndRotation(spot, turn);
            (body.position, body.rotation) = (spot, turn);
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        // Its middle over `spot`, its lowest point `over` above the floor.
        static void Lay(Rigidbody body, Vector3 spot, float over)
        {
            Stand(body, spot, Quaternion.identity);
            var box = Solid(body);
            Stand(body, spot + new Vector3(spot.x - box.center.x, over - box.min.y, spot.z - box.center.z), Quaternion.identity);
        }

        static void PutMiddle(Rigidbody body, Vector3 middle)
        {
            var spot = body.position + middle - Solid(body).center;
            body.transform.position = body.position = spot;
        }

        static IEnumerator Arrive()
        {
            DoorwayTrials.Keys();
            if (Hand.IsGrabbing) Hand.ReleaseGrab();
            PlaySteps.Teleport(Hall, Vector3.forward);
            yield return Settle;
        }

        static Vector3 Flat(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up);

        static IEnumerator WalksThrough(string path, Rigidbody body)
        {
            var paces = new float[2];
            for (var isThere = 0; isThere < 2; isThere++)
            {
                PutAway(body);
                yield return Arrive();
                if (isThere == 1) Lay(body, Flat(Head.position) + Vector3.forward * (Ahead * PlayerSize + Solid(body).extents.z), 0.01f);
                yield return Settle;
                var (from, lay) = (Head.position, body.position);
                var isInPlace = isThere == 0 || Mathf.Abs(Solid(body).min.y) < StaysWithin && lay.z > from.z;
                var rise = 0f;
                DoorwayTrials.Keys(Key.W);
                for (var began = Time.time; Time.time - began < WalkSeconds;)
                {
                    rise = Mathf.Max(rise, Head.position.y - from.y);
                    yield return 0f;
                }
                DoorwayTrials.Keys();
                paces[isThere] = Flat(Head.position - from).magnitude;
                if (isThere == 0) continue;
                var pushed = Flat(body.position - lay).magnitude;
                Say(path, isInPlace && rise < RisesAtMost && Mathf.Abs(paces[1] - paces[0]) < SlowsAtMost && pushed < StaysWithin,
                    $"walk | {body.name}, {body.mass:0.0} kg | {paces[1]:0.00} m in {WalkSeconds:0.0} s, {paces[0]:0.00} without it, head rose {rise:0.00} m, it moved {pushed:0.00} m{(isInPlace ? "" : ", but it never lay in the way")}");
            }
        }

        static IEnumerator StandsIn(string path, Rigidbody body)
        {
            Stand(body, Hall + new Vector3(4f, 0.5f, 4f), Quaternion.identity);
            yield return Arrive();
            var tall = Head.position.y;
            Lay(body, Flat(Head.position), 0.01f);
            var top = Solid(body).max.y;
            PlaySteps.Teleport(Hall + Vector3.up * top, Vector3.forward);
            yield return FallsWithin;
            var over = Head.position.y - tall;
            Say(path, Mathf.Abs(over) < RisesAtMost, $"under the feet | {body.name}, {top:0.00} m tall | head {over:0.00} m over its own height");
        }

        static IEnumerator FallsOnHead(string path, Rigidbody body)
        {
            yield return Sway();
            yield return Arrive();
            var from = Head.position;
            Lay(body, Flat(from) + Vector3.back * BehindHands, from.y + FallsFrom);
            yield return Pushed(path, body, from, "dropped on the head");
            yield return Settle;
            var low = Solid(body).min.y;
            Say(path, low > -SinksAtMost && low < SinksAtMost * 2f, $"  lands on the floor | {body.name} | lowest point {low:0.000} m");
        }

        static IEnumerator HitsChest(string path, Rigidbody body)
        {
            yield return Sway();
            yield return Arrive();
            var from = Head.position;
            var chest = from + Vector3.down * (ChestUnder * from.y);
            Lay(body, Flat(from) + Vector3.forward * ThrownFrom, 0f);
            PutMiddle(body, chest + Vector3.forward * ThrownFrom);
            body.linearVelocity = Vector3.back * ThrownAt;
            yield return Pushed(path, body, from, "thrown at the chest");
            Say(path, body.position.z < from.z - ThrownFrom / 3f, $"  flies on behind | {body.name} | {from.z - body.position.z:0.00} m behind the player");
        }

        static float sways;

        // The head sways a little after a teleport, so the same moment is measured with nothing there.
        static IEnumerator Sway()
        {
            yield return Arrive();
            var from = Head.position;
            sways = 0f;
            for (var began = Time.time; Time.time - began < Watched;)
            {
                sways = Mathf.Max(sways, Vector3.Distance(Head.position, from));
                yield return 0f;
            }
        }

        // The same drop and throw with everything the thing touches switched off.
        static IEnumerator Ghost(string path, Rigidbody body)
        {
            body.detectCollisions = false;
            yield return FallsOnHead(path, body);
            yield return HitsChest(path, body);
            body.detectCollisions = true;
        }

        static IEnumerator Pushed(string path, Rigidbody body, Vector3 from, string how)
        {
            var most = 0f;
            var way = Vector3.zero;
            var after = 0f;
            for (var began = Time.time; Time.time - began < Watched;)
            {
                if (Vector3.Distance(Head.position, from) > most)
                {
                    way = Head.position - from;
                    most = way.magnitude;
                    after = Time.time - began;
                }
                yield return 0f;
            }
            Say(path, Flat(way).magnitude < MovesAtMost && most < BobsAtMost, $"{how} | {body.name}, {body.mass:0.0} kg | head moved {most:0.000} m, {sways:0.000} with nothing there, {way.x:0.000} {way.y:0.000} {way.z:0.000} after {after:0.00} s");
        }

        static IEnumerator HeldAtChest(string path, Rigidbody body)
        {
            yield return Arrive();
            var solid = body.GetComponentsInChildren<Collider>().First(each => !each.isTrigger && each.enabled);
            Stand(body, body.position, body.rotation);
            for (var taking = CarryTrials.PickUp(solid); taking.MoveNext();) yield return taking.Current;
            if (!CarryTrials.Holds(solid))
            {
                Say(path, false, $"held | {body.name} | the hand didn't take it, so nothing was tried");
                yield break;
            }
            var from = Head.position;
            var most = 0f;
            for (var began = Time.time; Time.time - began < Watched;)
            {
                PutMiddle(body, Head.position + Vector3.down * (ChestUnder * from.y));
                most = Mathf.Max(most, Vector3.Distance(Head.position, from));
                yield return 0f;
            }
            var isHeld = CarryTrials.Holds(solid);
            Hand.ReleaseGrab();
            Say(path, most < MovesAtMost, $"held in the chest | {body.name} | head moved {most:0.000} m{(isHeld ? "" : ", let go")}");
        }

        // Taken up and walked with, as a player does it.
        static IEnumerator Carried(string path, Rigidbody body)
        {
            yield return Arrive();
            var solid = body.GetComponentsInChildren<Collider>().First(each => !each.isTrigger && each.enabled);
            Stand(body, body.position, body.rotation);
            for (var taking = CarryTrials.PickUp(solid); taking.MoveNext();) yield return taking.Current;
            var isTaken = CarryTrials.Holds(solid);
            var from = Head.position;
            var most = 0f;
            for (var began = Time.time; Time.time - began < Watched;)
            {
                most = Mathf.Max(most, Vector3.Distance(Head.position, from));
                yield return 0f;
            }
            var start = Head.position;
            DoorwayTrials.Keys(Key.W);
            yield return WalkSeconds;
            DoorwayTrials.Keys();
            var walked = Flat(Head.position - start).magnitude;
            var isHeld = CarryTrials.Holds(solid);
            Hand.ReleaseGrab();
            Say(path, isTaken && isHeld && most < BobsAtMost, $"carried | {body.name}, {body.mass:0.0} kg | taken {isTaken}, still held {isHeld}, head moved {most:0.000} m standing, walked {walked:0.00} m with it");
        }

        // Thrown at the open right hand: a hand that still meets it turns it back or is knocked aside.
        static IEnumerator MeetsHand(string path, Rigidbody body)
        {
            yield return Arrive();
            var palm = Hand.PhysicsHand.RB;
            var away = Vector3.right;
            Stand(body, Hall + new Vector3(4f, 0.5f, 4f), Quaternion.identity);
            PutMiddle(body, palm.position + away * (Solid(body).extents.x + HandGap));
            var hadGravity = body.useGravity;
            body.useGravity = false;
            body.linearVelocity = -away * AtHand;
            var knocked = 0f;
            var slowest = AtHand;
            var at = palm.position;
            for (var began = Time.time; Time.time - began < 0.3f;)
            {
                knocked = Mathf.Max(knocked, Vector3.Distance(palm.position, at));
                slowest = Mathf.Min(slowest, -body.linearVelocity.x);
                yield return 0f;
            }
            body.useGravity = hadGravity;
            Say(path, slowest < AtHand - TurnedBy || knocked > MovesAtMost, $"thrown at the hand | {body.name} | slowed from {AtHand:0.0} to {slowest:0.0} m/s, hand knocked {knocked:0.00} m");
        }
    }
}
