using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using SideQuest.FlexaBody;
using UnityEngine;

namespace TestField.Building
{
    // Watches a thing in every drawn frame while the Resizer's hit changes its size: one line a change in `Temp`, END last, and every frame in `Temp/<file>-frames.txt`.
    public static class SmoothSizeTrials
    {
        const float Settle = 1.2f, Ends = 1f, Halfway = 1.05f, StepAtMost = 0.12f, OffFloor = 0.05f, TiltAtMost = 5f, SlowEnds = 0.012f, FallsAtMost = 6f;
        static readonly Vector3 Open = new Vector3(0f, 0f, 14f), StandsAt = new Vector3(-6f, 0f, 14f);

        // `parts`: change (all sizes), again (a second hit halfway, both ways), stack, wall, side (lying on its side), thrown, grabbed, driven (vehicles). `things` are names from ThingSize.cs.
        public static void Start(string file, string part, params string[] things)
        {
            var path = DoorwayTrials.Prepare(file);
            File.WriteAllText($"Temp/{file}-frames.txt", "");
            var trials = new Dictionary<string, Func<string, string, IEnumerator>> { ["change"] = Changes, ["again"] = HitAgain, ["stack"] = Stacked, ["wall"] = AtWall, ["side"] = OnItsSide, ["thrown"] = Thrown, ["grabbed"] = Grabbed, ["driven"] = Driven };
            DoorwayTrials.Run(path, things.Select(thing => ResizerTrials.Flat(trials[part](path, thing))).GetEnumerator());
        }

        // Every frame's sizes as this copy draws them, one line a frame after the clock both copies share.
        internal static void Follow(string file, float seconds, string[] things)
        {
            var bodies = things.Select(ThingSizeTrials.Body).ToArray();
            var lines = new List<string>();
            var began = Time.time;
            void Look()
            {
                lines.Add($"{DateTime.UtcNow.TimeOfDay.TotalSeconds:0.000} " + string.Join(" ", bodies.Select(body => $"{ThingSizeTrials.Size(body):0.0000} {body.position.y:0.000}")));
                if (Time.time - began < seconds) return;
                Application.onBeforeRender -= Look;
                File.WriteAllLines(WatcherTrials.TempFolder + file + ".sizes", lines);
            }
            Application.onBeforeRender += Look;
        }

        sealed class Watch : IDisposable
        {
            internal readonly List<(float time, float size, float foot, float tilt, Vector3 spot)> Frames = new List<(float, float, float, float, Vector3)>();
            readonly Rigidbody body;
            readonly string file;

            internal Watch(string path, Rigidbody body)
            {
                (this.body, file) = (body, path.Replace(".txt", "-frames.txt"));
                Application.onBeforeRender += Look;
            }

            void Look()
            {
                if (Frames.Count > 0 && Frames[Frames.Count - 1].time == Time.time) return;
                Frames.Add((Time.time, ThingSizeTrials.Size(body), Foot(body), Vector3.Angle(body.transform.up, Vector3.up), body.transform.position));
            }

            public void Dispose()
            {
                Application.onBeforeRender -= Look;
                File.AppendAllLines(file, Frames.Select(frame => $"{body.name} {frame.time:0.000} {frame.size:0.0000} {frame.foot:0.0000} {frame.tilt:0.0} {frame.spot:F3}").Append(""));
            }

            // The longest change over one frame, the first and the last, each as a share of the size, and how long it all took.
            internal (float largest, float first, float last, float seconds, float slowest) Steps()
            {
                var steps = Frames.Zip(Frames.Skip(1), (from, to) => (share: Mathf.Abs(to.size / from.size - 1f), at: to.time, took: to.time - from.time)).Where(step => step.share > 0.00001f).ToArray();
                return steps.Length == 0 ? (0f, 0f, 0f, 0f, 0f) : (steps.Max(step => step.share), steps[0].share, steps[steps.Length - 1].share, steps[steps.Length - 1].at - steps[0].at, steps.Max(step => step.took));
            }
        }

        static void Say(string path, bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");

        // As drawn, so between two steps of the physics too.
        static float Foot(Rigidbody body)
        {
            var box = body.GetComponentsInChildren<Collider>().Where(solid => !solid.isTrigger && solid.enabled).Select(solid => solid.bounds).Aggregate((all, one) => { all.Encapsulate(one); return all; });
            return box.min.y + body.transform.position.y - body.position.y;
        }

        static bool IsVehicle(Rigidbody body) => body.GetComponentInChildren<BSSeat>() != null;

        static IEnumerator Ready(Rigidbody body, Vector3 spot, Quaternion turn)
        {
            PlaySteps.Teleport(StandsAt, Vector3.right);
            yield return Settle;
            ThingSizeTrials.Stand(body, spot, turn);
            yield return 0.1f;
            ThingSizeTrials.Stand(body, spot + Vector3.up * Mathf.Max(0f, spot.y - Foot(body)), turn);
            yield return Settle;
        }

        static IEnumerator Home(string path, Rigidbody body)
        {
            yield return ThingSizeTrials.Become(path, body, 1f);
            ThingSizeTrials.Stand(body, ThingSizeTrials.Home(body.name), Quaternion.identity);
        }

        static string Told(Watch watch, float floor)
        {
            var steps = watch.Steps();
            return $"{steps.seconds:0.00} s, largest step {steps.largest:P1}, first {steps.first:P2}, last {steps.last:P2}, longest frame {steps.slowest * 1000f:0} ms, foot {watch.Frames.Min(frame => frame.foot) - floor:0.000} to {watch.Frames.Max(frame => frame.foot) - floor:0.000} m, tilt {watch.Frames.Max(frame => frame.tilt):0.0} deg, moved {Vector3.ProjectOnPlane(watch.Frames[watch.Frames.Count - 1].spot - watch.Frames[0].spot, Vector3.up).magnitude:0.000} m";
        }

        static bool IsSmooth(Watch watch)
        {
            var steps = watch.Steps();
            return steps.largest > 0f && steps.largest < StepAtMost && steps.first < SlowEnds && steps.last < SlowEnds;
        }

        static IEnumerator Changes(string path, string thing)
        {
            var body = ThingSizeTrials.Body(thing);
            yield return Ready(body, Open, Quaternion.identity);
            var last = 1f;
            foreach (var size in IsVehicle(body) ? new[] { 2f, 1f, 0.5f, 1f } : new[] { 2f, 4f, 2f, 1f, 0.5f, 0.25f, 0.5f, 1f })
                using (var watch = new Watch(path, body))
                {
                    ThingSizeTrials.Shoot(body, size > last);
                    yield return ThingSizeTrials.NextShot;
                    var isLevel = body.GetComponentInChildren<SphereCollider>() != null && !IsVehicle(body) || watch.Frames.Max(frame => frame.tilt) < TiltAtMost;
                    Say(path, IsSmooth(watch) && isLevel && ThingSizeTrials.Is(ThingSizeTrials.Size(body), size) && watch.Frames.All(frame => Mathf.Abs(frame.foot) < OffFloor), $"{thing} {last} to {size} | {Told(watch, 0f)}");
                    last = size;
                }
            yield return Home(path, body);
        }

        static IEnumerator HitAgain(string path, string thing)
        {
            var body = ThingSizeTrials.Body(thing);
            yield return Ready(body, Open, Quaternion.identity);
            var isVehicle = IsVehicle(body);
            foreach (var (words, second, ends) in new[] { ("grown and shrunk halfway", false, 1f), ("grown and grown on halfway", true, isVehicle ? 2f : 4f) })
                using (var watch = new Watch(path, body))
                {
                    ThingSizeTrials.Shoot(body, true);
                    yield return Halfway;
                    var between = ThingSizeTrials.Size(body);
                    ThingSizeTrials.Shoot(body, second);
                    yield return ThingSizeTrials.NextShot;
                    yield return Ends;
                    Say(path, IsSmooth(watch) && between > 1.02f && between < 1.98f && ThingSizeTrials.Is(ThingSizeTrials.Size(body), ends) && watch.Frames.All(frame => Mathf.Abs(frame.foot) < OffFloor),
                        $"{thing} {words}, at {between:0.00} then to {ThingSizeTrials.Size(body):0.00} | {Told(watch, 0f)}");
                }
            yield return Home(path, body);
        }

        // Two crates on it, the upper ones their own size.
        static IEnumerator Stacked(string path, string thing)
        {
            var body = ThingSizeTrials.Body(thing);
            var upper = new[] { "Crate2Kg layers 1", "Crate2Kg layers 2" }.Select(ThingSizeTrials.Body).ToArray();
            yield return Ready(body, Open, Quaternion.identity);
            foreach (var (words, grows, size) in new[] { ("grows", true, 2f), ("grows on", true, 4f), ("shrinks", false, 2f), ("shrinks on", false, 1f) })
            {
                var top = Top(body);
                foreach (var (crate, place) in upper.Select((crate, place) => (crate, place))) ThingSizeTrials.Stand(crate, new Vector3(Open.x, top + 0.005f + place * 0.365f, Open.z), Quaternion.identity);
                yield return Settle;
                using (var watch = new Watch(path, body))
                using (var above = new Watch(path, upper[1]))
                {
                    var fastest = 0f;
                    ThingSizeTrials.Shoot(body, grows);
                    for (var began = Time.time; Time.time - began < ThingSizeTrials.NextShot + Ends;)
                    {
                        fastest = Mathf.Max(fastest, upper.Max(crate => crate.linearVelocity.magnitude));
                        yield return 0f;
                    }
                    var rests = upper[1].position.y - Top(body);
                    Say(path, IsSmooth(watch) && ThingSizeTrials.Is(ThingSizeTrials.Size(body), size) && Mathf.Abs(rests - 0.36f) < 0.03f && above.Frames.Max(frame => frame.tilt) < TiltAtMost,
                        $"{thing} {words} to {size} under two crates | {Told(watch, 0f)} | the top one ends {rests:0.000} m over it, tilts {above.Frames.Max(frame => frame.tilt):0.0} deg, slides {Vector3.ProjectOnPlane(upper[1].position - Open, Vector3.up).magnitude:0.000} m, fastest {fastest:0.00} m/s, highest over its end {above.Frames.Max(frame => frame.spot.y) - upper[1].position.y:0.000} m");
                }
            }
            foreach (var crate in upper) ThingSizeTrials.Stand(crate, ThingSizeTrials.Home(crate.name), Quaternion.identity);
            yield return Home(path, body);
        }

        static float Top(Rigidbody body) => body.GetComponentsInChildren<Collider>().Where(solid => !solid.isTrigger && solid.enabled).Max(solid => solid.bounds.max.y);

        static IEnumerator AtWall(string path, string thing)
        {
            var body = ThingSizeTrials.Body(thing);
            var reach = body.GetComponentsInChildren<Collider>().Where(solid => !solid.isTrigger).Max(solid => solid.bounds.max.x) - body.position.x;
            yield return Ready(body, new Vector3(FacilityLayout.HallEast - 0.6f - reach, 0f, 14f), Quaternion.identity);
            foreach (var grows in new[] { true, false })
                using (var watch = new Watch(path, body))
                {
                    var before = ThingSizeTrials.Size(body);
                    ThingSizeTrials.Shoot(body, grows);
                    yield return ThingSizeTrials.NextShot;
                    yield return Ends;
                    Say(path, watch.Frames.All(frame => Mathf.Abs(frame.foot) < OffFloor) && (IsSmooth(watch) || ThingSizeTrials.Is(ThingSizeTrials.Size(body), before)), $"{thing} by the wall {before:0.##} to {ThingSizeTrials.Size(body):0.##} | {Told(watch, 0f)}");
                }
            yield return Home(path, body);
        }

        static IEnumerator OnItsSide(string path, string thing)
        {
            var body = ThingSizeTrials.Body(thing);
            yield return Ready(body, Open + Vector3.up * 0.5f, Quaternion.Euler(0f, 30f, 90f));
            yield return Settle;
            foreach (var size in IsVehicle(body) ? new[] { 2f, 1f } : new[] { 2f, 4f, 2f, 1f, 0.5f, 0.25f })
                using (var watch = new Watch(path, body))
                {
                    ThingSizeTrials.Shoot(body, size > ThingSizeTrials.Size(body), body.GetComponentsInChildren<Collider>().Last(solid => !solid.isTrigger).bounds.center);
                    yield return ThingSizeTrials.NextShot;
                    Say(path, IsSmooth(watch) && ThingSizeTrials.Is(ThingSizeTrials.Size(body), size) && watch.Frames.All(frame => Mathf.Abs(frame.foot) < OffFloor), $"{thing} on its side to {size} | {Told(watch, 0f)}");
                }
            yield return Home(path, body);
        }

        static IEnumerator Thrown(string path, string thing)
        {
            var body = ThingSizeTrials.Body(thing);
            foreach (var grows in new[] { true, false })
            {
                yield return Ready(body, Open + Vector3.back * 3f, Quaternion.identity);
                using (var watch = new Watch(path, body))
                {
                    ThingSizeTrials.Shoot(body, grows);
                    yield return Halfway - 0.2f;
                    var pushed = new Vector3(0f, 4f, 3f);
                    body.linearVelocity = pushed;
                    yield return ThingSizeTrials.NextShot;
                    yield return Ends;
                    var highest = watch.Frames.Max(frame => frame.foot);
                    Say(path, IsSmooth(watch) && highest > 0.6f && highest < 1.1f && watch.Frames.Min(frame => frame.foot) > -OffFloor && ThingSizeTrials.Is(ThingSizeTrials.Size(body), grows ? 2f : 0.5f),
                        $"{thing} thrown up at 4 m/s while it {(grows ? "grows" : "shrinks")} | highest {highest:0.00} m of 0.82, {Told(watch, 0f)}");
                }
                yield return ThingSizeTrials.Become(path, body, 1f);
            }
            yield return Home(path, body);
        }

        // Got into and driven off while it changes.
        static IEnumerator Driven(string path, string vehicle)
        {
            var body = ThingSizeTrials.Body(vehicle);
            var seat = body.GetComponentInChildren<BSSeat>();
            var target = GameObject.Find(vehicle + "Ride");
            foreach (var grows in new[] { true, false })
            {
                yield return Ready(body, Open, Quaternion.identity);
                using (var watch = new Watch(path, body))
                {
                    ThingSizeTrials.Shoot(body, grows);
                    yield return Halfway - 0.3f;
                    var between = ThingSizeTrials.Size(body);
                    BSScene.Instance().Click(target, target.transform.position, Vector3.up);
                    for (var asked = Time.time; !seat.IsOccupiedByLocalPlayer && Time.time - asked < 1f;) yield return 0f;
                    var onAt = ThingSizeTrials.Size(body);
                    DoorwayTrials.Keys(UnityEngine.InputSystem.Key.W);
                    yield return ThingSizeTrials.NextShot;
                    DoorwayTrials.Keys();
                    var isOn = seat.IsOccupiedByLocalPlayer;
                    Say(path, isOn && IsSmooth(watch) && ThingSizeTrials.Is(ThingSizeTrials.Size(body), grows ? 2f : 0.5f) && watch.Frames.Max(frame => frame.tilt) < TiltAtMost && watch.Frames.All(frame => Mathf.Abs(frame.foot) < OffFloor),
                        $"{vehicle} asked to ride at {between:0.00} while it {(grows ? "grows" : "shrinks")}, on at {onAt:0.00} | seated {isOn}, ends at {ThingSizeTrials.Size(body):0.00}, eyes {Camera.main.transform.position.y - seat.transform.position.y:0.00} m over the seat, {Told(watch, 0f)}");
                    DoorwayTrials.Keys(UnityEngine.InputSystem.Key.Space);
                    yield return 0.12f;
                    DoorwayTrials.Keys();
                    yield return 2.5f;
                }
                yield return Home(path, body);
            }
        }

        // Taken by the hand while it changes.
        static IEnumerator Grabbed(string path, string thing)
        {
            var body = ThingSizeTrials.Body(thing);
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            var grip = body.GetComponentsInChildren<Collider>().First(solid => solid.GetComponent<BSGrabHandle>() != null || solid.GetComponent<BSGrababble>() != null || solid.GetComponentInParent<BSGrababble>() != null);
            foreach (var grows in new[] { true, false })
            {
                yield return Ready(body, Open, Quaternion.identity);
                using (var watch = new Watch(path, body))
                {
                    ThingSizeTrials.Shoot(body, grows);
                    yield return Halfway - 0.3f;
                    var between = ThingSizeTrials.Size(body);
                    var player = Camera.main.transform.position;
                    yield return CarryTrials.PickUp(grip);
                    var began = Camera.main.transform.position;
                    yield return ThingSizeTrials.NextShot;
                    var isHeld = hand.IsGrabbing;
                    var away = Vector3.Distance(body.GetComponentInChildren<Collider>().ClosestPoint(hand.transform.position), hand.transform.position);
                    Say(path, isHeld && ThingSizeTrials.Is(ThingSizeTrials.Size(body), grows ? 2f : 0.5f), $"{thing} grabbed at {between:0.00} while it {(grows ? "grows" : "shrinks")} | held {isHeld}, ends at {ThingSizeTrials.Size(body):0.00}, {away:0.000} m from the hand, the player moved {Vector3.Distance(began, Camera.main.transform.position):0.000} m, {Told(watch, 0f)}");
                    yield return GunAimTrials.TakePicture($"grabbed-{thing}-{(grows ? "grown" : "shrunk")}");
                    if (hand.IsGrabbing) hand.ReleaseGrab();
                }
                var (letGo, fastest) = (body.position, 0f);
                for (var began = Time.time; Time.time - began < Settle;)
                {
                    fastest = Mathf.Max(fastest, body.linearVelocity.magnitude);
                    yield return 0f;
                }
                Say(path, fastest < FallsAtMost, $"{thing} let go at {ThingSizeTrials.Size(body):0.00} | from {letGo:F2} to {body.position:F2}, fastest {fastest:0.0} m/s");
                // Beside the player the gun refuses to grow it.
                ThingSizeTrials.Stand(body, Open, Quaternion.identity);
                yield return Settle;
                yield return ThingSizeTrials.Become(path, body, 1f);
            }
            yield return Home(path, body);
        }
    }
}
