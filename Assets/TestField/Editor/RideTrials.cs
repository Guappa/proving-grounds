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
using UnityEngine.InputSystem.LowLevel;

namespace TestField.Building
{
    // Rides the cart or the boat in Play mode, presses one way off and measures where the rider ends up: one line a ride in `Temp`, END last.
    public static class RideTrials
    {
        public enum Pace { Still, FullSpeed, Boost }

        public sealed class Place
        {
            public string Name;
            public Vector3 Spot;
            public float Heading;
        }

        // The app's own jump, and the page's key. A headset's jump and the teleport are tried in the app.
        static readonly Dictionary<string, Key> WaysOff = new Dictionary<string, Key> { ["Space"] = Key.Space, ["Backspace"] = Key.Backspace };

        const float GetsOnWithin = 12f, Settle = 1.2f, DriveSeconds = 2.5f, Watch = 3f, PressSeconds = 0.12f, WalkSeconds = 0.8f;
        // A standing player's eyes in Play mode, and how far off that still counts as standing.
        const float Eyes = 1.58f, EyesOff = 0.25f, WalksAtLeast = 0.4f, Reach = 1.4f;
        const int Ground = 1 | 1 << 14;

        static Transform Head => Camera.main.transform;

        public static void Start(string file, string vehicle, Place[] places, Pace[] paces, string[] ways, int tries) =>
            Run(file, path => new[] { All(path, vehicle, places, paces, ways, tries) });

        static void Run(string file, Func<string, IEnumerable<IEnumerator>> trials)
        {
            if (!PlaySteps.IsReady) throw new InvalidOperationException("The world isn't running yet: press Play and wait until it is ready.");
            HearKeysUnfocused();
            var path = $"Temp/{file}.txt";
            File.WriteAllText(path, "");
            var stack = new Stack<IEnumerator>(trials(path).Reverse());
            var until = 0d;
            EditorApplication.CallbackFunction step = null;
            step = () =>
            {
                EditorApplication.QueuePlayerLoopUpdate();
                if (EditorApplication.isPlaying && EditorApplication.timeSinceStartup < until) return;
                try
                {
                    if (EditorApplication.isPlaying && stack.Count > 0)
                    {
                        var top = stack.Peek();
                        if (!top.MoveNext()) stack.Pop();
                        else if (top.Current is IEnumerator inner) stack.Push(inner);
                        else until = EditorApplication.timeSinceStartup + Convert.ToDouble(top.Current ?? 0f);
                        return;
                    }
                }
                catch (Exception fault)
                {
                    File.AppendAllText(path, fault + "\n");
                }
                EditorApplication.update -= step;
                File.AppendAllText(path, "END");
            };
            EditorApplication.update += step;
        }

        // Drives at a wall with an open doorway: one line a try saying where the rider and the vehicle end up.
        public static void StartAtDoorway(string file, string vehicle, Place[] places, Pace[] paces) =>
            Run(file, path => places.SelectMany(place => paces.Select(pace => (place, pace))).Select(run => DriveAt(path, vehicle, run.place, run.pace)));

        static void HearKeysUnfocused()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        static IEnumerator All(string path, string vehicle, Place[] places, Pace[] paces, string[] ways, int tries)
        {
            foreach (var place in places)
                foreach (var pace in paces)
                    foreach (var way in ways)
                        for (var attempt = 1; attempt <= tries; attempt++)
                            yield return Ride(path, vehicle, place, pace, way, attempt);
        }

        internal static IEnumerator GetOn(Transform target, Rigidbody body, BSSeat seat, Place place)
        {
            Keys();
            body.transform.SetPositionAndRotation(place.Spot, Quaternion.Euler(0f, place.Heading, 0f));
            if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
            PlaySteps.Stand(place.Spot + Quaternion.Euler(0f, place.Heading, 0f) * new Vector3(-Reach, 0.1f, 0f));
            yield return 1f;
            BSScene.Instance().Click(target.gameObject, target.position, Vector3.up);
            var asked = Time.time;
            while (!seat.IsOccupiedByLocalPlayer && Time.time - asked < GetsOnWithin) yield return 0f;
        }

        static IEnumerator DriveAt(string path, string vehicle, Place place, Pace pace)
        {
            var target = GameObject.Find(vehicle + "Ride").transform;
            var body = target.GetComponentInParent<Rigidbody>();
            var seat = body.GetComponentInChildren<BSSeat>();
            yield return GetOn(target, body, seat, place);
            yield return Settle;
            var gotOn = seat.IsOccupiedByLocalPlayer;
            if (pace == Pace.Boost) Keys(Key.W, Key.LeftShift);
            else if (pace == Pace.FullSpeed) Keys(Key.W);
            var began = Time.time;
            var fastest = 0f;
            var jump = 0f;
            var jumpedAt = -1f;
            var offAt = -1f;
            var before = Head.position;
            while (Time.time - began < DriveSeconds + Watch)
            {
                yield return 0f;
                fastest = Mathf.Max(fastest, body.linearVelocity.magnitude);
                var moved = Vector3.Distance(before, Head.position);
                if (moved > jump)
                {
                    jump = moved;
                    jumpedAt = Time.time - began;
                }
                before = Head.position;
                if (offAt < 0f && gotOn && !seat.IsOccupiedByLocalPlayer) offAt = Time.time - began;
            }
            Keys();
            File.AppendAllText(path, $"{vehicle} | {place.Name} | {pace} | got on {gotOn}, fastest {fastest:0.0} m/s, biggest jump {jump:0.0} m at {jumpedAt:0.0} s, off at {offAt:0.0} s, rider {Head.position:F1}, vehicle {body.position:F1} up {body.transform.up.y:0.00}, riding {Variables.Object(body.gameObject).Get("riding")}\n");
            yield return 0.3f;
        }

        static IEnumerator Ride(string path, string vehicle, Place place, Pace pace, string way, int attempt)
        {
            var target = GameObject.Find(vehicle + "Ride").transform;
            var body = target.GetComponentInParent<Rigidbody>();
            var seat = body.GetComponentInChildren<BSSeat>();
            var label = $"{vehicle} | {place.Name} | {pace} | {way} | {attempt} | ";
            yield return GetOn(target, body, seat, place);
            if (!seat.IsOccupiedByLocalPlayer)
            {
                File.AppendAllText(path, label + "FAIL never got on\n");
                yield break;
            }
            yield return Settle;
            var seated = seat.transform.InverseTransformPoint(Head.position);
            if (pace != Pace.Still)
            {
                if (pace == Pace.Boost) Keys(Key.W, Key.LeftShift);
                else Keys(Key.W);
                yield return DriveSeconds;
            }
            var speed = body.linearVelocity.magnitude;
            var sank = Vector3.Distance(seat.transform.InverseTransformPoint(Head.position), seated);
            var from = Head.position;
            Press(way, pace);
            var pressed = Time.time;
            var offAfter = -1f;
            var lowest = float.MaxValue;
            var highest = float.MinValue;
            var isDown = true;
            while (Time.time - pressed < Watch)
            {
                if (isDown && Time.time - pressed > PressSeconds)
                {
                    Keys();
                    isDown = false;
                }
                if (offAfter < 0f && !seat.IsOccupiedByLocalPlayer) offAfter = Time.time - pressed;
                if (offAfter >= 0f)
                {
                    lowest = Mathf.Min(lowest, Head.position.y);
                    highest = Mathf.Max(highest, Head.position.y);
                }
                yield return 0f;
            }
            var ended = Head.position;
            var hit = Physics.RaycastAll(ended, Vector3.down, 20f, Ground, QueryTriggerInteraction.Ignore).Where(found => found.rigidbody == null).OrderBy(found => found.distance).ToArray();
            var eyes = hit.Length > 0 ? hit[0].distance : -1f;
            var beside = Vector3.ProjectOnPlane(ended - from, Vector3.up).magnitude;
            Keys(Key.W);
            yield return WalkSeconds;
            Keys();
            var walked = Vector3.ProjectOnPlane(Head.position - ended, Vector3.up).magnitude;
            var riding = (bool)Variables.Object(body.gameObject).Get("riding");
            var stands = offAfter >= 0f && Mathf.Abs(eyes - Eyes) < EyesOff;
            File.AppendAllText(path, label + $"{(stands && walked > WalksAtLeast && !riding ? "ok" : "FAIL")} speed {speed:0.0} offAfter {offAfter:0.00} eyes {eyes:0.00} over {(hit.Length > 0 ? hit[0].collider.name : "nothing")} headY {lowest:0.00}..{highest:0.00} from {from.y:0.00} beside {beside:0.0} walked {walked:0.0} drift {sank:0.00} riding {riding} at {ended:F1} vehicle {body.position:F1}\n");
            yield return 0.3f;
        }

        static void Press(string way, Pace pace)
        {
            var key = WaysOff[way];
            if (pace == Pace.Still) Keys(key);
            else if (pace == Pace.FullSpeed) Keys(Key.W, key);
            else Keys(Key.W, Key.LeftShift, key);
        }

        static void Keys(params Key[] held) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(held));
    }
}
