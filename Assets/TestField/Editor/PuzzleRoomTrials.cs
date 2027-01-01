using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TestField.Building
{
    // Flies puzzle 3 and jumps at pit 1 of area 16 in Play mode, with the gun's own shots: one line a try in `Temp`, END last, every physics step in `.track`.
    // Places are in the room's own frame: X right, Y up, Z in from the way in.
    public static class PuzzleRoomTrials
    {
        const float ShotSettles = 1.3f, Settle = 0.8f, OnFloor = 0.05f, Sinks = 0.3f;
        static readonly Vector3 LedgeEye = new Vector3(-7f, 5.9f, 35.6f), LaunchPanel = new Vector3(-0.9f, PuzzleRoomShell.LaunchLedge + 1.2f, 32.15f), Rest = new Vector3(0f, 0f, 1.2f), OutOfTheWay = new Vector3(9f, 1f, 1f);

        static Transform Room => GameObject.Find(PuzzleRoom.RootName).transform;

        const float Never = 100f;

        // How a player leaves the ledge: `holds` are the keys, let go once the head is `letsGo` metres over the edge, or held until they stand on the far side.
        static readonly (string name, Key[] holds, float letsGo)[] StepsOff =
        {
            ("walks and lets go at the edge", new[] { Key.W }, 0.3f),
            ("walks on, holding forward to the landing", new[] { Key.W }, Never),
            ("sprints and lets go at the edge", new[] { Key.W, Key.LeftShift }, 0.3f),
            ("sprints on, holding forward to the landing", new[] { Key.W, Key.LeftShift }, Never),
        };

        // `pitAlong` is where the shot meets the pit's white floor, in metres from the way in. The cube goes along in the right hand if `withCube`.
        public static void StartFlights(string file, int way, float pitAlong, int times, bool withCube)
        {
            FlatDoorwayTrials.Track(file, out var path);
            DoorwayTrials.Run(path, Enumerable.Range(0, times).Select(run => Flight(path, StepsOff[way], new Vector3(-8f, -3f, pitAlong), run, withCube)).GetEnumerator());
        }

        // From each place to stand, straight at the next pit, pressing jump each distance before its edge. No doorway stands.
        public static void StartJumps(string file, Vector3[] starts, float[] leads)
        {
            FlatDoorwayTrials.Track(file, out var path);
            DoorwayTrials.Run(path, (from start in starts from lead in leads select Jump(path, start, lead)).GetEnumerator());
        }

        static IEnumerator Shoot(string path, Vector3 from, Vector3 at)
        {
            var gun = Gun();
            LatchkeyTrials.Aim(gun, Room.TransformPoint(from), Room.TransformPoint(at));
            yield return 0.1f;
            var state = Variables.Object(gun.gameObject);
            LatchkeyTrials.Press("OnGunTrigger", state.Get<GameObject>(PhaserGun.FlatScreenGrip), HandSide.RIGHT);
            yield return ShotSettles;
            if (!state.Get<bool>("good")) File.AppendAllText(path, $"FAIL the shot at {at:F1} was refused\n");
        }

        static IEnumerator Flight(string path, (string name, Key[] holds, float letsGo) way, Vector3 pitFloor, int run, bool withCube)
        {
            var label = $"{way.name}{(withCube ? " with the cube in hand" : "")}, doorway shot at d {pitFloor.z:0.0}, run {run}";
            DoorwayTrials.Keys();
            PlaySteps.Teleport(Room.TransformPoint(new Vector3(-8f, 4.5f, 33.6f)), Room.forward);
            yield return Settle;
            foreach (var at in new[] { pitFloor, LaunchPanel })
                for (var shot = Shoot(path, LedgeEye, at); shot.MoveNext();) yield return shot.Current;
            // It goes home by itself after a while, and a fixed body that leaves from beside a player throws them.
            Gun().position = Room.TransformPoint(OutOfTheWay);
            var cube = withCube ? Variables.Object(Room.Find("Game").gameObject).Get<Rigidbody>("cubeBody").GetComponentsInChildren<Collider>().First(part => !part.isTrigger) : null;
            if (withCube)
            {
                for (var taking = CarryTrials.PickUp(cube); taking.MoveNext();) yield return taking.Current;
                if (!CarryTrials.Holds(cube))
                {
                    File.AppendAllText(path, $"VOID {label}: the hand didn't take the cube\n");
                    yield break;
                }
            }
            var record = new FlatDoorwayTrials.Record();
            var unwatch = FlatDoorwayTrials.Watch(record, null);
            var holds = true;
            DoorwayTrials.Keys(way.holds);
            bool IsOver() => record.trips.Count > 0 && record.Since(record.trips[0].step) > 2f;
            for (var watching = FlatDoorwayTrials.Until(record, IsOver, 6f); watching.MoveNext();)
            {
                if (holds && record.steps.Count > 0 && (way.letsGo < Never && (record.trips.Count > 0 || In(record.Last.head).z > PuzzleRoomShell.SecondPit.yMin + way.letsGo)))
                {
                    holds = false;
                    DoorwayTrials.Keys();
                }
                yield return watching.Current;
            }
            unwatch();
            DoorwayTrials.Keys();
            FlatDoorwayTrials.WriteTrack(path, label, record);
            if (record.trips.Count == 0) File.AppendAllText(path, $"FAIL {label}: missed the doorway in the pit, ends at {In(record.Last.ball):F2}\n");
            else
            {
                var before = record.steps[record.trips[0].step - 1];
                var after = record.steps.Skip(record.trips[0].step + 3).ToArray();
                var down = after.Where(at => In(at.ball).y < OnFloor && In(at.ball).z > PuzzleRoomShell.SecondPit.yMin).Select(at => In(at.ball)).DefaultIfEmpty(In(record.Last.ball)).First();
                var isRight = down.z > PuzzleRoomShell.SecondPit.yMax && down.y > -Sinks;
                File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {label}: in at {In(before.ball):F2} at {record.steps.Take(record.trips[0].step).Max(at => at.velocity.magnitude):0.0} m/s, out at {after.Max(at => Room.InverseTransformDirection(at.velocity).z):0.00} m/s, first on the floor or in the pit at {down:F2}, ends at {In(record.Last.ball):F2}, trips {record.trips.Count}, {FlatDoorwayTrials.Rate(record)}{(withCube ? CarryTrials.Holds(cube) ? ", cube still held" : $", cube let go, at {In(cube.bounds.center):F2}" : "")}\n");
            }
            if (withCube && BSFlexaPlayer.Instance.RightGrabHand.IsGrabbing) BSFlexaPlayer.Instance.RightGrabHand.ReleaseGrab();
            PlaySteps.Teleport(Room.TransformPoint(Rest), Room.forward);
            yield return Settle;
        }

        // Still wherever it is put, as nobody holds it.
        static Transform Gun()
        {
            var gun = GameObject.Find(Latchkey.Root).transform.Find(Latchkey.GunName);
            gun.GetComponent<Rigidbody>().isKinematic = true;
            return gun;
        }

        static IEnumerator Jump(string path, Vector3 start, float lead)
        {
            DoorwayTrials.Keys();
            Gun().position = Room.TransformPoint(OutOfTheWay);
            foreach (var which in new[] { 0, 1 }) LatchkeyTrials.Tell(which, null, Vector3.zero);
            PlaySteps.Teleport(Room.TransformPoint(start), Room.forward);
            yield return Settle;
            var record = new FlatDoorwayTrials.Record();
            var unwatch = FlatDoorwayTrials.Watch(record, null);
            var jumpedAt = -1;
            var pit = start.z < PuzzleRoomShell.FirstPit.yMin ? PuzzleRoomShell.FirstPit : PuzzleRoomShell.SecondPit;
            DoorwayTrials.Keys(Key.W, Key.LeftShift);
            for (var watching = FlatDoorwayTrials.Until(record, () => jumpedAt >= 0 && record.Since(jumpedAt) > 2f, 6f); watching.MoveNext();)
            {
                if (jumpedAt < 0 && record.steps.Count > 0 && In(record.Last.ball).z > pit.yMin - lead)
                {
                    jumpedAt = record.steps.Count - 1;
                    DoorwayTrials.Keys(Key.W, Key.LeftShift, Key.Space);
                }
                yield return watching.Current;
            }
            unwatch();
            DoorwayTrials.Keys();
            var label = $"from {start:F1}, sprint and jump {lead:0.0} m before the edge";
            FlatDoorwayTrials.WriteTrack(path, label, record);
            if (jumpedAt < 0) File.AppendAllText(path, $"VOID {label}: never got to the edge, ends at {In(record.Last.ball):F2}\n");
            else
            {
                var air = record.steps.Skip(jumpedAt).Select(at => In(at.ball)).ToArray();
                var reached = air.TakeWhile(at => at.y > -OnFloor).Last();
                var isAcross = In(record.Last.ball).z > pit.yMax && In(record.Last.ball).y > -OnFloor;
                File.AppendAllText(path, $"{(isAcross ? "ACROSS" : "ok, falls in")} {label}: {Vector3.ProjectOnPlane(record.steps[jumpedAt].ballVelocity, Vector3.up).magnitude:0.0} m/s at the jump, feet up {air.Max(at => at.y):0.00} m, back at floor height at d {reached.z:0.00}, ends at {In(record.Last.ball):F2}\n");
            }
            PlaySteps.Teleport(Room.TransformPoint(Rest), Room.forward);
            yield return Settle;
        }

        static Vector3 In(Vector3 spot) => Room.InverseTransformPoint(spot);
    }
}
