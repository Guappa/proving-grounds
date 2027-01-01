using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TestField.Building
{
    // Falls, walks and is flung through the Latchkey's own doorways on real floors, ceilings and walls in Play mode: one line a trip in `Temp`, END last, every physics step in `.track`.
    public static class LatchkeyFallTrials
    {
        sealed class Trip
        {
            public string name;
            public (Vector3 spot, Vector3 outward) one, two;
            public Vector3 from, facing = Vector3.forward;
            public float seconds = 6f, keysFrom;
            public Key[] keys = new Key[0];
            // Where the second doorway goes in mid-trip, and when.
            public (Vector3 spot, Vector3 outward)? movedTo;
            public float movesAt;
            // Both doorways are put away at `movesAt`, as a game that starts over does.
            public bool closes;
            public string item = "";
            public Func<FlatDoorwayTrials.Record, bool> isRight;
            public Func<FlatDoorwayTrials.Record, bool> isOver = _ => false;
        }

        const float Grows = 1.2f, Settle = 0.8f, Standing = 1.4f, StandingAtMost = 2.1f;
        // In the arrival hall: a free place on its ceiling, the floor below it, a second floor place and a wall.
        static readonly Vector3 Hole = new Vector3(2.1f, 0f, 21f), Aside = new Vector3(-2.1f, 0f, 21f), WallFoot = new Vector3(11.8f, 0f, 20f), Rest = new Vector3(0f, 0f, 10f), LowHole = new Vector3(-19.5f, 0f, -24f);
        static readonly (Vector3, Vector3) Floor = (Hole, Vector3.up), OtherFloor = (Aside, Vector3.up), Ceiling = (Hole + Vector3.up * FacilityLayout.HallHeight, Vector3.down), Wall = (WallFoot, Vector3.left), LowFloor = (LowHole, Vector3.up), LowCeiling = (LowHole + Vector3.up * 6f, Vector3.down);

        // `only` is part of the names of the trips to make, "" for all of them. `item` is the scene path of a collider to hold where a trip asks for one.
        public static void Start(string file, string only, string item)
        {
            FlatDoorwayTrials.Track(file, out var path);
            DoorwayTrials.Run(path, Trips(item).Where(trip => trip.name.Contains(only)).Select(trip => Make(path, trip)).GetEnumerator());
        }

        static bool Stands(FlatDoorwayTrials.Record record) => record.Last.head.y > Standing && record.Last.head.y < StandingAtMost && !record.isRespawned;

        static IEnumerable<Trip> Trips(string item)
        {
            var above = Hole + Vector3.up * 0.5f;
            bool Falls(FlatDoorwayTrials.Record record) => !record.isRespawned && record.trips.Count > 8 && record.steps.Min(at => at.head.y) > -5f && record.steps.Skip(5).All(at => new Vector2(at.head.x - record.steps[5].head.x, at.head.z - record.steps[5].head.z).magnitude < 3f);
            yield return new Trip { name = "endless", one = Floor, two = Ceiling, from = above, seconds = 60f, isRight = Falls };
            yield return new Trip { name = "endless, 6 m hall", one = LowFloor, two = LowCeiling, from = LowHole + Vector3.up * 0.5f, seconds = 60f, isRight = Falls };
            yield return new Trip { name = "endless, holding", one = Floor, two = Ceiling, from = above, seconds = 60f, item = item, isRight = Falls };
            yield return new Trip { name = "endless, near the edge", one = Floor, two = Ceiling, from = above + Vector3.right * 0.75f, seconds = 6f, isRight = Falls };
            yield return new Trip { name = "endless, then steered out", one = Floor, two = Ceiling, from = above, seconds = 12f, keysFrom = 3f, keys = new[] { Key.W }, isRight = record => Stands(record) && record.trips.Count > 2 };
            yield return new Trip { name = "endless, then the ceiling shot elsewhere", one = Floor, two = Ceiling, from = above, seconds = 6f, movedTo = Wall, movesAt = 2f, isRight = record => Stands(record) && record.trips.Count > 2 };
            yield return new Trip { name = "floor to wall", one = Floor, two = Wall, from = Hole + Vector3.up * 5f, seconds = 4f, isRight = record => Stands(record) && record.trips.Count > 0 };
            yield return new Trip { name = "floor to wall, walked in", one = Floor, two = Wall, from = Hole + Vector3.back * 3f, seconds = 4f, keys = new[] { Key.W }, isRight = record => Stands(record) && record.trips.Count > 0, isOver = record => record.trips.Count > 0 && record.Since(record.trips[0].step) > 1f };
            yield return new Trip { name = "floor to wall, run at", one = Floor, two = Wall, from = Hole + new Vector3(-3f, 0f, -3f), facing = new Vector3(1f, 0f, 1f).normalized, seconds = 4f, keys = new[] { Key.W, Key.LeftShift }, isRight = record => Stands(record) && record.trips.Count > 0, isOver = record => record.trips.Count > 0 && record.Since(record.trips[0].step) > 1f };
            yield return new Trip { name = "wall to floor", one = Floor, two = Wall, from = WallFoot + Vector3.left * 3f, facing = Vector3.right, seconds = 3f, keys = new[] { Key.W }, isRight = Stands, isOver = record => record.trips.Count > 0 && record.Since(record.trips[0].step) > 0.6f };
            yield return new Trip { name = "wall to ceiling", one = Ceiling, two = Wall, from = WallFoot + Vector3.left * 3f, facing = Vector3.right, seconds = 5f, keys = new[] { Key.W }, isRight = record => Stands(record) && record.trips.Count > 0, isOver = record => record.trips.Count > 0 && record.Since(record.trips[0].step) > 3f };
            yield return new Trip { name = "floor to floor, stepped in", one = Floor, two = OtherFloor, from = Hole + Vector3.back * 3f, seconds = 4f, keys = new[] { Key.W }, isRight = record => Stands(record) && record.trips.Count > 0, isOver = record => record.trips.Count > 0 && record.Since(record.trips[0].step) > 0.6f };
            yield return new Trip { name = "floor to floor, from 6 m", one = Floor, two = OtherFloor, from = Hole + Vector3.up * 6f, seconds = 8f, isRight = record => !record.isRespawned && record.trips.Count > 2 };
            foreach (var after in new[] { 0.2f, 0.35f, 0.5f })
                yield return new Trip { name = $"both closed {after:0.00} s into a hole", one = Floor, two = Wall, from = above, seconds = 3f, closes = true, movesAt = after, isRight = Stands };
            foreach (var after in new[] { 0.7f, 0.8f, 0.9f, 1f })
                yield return new Trip { name = $"both closed {after:0.00} s into a walk through a wall", one = Floor, two = Wall, from = WallFoot + Vector3.left * 3f, facing = Vector3.right, seconds = 3f, keys = new[] { Key.W }, closes = true, movesAt = after, isRight = Stands };
            yield return new Trip { name = "standing beside the hole", one = Floor, two = Ceiling, from = Hole + Vector3.back * 1.5f, seconds = 3f, isRight = record => Stands(record) && record.trips.Count == 0 };
            yield return new Trip { name = "floor with the other put away", one = Floor, two = (LatchkeyDoorways.Parked, Vector3.zero), from = above, seconds = 2f, isRight = record => Stands(record) && record.trips.Count == 0 };
        }

        static void Put(int which, (Vector3 spot, Vector3 outward) place) => LatchkeyTrials.Tell(which, place.outward == Vector3.zero ? (Vector3?)null : place.spot, place.outward);

        static IEnumerator Make(string path, Trip trip)
        {
            var held = trip.item == "" ? null : GameObject.Find(trip.item).GetComponent<Collider>();
            // The teleport keeps whatever speed the trip before ended with.
            BS.BSScene.Instance().events.OnTeleport.Invoke(Rest, Vector3.zero, true, false);
            yield return Settle;
            if (held != null)
            {
                for (var taking = CarryTrials.PickUp(held); taking.MoveNext();) yield return taking.Current;
                if (!CarryTrials.Holds(held))
                {
                    File.AppendAllText(path, trip.name + " | VOID the hand didn't take it, so nothing was tried\n");
                    yield break;
                }
            }
            Put(0, trip.one);
            Put(1, trip.two);
            yield return Grows;
            PlaySteps.Teleport(trip.from, trip.facing);
            var record = new FlatDoorwayTrials.Record();
            var unwatch = FlatDoorwayTrials.Watch(record, held);
            var began = Time.time;
            var hasMoved = trip.movedTo == null && !trip.closes;
            var presses = trip.keys.Length > 0;
            try
            {
                for (var watching = FlatDoorwayTrials.Until(record, () => trip.isOver(record), trip.seconds); watching.MoveNext();)
                {
                    if (presses && Time.time - began > trip.keysFrom)
                    {
                        presses = false;
                        DoorwayTrials.Keys(trip.keys);
                    }
                    if (!hasMoved && Time.time - began > trip.movesAt)
                    {
                        hasMoved = true;
                        if (trip.closes) Put(0, (Vector3.zero, Vector3.zero));
                        Put(1, trip.movedTo ?? (Vector3.zero, Vector3.zero));
                    }
                    yield return watching.Current;
                }
                File.AppendAllText(path, $"{(trip.isRight(record) ? "ok" : "FAIL")} {trip.name} | {Told(record)}{(held == null ? "" : $", {(CarryTrials.Holds(held) ? "still held" : "LET GO")}, hand to thing at most {record.steps.Max(at => at.gap):0.00} m")}\n");
                FlatDoorwayTrials.WriteTrack(path, trip.name, record);
            }
            finally
            {
                unwatch();
                DoorwayTrials.Keys();
                Put(0, (Vector3.zero, Vector3.zero));
                Put(1, (Vector3.zero, Vector3.zero));
                PlaySteps.Teleport(Rest, Vector3.forward);
                if (held != null) BSFlexaPlayer.Instance.RightGrabHand.ReleaseGrab();
            }
            yield return Settle;
        }

        // Falls into the floor from each height and comes out of a wall over a ledge that is there only for this.
        public static void StartFlings(string file, float[] heights, int times, float ledgeUp, float ledgeDeep)
        {
            FlatDoorwayTrials.Track(file, out var path);
            DoorwayTrials.Run(path, new[] { Flings(path, heights, times, ledgeUp, ledgeDeep) }.AsEnumerable().GetEnumerator());
        }

        static IEnumerator Flings(string path, float[] heights, int times, float ledgeUp, float ledgeDeep)
        {
            Physics.Raycast(WallFoot + new Vector3(-1f, ledgeUp + 0.5f, 0f), Vector3.right, out var wall, 5f, 1 << LatchkeyGraphs.WallLayer);
            var foot = new Vector3(wall.point.x, ledgeUp, WallFoot.z);
            var ledge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            (ledge.layer, ledge.transform.position, ledge.transform.localScale) = (0, foot + new Vector3(-ledgeDeep / 2f, -0.1f, 0f), new Vector3(ledgeDeep, 0.2f, 3f));
            // The hall is too low for the highest falls, so its ceiling is out of the way meanwhile.
            var roof = Physics.OverlapBox(Hole + Vector3.up * 10f, new Vector3(1f, 1.2f, 1f), Quaternion.identity, 1 | 1 << LatchkeyGraphs.WallLayer, QueryTriggerInteraction.Ignore);
            foreach (var slab in roof) slab.enabled = false;
            Put(0, Floor);
            Put(1, (foot, Vector3.left));
            yield return Grows;
            foreach (var height in heights)
            {
                var speeds = new List<float>();
                var lands = new List<float>();
                var touched = 0;
                for (var run = 0; run < times; run++)
                {
                    BS.BSScene.Instance().events.OnTeleport.Invoke(Hole + Vector3.up * height, Vector3.zero, true, false);
                    var record = new FlatDoorwayTrials.Record();
                    var unwatch = FlatDoorwayTrials.Watch(record, null);
                    for (var watching = FlatDoorwayTrials.Until(record, () => false, 4f); watching.MoveNext();) yield return watching.Current;
                    unwatch();
                    FlatDoorwayTrials.WriteTrack(path, $"fling {height:0.0} m, run {run}", record);
                    if (record.trips.Count == 0) { File.AppendAllText(path, $"FAIL {height:0.0} m, run {run}: never went through\n"); continue; }
                    var after = record.steps.Skip(record.trips[0].step + 3).ToArray();
                    speeds.Add(new Vector2(after[0].velocity.x, after[0].velocity.z).magnitude);
                    if (after.Any(at => at.ball.x > foot.x - ledgeDeep && Mathf.Abs(at.ball.y - ledgeUp) < 0.05f)) touched++;
                    var down = after.Where(at => at.ball.y < 0.05f).Take(1).ToArray();
                    if (down.Length > 0) lands.Add(foot.x - down[0].ball.x);
                }
                string Spread(List<float> values) => values.Count == 0 ? "never" : $"{values.Average():0.00} ({values.Min():0.00} to {values.Max():0.00})";
                File.AppendAllText(path, $"from {height:0.0} m: out at {Spread(speeds)} m/s, reaches the ground {Spread(lands)} m from the wall in {lands.Count} of {times}, feet touch the ledge in {touched}\n");
            }
            Put(0, (Vector3.zero, Vector3.zero));
            Put(1, (Vector3.zero, Vector3.zero));
            PlaySteps.Teleport(Rest, Vector3.forward);
            foreach (var slab in roof) slab.enabled = true;
            UnityEngine.Object.Destroy(ledge);
        }

        static string Told(FlatDoorwayTrials.Record record)
        {
            var trips = record.trips.Where(trip => trip.step > 0 && trip.step < record.steps.Count).Take(14).Select(trip => $"{record.steps[trip.step - 1].velocity:F1} to {record.steps[trip.step].velocity:F1}");
            return $"{record.trips.Count} teleports in {record.Last.time - record.steps[0].time:0.0} s{(record.isRespawned ? ", THE FALL NET CAME" : "")}, top speed {record.steps.Max(at => at.velocity.magnitude):0.0} m/s, head from {record.steps.Min(at => at.head.y):0.00} to {record.steps.Max(at => at.head.y):0.00}, "
                + $"ends at {record.Last.head:F2} at {record.Last.velocity:F1}, tilt at most {record.steps.Max(at => at.tilt):0} deg, {FlatDoorwayTrials.Rate(record)}; {string.Join(", ", trips)}";
        }
    }
}
