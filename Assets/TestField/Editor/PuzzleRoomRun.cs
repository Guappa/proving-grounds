using System;
using System.Collections;
using System.IO;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TestField.Building
{
    // Goes through area 16 from the way in to the lamp as a player does: on foot with W held, every shot fired from the player's own eyes and the cube carried in the hand.
    // The script turns the player, picks the places and holds the gun. One line a step in `Temp`, END last. Places are in the room's frame: X right, Y up, Z in from the way in.
    public static class PuzzleRoomRun
    {
        const float Turns = 0.35f, Arrives = 0.3f, Shoots = 0.9f, EyeHeight = 1.57f, Steps = 6f, ArmsLength = 0.55f;
        static readonly Vector3 OnLedge = new Vector3(-10.5f, 5.4f, 29.4f), OnLastLedge = new Vector3(-10.5f, 6.6f, 34.15f);

        static Transform Room => GameObject.Find(PuzzleRoom.RootName).transform;
        static VariableDeclarations Game => Variables.Object(Room.Find("Game").gameObject);
        static Transform Gun => GameObject.Find(Latchkey.Root).transform.Find(Latchkey.GunName);
        static Vector3 Head => Room.InverseTransformPoint(Camera.main.transform.position);
        static Vector3 Cube => Room.InverseTransformPoint(Game.Get<Rigidbody>("cubeBody").position);

        public static void Start(string file, int times)
        {
            var path = DoorwayTrials.Prepare(file);
            DoorwayTrials.Run(path, Enumerable.Range(0, times).Select(run => Through(path, run)).GetEnumerator());
        }

        static IEnumerator Through(string path, int run)
        {
            var began = Time.time;
            foreach (var step in new Func<IEnumerator>[] { () => Reset(), () => GetAcross(path), () => FetchCube(path), () => HoldDoor(path), () => Fly(path) })
            {
                for (var doing = step(); doing.MoveNext();) yield return doing.Current;
                if (File.ReadLines(path).Any(line => line.StartsWith("FAIL"))) yield break;
            }
            var isThere = Game.Get<GameObject>("lampReached").activeSelf;
            Say(path, isThere, $"run {run} in {Time.time - began:0} s: lamp {(isThere ? "green" : "amber")}, head at {Head:F1}");
        }

        static IEnumerator Reset()
        {
            DoorwayTrials.Keys();
            // After a session with a second editor nobody has them, and what isn't ours is pulled back to where it lay.
            foreach (var thing in new[] { Gun, Game.Get<GameObject>("cube").transform }) thing.GetComponent<BSSyncedObject>()._TakeOwnership();
            var button = Game.Get<GameObject>("resetButton").transform;
            PlaySteps.Teleport(button.position - button.parent.forward * 0.7f - Vector3.up * (button.position.y - Room.position.y), button.parent.forward);
            yield return Turns;
            BSScene.Instance().Click(button.gameObject, button.GetComponent<Collider>().bounds.center, Vector3.up);
            yield return Turns;
            PlaySteps.Teleport(Room.TransformPoint(new Vector3(0f, 0f, 1.5f)), Room.forward);
            yield return Shoots;
        }

        static IEnumerator GetAcross(string path)
        {
            foreach (var act in new[]
            {
                Walk(-8.4f, 1.8f), Walk(-8.2f, 6.1f), Shoot(path, new Vector3(-10.5f, 1.2f, 6.1f)), Shoot(path, new Vector3(-6.4f, 1.2f, 16.85f)), WalkUntil(-11.5f, 6.1f, () => Head.z > 13f), Walk(3f, 14.5f), Walk(4f, 15.5f), Walk(4f, 19f),
            })
                while (act.MoveNext()) yield return act.Current;
            Say(path, Head.z > 18f && Head.y > 1f, $"1 across the pit, head at {Head:F1}");
        }

        static IEnumerator FetchCube(string path)
        {
            foreach (var act in new[] { Walk(8f, 22f), Shoot(path, new Vector3(10.5f, 1.2f, 22f)), Walk(9.6f, 29.6f), Shoot(path, OnLedge), Walk(8.5f, 22f), WalkUntil(12f, 22f, () => Head.x < -5f), Walk(-4.4f, 27.3f) })
                while (act.MoveNext()) yield return act.Current;
            Say(path, Head.y > 4.5f, $"2 up on the cube's ledge, head at {Head:F1}, cube at {Cube:F1}");
            // Walking into the cube climbs over it, so it comes down in the hand.
            var solid = CubeSolid();
            for (var near = Walk(-3.6f, 27.3f); near.MoveNext();) yield return near.Current;
            for (var taking = CarryTrials.PickUp(solid); taking.MoveNext();) yield return taking.Current;
            var isTaken = CarryTrials.Holds(solid);
            for (var down = WalkUntil(1f, 27.3f, () => Head.y < 2f && Head.x > -1f); down.MoveNext();) yield return down.Current;
            Say(path, isTaken && CarryTrials.Holds(solid) && Head.y < 2f, $"2 down from the ledge with the cube {(CarryTrials.Holds(solid) ? "in the hand" : "lost")}, cube at {Cube:F1}, head at {Head:F1}");
        }

        static IEnumerator HoldDoor(string path)
        {
            var solid = CubeSolid();
            var plate = PuzzleRoom.PlateSpot;
            for (var carry = WalkUntil(plate.x, plate.z, () => Flat(Cube - plate).magnitude < 0.3f || Flat(Head - plate).magnitude < ArmsLength); carry.MoveNext();) yield return carry.Current;
            if (CarryTrials.Holds(solid)) BSFlexaPlayer.Instance.RightGrabHand.ReleaseGrab();
            yield return Shoots;
            for (var away = Walk(plate.x + 2f, plate.z + 1.5f); away.MoveNext();) yield return away.Current;
            yield return 2f;
            Say(path, Game.Get<bool>("cubeHolds") && Game.Get<float>("opened") > 0.98f, $"2 cube set down at {Cube:F1}, door {Game.Get<float>("opened"):0.00} open");
            foreach (var act in new[] { Walk(6.5f, 30f), Walk(6.5f, 34.6f) })
                while (act.MoveNext()) yield return act.Current;
            Say(path, Head.z > 34f, $"2 through the door, head at {Head:F1}");
        }

        static Collider CubeSolid() => Game.Get<Rigidbody>("cubeBody").GetComponentsInChildren<Collider>().First(part => !part.isTrigger);

        static IEnumerator Fly(string path)
        {
            foreach (var act in new[] { Walk(9.3f, 34.3f), Shoot(path, OnLastLedge), Walk(3.2f, 35.2f), Shoot(path, new Vector3(3.2f, 1.2f, 32.15f)), WalkUntil(3.2f, 30f, () => Head.x < -5f), Walk(-7.6f, 35.5f) })
                while (act.MoveNext()) yield return act.Current;
            Say(path, Head.y > 5f, $"3 up on the ledge, head at {Head:F1}");
            foreach (var act in new[] { Shoot(path, new Vector3(-8f, -3f, 40f)), Shoot(path, new Vector3(-0.9f, PuzzleRoomShell.LaunchLedge + 1.2f, 32.15f)), Walk(-8f, 33.4f), WalkUntil(-8f, 60f, () => Head.x > -5f && Head.z > 43f && Head.y < 2f, 9f) })
                while (act.MoveNext()) yield return act.Current;
            yield return Shoots;
            Say(path, Head.z > PuzzleRoomShell.SecondPit.yMax && Head.y > 1f, $"3 flown over the pit, head at {Head:F1}");
            for (var lamp = Walk(0f, 44.8f); lamp.MoveNext();) yield return lamp.Current;
            yield return Shoots;
        }

        static IEnumerator Walk(float x, float z) => WalkUntil(x, z, () => Flat(Head - new Vector3(x, 0f, z)).magnitude < Arrives);

        // Turns where the player stands, then holds W. A doorway turns the player itself, so nothing steers on the way.
        static IEnumerator WalkUntil(float x, float z, Func<bool> isThere, float seconds = Steps)
        {
            if (isThere()) yield break;
            var from = Head;
            var way = Flat(new Vector3(x, 0f, z) - from);
            PlaySteps.Teleport(Room.TransformPoint(new Vector3(from.x, from.y - EyeHeight, from.z)), Room.TransformDirection(way.normalized));
            yield return Turns;
            DoorwayTrials.Keys(Key.W);
            for (var began = Time.time; !isThere() && Time.time - began < seconds;) yield return 0f;
            DoorwayTrials.Keys();
            yield return Turns;
        }

        static IEnumerator Shoot(string path, Vector3 at)
        {
            var gun = Gun;
            var from = Head;
            // Fired as soon as it is aimed: in no hand it falls, and tumbles off the player's own body.
            LatchkeyTrials.Aim(gun, Room.TransformPoint(from), Room.TransformPoint(at));
            var state = Variables.Object(gun.gameObject);
            LatchkeyTrials.Press("OnGunTrigger", state.Get<GameObject>(PhaserGun.FlatScreenGrip), HandSide.RIGHT);
            yield return Shoots;
            if (!state.Get<bool>("good")) Say(path, false, $"shot from {from:F1} at {at:F1} refused");
            // Out of the way of the walk, high over the room.
            gun.position = Room.TransformPoint(new Vector3(0f, 8f, 20f));
        }

        static Vector3 Flat(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up);

        static void Say(string path, bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");
    }
}
