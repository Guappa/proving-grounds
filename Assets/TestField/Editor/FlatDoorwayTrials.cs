using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace TestField.Building
{
    // Lays a pair of the SDK's own doorways flat in the open air in Play mode, drops the player through and measures what the SDK does: one line a trip in `Temp`, END last, every physics step in `.track`.
    public static class FlatDoorwayTrials
    {
        const string Floor = "floor", Ceiling = "ceiling", Wall = "wall";
        const float Opening = 2.2f, ExitAside = 12f, BallRadius = 0.24f;
        const float Settle = 0.7f, WatchAfter = 1f, GivesUpAfter = 4f, MissedBelow = 2f, EndlessFrom = 0.5f;
        const float RunwayLength = 4f, RunwayStart = 3f, RunwayThickness = 0.2f;
        // High over the building, with nothing solid around, and where the player goes afterwards.
        static readonly Vector3 Open = new Vector3(0f, 100f, 20f), Ground = new Vector3(0f, 0f, 20f);
        static readonly float[] Drops = { 0.5f, 2f, 5f };
        static readonly string[] FallsInto = { Ceiling, Wall, Floor };

        // Each film's way in, and which way its upper edge points: the same for floor and ceiling, so a fall between them doesn't turn the view.
        static readonly Dictionary<string, Quaternion> Lies = new Dictionary<string, Quaternion>
        {
            [Floor] = Quaternion.LookRotation(Vector3.down, Vector3.forward),
            [Ceiling] = Quaternion.LookRotation(Vector3.up, Vector3.forward),
            [Wall] = Quaternion.LookRotation(Vector3.forward, Vector3.up),
        };

        internal struct Moment
        {
            public float time, heading, tilt, gap;
            public string held;
            public Vector3 head, ball, torso, velocity, ballVelocity;
        }

        internal sealed class Record
        {
            public readonly List<Moment> steps = new List<Moment>();
            // The step that follows each trip, and where the head is as the event comes.
            public readonly List<(int step, Vector3 head)> trips = new List<(int step, Vector3 head)>();
            public readonly List<float> frames = new List<float>();
            public bool isRespawned;
            public Moment Last => steps[^1];
            public float Since(int step) => Last.time - steps[Mathf.Min(step, steps.Count - 1)].time;
        }

        static Transform Head => Camera.main.transform;

        // Floor to ceiling, wall and floor from three heights, and wall to floor walking and running. `panels`: with the SDK's one-way panel behind each film, without it, or both.
        public static void StartDrops(string file, bool[] panels) => Begin(file, path =>
            from hasPanels in panels
            from trip in FallsInto.SelectMany(exit => Drops.Select(height => Drop(path, exit, height, hasPanels))).Concat(new[] { false, true }.Select(isRunning => WalkIn(path, isRunning, hasPanels)))
            select trip);

        // Falls round and round between a floor and a ceiling `gaps` metres apart until a film is missed or `seconds` are up. `item` is the scene path of a collider to hold, "" for empty hands.
        public static void StartEndless(string file, float[] gaps, float seconds, string item, bool hasPanels) => Begin(file, path => gaps.Select(gap => Endless(path, gap, seconds, item, hasPanels)));

        // Falls with no doorway at all, to see whether the player has a top speed of their own.
        public static void StartFreeFall(string file, float height, float seconds) => Begin(file, path => new[] { FreeFall(path, height, seconds) });

        // Whether the player falls through a hall's own floor once only their own bodies leave its layer out, first with every body and then with the ball and the torso alone.
        public static void StartFloor(string file) => DoorwayTrials.Run(Track(file, out var path), new[] { FallThrough(path, "every body", _ => true), FallThrough(path, "ball and torso alone", body => body == BSFlexaPlayer.Instance.Ball || body.name == "Torso") }.AsEnumerable().GetEnumerator());

        // Falls round and round without the SDK's doorways: each time the head is down where a film would be, the player is put `gap` metres up, with the SDK's teleport or by moving their bodies.
        public static void StartCarried(string file, float gap, float seconds) => Begin(file, path => new[] { false, true }.Select(movesBodies => Carried(path, gap, seconds, movesBodies)));

        internal static string Track(string file, out string path)
        {
            path = DoorwayTrials.Prepare(file);
            File.WriteAllText(path + ".track", "");
            return path;
        }

        static void Begin(string file, Func<string, IEnumerable<IEnumerator>> trips)
        {
            Track(file, out var path);
            if (Physics.CheckBox(Open, Vector3.one * (ExitAside + Opening), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) throw new InvalidOperationException($"Something solid is within {ExitAside + Opening:0} m of {Open}, so the player can't fall freely there. Move `Open` in FlatDoorwayTrials.cs.");
            DoorwayTrials.Run(path, trips(path).GetEnumerator());
        }

        static IEnumerator Drop(string path, string exit, float height, bool hasPanels)
        {
            var doorways = Lay(Floor, Open, exit, Open + Vector3.right * ExitAside, hasPanels);
            PlaySteps.Teleport(Open + Vector3.up * height, Vector3.forward);
            return Through(path, $"floor to {exit} | from {height:0.0} m | {Panels(hasPanels)} | ", doorways, null);
        }

        static IEnumerator WalkIn(string path, bool isRunning, bool hasPanels)
        {
            var doorways = Lay(Wall, Open, Floor, Open + Vector3.right * ExitAside, hasPanels);
            var foot = Open + Vector3.down * (Opening / 2f);
            var runway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            runway.name = "Trial runway";
            runway.transform.localScale = new Vector3(Opening * 1.5f, RunwayThickness, RunwayLength);
            runway.transform.position = foot + new Vector3(0f, -RunwayThickness / 2f, -RunwayLength / 2f);
            Physics.SyncTransforms();
            PlaySteps.Teleport(foot + Vector3.back * RunwayStart, Vector3.forward);
            for (var settling = Waits(Settle); settling.MoveNext();) yield return settling.Current;
            DoorwayTrials.Keys(isRunning ? new[] { Key.W, Key.LeftShift } : new[] { Key.W });
            for (var trip = Through(path, $"wall to floor | {(isRunning ? "run" : "walk")} | {Panels(hasPanels)} | ", doorways, runway); trip.MoveNext();) yield return trip.Current;
        }

        static IEnumerator Waits(float seconds)
        {
            yield return seconds;
        }

        static string Panels(bool hasPanels) => hasPanels ? "SDK panels" : "no panels";

        static IEnumerator Through(string path, string label, BSTeleporter[] doorways, GameObject extra)
        {
            var record = new Record();
            var unwatch = Watch(record, null);
            try
            {
                for (var watching = Until(record, () => record.isRespawned || record.trips.Count > 0 && record.Since(record.trips[0].step) > WatchAfter, GivesUpAfter); watching.MoveNext();) yield return watching.Current;
                File.AppendAllText(path, label + Told(record, doorways[0].transform, doorways[1].transform) + "\n");
                WriteTrack(path, label, record);
            }
            finally
            {
                unwatch();
                DoorwayTrials.Keys();
                Object.Destroy(doorways[0].transform.parent.gameObject);
                if (extra != null) Object.Destroy(extra);
                PlaySteps.Teleport(Ground, Vector3.forward);
            }
            yield return Settle;
        }

        static string Told(Record record, Transform entrance, Transform exit)
        {
            if (record.steps.Count == 0) return "VOID no physics step was seen";
            var entry = $"head {Way(entrance, record.Last.head)}, ball {Way(entrance, record.Last.ball)}";
            if (record.trips.Count == 0) return $"NOT carried in {record.Last.time - record.steps[0].time:0.0} s, ends {entry}, speed {record.Last.velocity:F1}, {Rate(record)}";
            var (step, headThere) = record.trips[0];
            if (step == 0 || step >= record.steps.Count) return "VOID the trip came before or after every step seen";
            var (before, after) = (record.steps[step - 1], record.steps[step]);
            var mapping = exit.rotation * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Inverse(entrance.rotation);
            var asked = mapping * before.velocity;
            var late = record.steps.Skip(step).ToArray();
            return $"carried after {before.time - record.steps[0].time:0.00} s, velocity {before.velocity:F1} to {after.velocity:F1} where the turn of the films gives {asked:F1} ({Vector3.Angle(after.velocity, asked):0} deg off), "
                + $"ball {before.ballVelocity:F1} to {after.ballVelocity:F1}, before it {Way(entrance, before.head)}, at the event head {Way(exit, headThere)}, a step later head {Way(exit, after.head)} and ball {Way(exit, after.ball)}, "
                + $"view turned {Mathf.DeltaAngle(before.heading, after.heading):0} deg, tilt {before.tilt:0} to at most {late.Max(at => at.tilt):0} deg, {WatchAfter:0} s later head {Way(exit, record.Last.head)} at {record.Last.velocity:F1}, "
                + $"trips {record.trips.Count}{(record.isRespawned ? ", then the fall net" : "")}, {Rate(record)}";
        }

        // How far a point is out in front of a film and off the middle of its opening.
        static string Way(Transform doorway, Vector3 point)
        {
            var local = Quaternion.Inverse(doorway.rotation) * (point - doorway.position);
            return $"{-local.z:0.00} m out and {new Vector2(local.x, local.y - Opening / 2f).magnitude:0.00} aside";
        }

        internal static string Rate(Record record) => $"{record.frames.Count / Mathf.Max(0.001f, record.frames.Sum()):0} fps, longest frame {record.frames.DefaultIfEmpty(0f).Max() * 1000f:0} ms";

        static IEnumerator Endless(string path, float gap, float seconds, string item, bool hasPanels)
        {
            var label = $"endless | {gap:0.0} m apart | {(item == "" ? "empty hands" : item)} | {Panels(hasPanels)} | ";
            var held = item == "" ? null : GameObject.Find(item).GetComponent<Collider>();
            if (held != null)
            {
                PlaySteps.Teleport(Ground, Vector3.forward);
                yield return Settle;
                for (var taking = CarryTrials.PickUp(held); taking.MoveNext();) yield return taking.Current;
                if (!CarryTrials.Holds(held))
                {
                    File.AppendAllText(path, label + "VOID the hand didn't take it, so nothing was tried\n");
                    yield break;
                }
            }
            var doorways = Lay(Floor, Open, Ceiling, Open + Vector3.up * gap, hasPanels);
            PlaySteps.Teleport(Open + Vector3.up * EndlessFrom, Vector3.forward);
            var record = new Record();
            var unwatch = Watch(record, held);
            try
            {
                // From the ground the teleport itself takes a few steps.
                bool IsMissed() => record.steps.Count > 0 && record.Last.head.y < Open.y - MissedBelow && record.steps.Any(at => at.head.y > Open.y);
                for (var watching = Until(record, () => record.isRespawned || IsMissed(), seconds); watching.MoveNext();) yield return watching.Current;
                var lasted = record.Last.time - record.steps[0].time;
                var speeds = record.trips.Where(trip => trip.step > 0).Select(trip => record.steps[Mathf.Min(trip.step, record.steps.Count) - 1].velocity.magnitude).ToArray();
                var ending = record.isRespawned ? "the fall net came" : IsMissed() ? $"MISSED the floor at {record.steps.Last(at => at.head.y > Open.y).velocity.magnitude:0.0} m/s" : "never missed";
                File.AppendAllText(path, label + $"{ending} after {lasted:0.0} s and {record.trips.Count} trips, top speed {record.steps.Max(at => at.velocity.magnitude):0.0} m/s, "
                    + $"at most {record.steps.Max(at => new Vector2(at.head.x - Open.x, at.head.z - Open.z).magnitude):0.00} m aside, tilt at most {record.steps.Max(at => at.tilt):0} deg, {Rate(record)}"
                    + (held == null ? "" : $", {(CarryTrials.Holds(held) ? "still held" : "LET GO")}, hand to thing at first {record.steps[0].gap:0.00} m and at most {record.steps.Max(at => at.gap):0.00}")
                    + $"; speed at each trip {string.Join(" ", speeds.Select(speed => speed.ToString("0")))}\n");
                WriteTrack(path, label, record);
            }
            finally
            {
                unwatch();
                Object.Destroy(doorways[0].transform.parent.gameObject);
                PlaySteps.Teleport(Ground, Vector3.forward);
            }
            yield return Settle;
        }

        static IEnumerator FreeFall(string path, float height, float seconds)
        {
            PlaySteps.Teleport(Ground + Vector3.up * height, Vector3.forward);
            var record = new Record();
            var unwatch = Watch(record, null);
            try
            {
                for (var watching = Until(record, () => record.isRespawned || record.steps.Count > 0 && record.Last.head.y < Open.y, seconds); watching.MoveNext();) yield return watching.Current;
                var began = record.steps[0].time;
                var bySecond = record.steps.GroupBy(at => Mathf.FloorToInt(at.time - began)).Select(second => second.First().velocity.magnitude.ToString("0.0"));
                File.AppendAllText(path, $"free fall from {height:0} m | {record.Last.time - began:0.0} s, top speed {record.steps.Max(at => at.velocity.magnitude):0.0} m/s where gravity alone gives {-Physics.gravity.y * (record.Last.time - began):0.0}, speed each second {string.Join(" ", bySecond)}, {Rate(record)}\n");
                WriteTrack(path, "free fall", record);
            }
            finally
            {
                unwatch();
                PlaySteps.Teleport(Ground, Vector3.forward);
            }
            yield return Settle;
        }

        static Rigidbody[] Bodies() => Head.root.GetComponentsInChildren<Rigidbody>();

        static IEnumerator FallThrough(string path, string which, Func<Rigidbody, bool> isChosen)
        {
            PlaySteps.Teleport(Ground, Vector3.forward);
            yield return Settle;
            if (!Physics.Raycast(Head.position, Vector3.down, out var floor, 5f, PhaserGraphs.Solid, QueryTriggerInteraction.Ignore)) throw new InvalidOperationException($"There is no floor under {Ground}. Move `Ground` in FlatDoorwayTrials.cs.");
            var chosen = Bodies().Where(isChosen).ToArray();
            var before = chosen.Select(body => body.excludeLayers).ToArray();
            var label = $"through the floor | {which}: {string.Join(", ", chosen.Select(body => body.name))} | ";
            var record = new Record();
            var unwatch = Watch(record, null);
            try
            {
                foreach (var body in chosen) body.excludeLayers |= 1 << floor.collider.gameObject.layer;
                for (var watching = Until(record, () => record.isRespawned || record.steps.Count > 0 && record.Last.head.y < floor.point.y - MissedBelow, WatchAfter * 2f); watching.MoveNext();) yield return watching.Current;
                var fell = record.steps[0].head.y - record.Last.head.y;
                var under = Physics.RaycastAll(floor.point + Vector3.up, Vector3.down, 10f, PhaserGraphs.Solid, QueryTriggerInteraction.Ignore).OrderBy(hit => hit.distance).Select(hit => $"{hit.collider.name} on layer {hit.collider.gameObject.layer} at {hit.point.y:0.00}");
                File.AppendAllText(path, label + $"{(fell > 1f ? "FALLS" : "STANDS")}: the head went down {fell:0.00} m in {record.Last.time - record.steps[0].time:0.00} s, speed {record.Last.velocity.y:0.0} where gravity alone gives {Physics.gravity.y * (record.Last.time - record.steps[0].time):0.0}; "
                    + $"ball {record.Last.ball.y:0.00}, torso {record.Last.torso.y:0.00}, head {record.Last.head.y:0.00}, tilt at most {record.steps.Max(at => at.tilt):0} deg; below there: {string.Join(", ", under)}\n");
                WriteTrack(path, label, record);
            }
            finally
            {
                unwatch();
                PlaySteps.Teleport(Ground, Vector3.forward);
                foreach (var (body, layers) in chosen.Zip(before, (body, layers) => (body, layers))) body.excludeLayers = layers;
            }
            yield return Settle;
        }

        static IEnumerator Carried(string path, float gap, float seconds, bool movesBodies)
        {
            var label = $"carried by ourselves | {gap:0.0} m up | {(movesBodies ? "bodies moved" : "SDK teleport that keeps the speed")} | ";
            PlaySteps.Teleport(Open + Vector3.up * gap, Vector3.forward);
            var record = new Record();
            var unwatch = Watch(record, null);
            var told = new List<string>();
            var carriedAt = -1;
            try
            {
                for (var watching = Until(record, () => record.isRespawned, seconds); watching.MoveNext();)
                {
                    if (carriedAt >= 0 && record.steps.Count > carriedAt + 1)
                    {
                        var (before, after) = (record.steps[carriedAt], record.steps[carriedAt + 1]);
                        told.Add($"{before.velocity.y:0.0} to {after.velocity.y:0.0} m/s, head up {after.head.y - before.head.y:0.00}, head over ball {before.head.y - before.ball.y:0.00} to {after.head.y - after.ball.y:0.00}");
                        carriedAt = -1;
                    }
                    if (carriedAt < 0 && record.steps.Count > 0 && record.Last.head.y < Open.y)
                    {
                        carriedAt = record.steps.Count - 1;
                        if (movesBodies) foreach (var body in Bodies()) body.position += Vector3.up * gap;
                        else BSScene.Instance().events.OnTeleport.Invoke(record.Last.ball + Vector3.up * gap, new Vector3(0f, record.Last.heading, 0f), false, false);
                    }
                    yield return watching.Current;
                }
                File.AppendAllText(path, label + $"{told.Count} times in {record.Last.time - record.steps[0].time:0.0} s{(record.isRespawned ? ", then the fall net" : "")}, top speed {record.steps.Max(at => at.velocity.magnitude):0.0}, tilt at most {record.steps.Max(at => at.tilt):0} deg, {Rate(record)}; {string.Join(" | ", told)}\n");
                WriteTrack(path, label, record);
            }
            finally
            {
                unwatch();
                PlaySteps.Teleport(Ground, Vector3.forward);
            }
            yield return Settle;
        }

        internal static IEnumerator Until(Record record, Func<bool> isOver, float seconds)
        {
            var began = Time.time;
            var lastFrame = Time.frameCount;
            while (!isOver() && Time.time - began < seconds)
            {
                if (Time.frameCount != lastFrame)
                {
                    lastFrame = Time.frameCount;
                    record.frames.Add(Time.unscaledDeltaTime);
                }
                yield return 0f;
            }
        }

        static BSTeleporter[] Lay(string entrance, Vector3 at, string exit, Vector3 exitAt, bool hasPanels)
        {
            var doorways = Object.Instantiate(LatchkeyDoorways.SdkPair()).GetComponentsInChildren<BSTeleporter>();
            foreach (var (doorway, lies, middle) in new[] { (doorways[0], Lies[entrance], at), (doorways[1], Lies[exit], exitAt) })
            {
                var opening = doorway.GetComponent<BoxCollider>();
                (opening.size, opening.center) = (new Vector3(Opening, Opening, 1f), Vector3.up * (Opening / 2f));
                doorway.transform.SetPositionAndRotation(middle - lies * opening.center, lies);
                if (hasPanels) continue;
                using var settings = new SerializedObject(doorway);
                var panel = settings.FindProperty("backstop");
                Object.DestroyImmediate(((Component)panel.objectReferenceValue).gameObject);
                panel.objectReferenceValue = null;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            Physics.SyncTransforms();
            return doorways;
        }

        internal static Action Watch(Record record, Collider held)
        {
            var ball = BSFlexaPlayer.Instance.Ball;
            var torso = Head.root.GetComponentsInChildren<Rigidbody>().First(body => body.name == "Torso");
            var hand = BSFlexaPlayer.Instance.RightGrabHand.PhysicsHand.RB;
            return PhysicsSteps.Watch(() => record.steps.Add(new Moment
            {
                time = Time.fixedTime, heading = Head.eulerAngles.y, tilt = Vector3.Angle(torso.transform.up, Vector3.up), held = held == null ? "" : Told(held.attachedRigidbody), gap = held == null ? 0f : Vector3.Distance(hand.position, held.attachedRigidbody.worldCenterOfMass),
                head = Head.position, ball = ball.position + Vector3.down * BallRadius, torso = torso.position, velocity = torso.linearVelocity, ballVelocity = ball.linearVelocity
            }), told =>
            {
                if ((bool)told.arguments[2]) record.isRespawned = true;
                else record.trips.Add((record.steps.Count, Head.position));
            });
        }

        static string Told(Rigidbody thing) => FormattableString.Invariant(
            $" thing {thing.position.x:0.00} {thing.position.y:0.00} {thing.position.z:0.00} speed {thing.linearVelocity.x:0.0} {thing.linearVelocity.y:0.0} {thing.linearVelocity.z:0.0}{(thing.isKinematic ? " kinematic" : "")} skips {thing.excludeLayers.value}");

        internal static void WriteTrack(string path, string label, Record record) => File.AppendAllText(path + ".track", label + "\n" + string.Concat(record.steps.Select((at, step) => FormattableString.Invariant(
            $"{at.time:0.000} head {at.head.x:0.00} {at.head.y:0.00} {at.head.z:0.00} feet {at.ball.x:0.00} {at.ball.y:0.00} {at.ball.z:0.00} torso {at.torso.x:0.00} {at.torso.y:0.00} {at.torso.z:0.00} velocity {at.velocity.x:0.0} {at.velocity.y:0.0} {at.velocity.z:0.0} feet's {at.ballVelocity.x:0.0} {at.ballVelocity.y:0.0} {at.ballVelocity.z:0.0} heading {at.heading:0} tilt {at.tilt:0} gap {at.gap:0.00}{at.held}{(record.trips.Any(trip => trip.step == step) ? " CARRIED" : "")}\n"))));
    }
}
