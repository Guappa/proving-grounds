using System;
using System.Collections.Generic;
using System.IO;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Rides Moving Floors in Play mode as a player does: START, a walk onto each deck as it stands still, and off at its other end. The decks alone carry.
    // Falls once on the way when asked to. Writes what happened to Temp/moving-floors-<lane>.txt.
    public static class MovingFloorsTrial
    {
        const float WalkSpeed = 2f, Near = 0.12f, AtItsEnd = 0.02f, TableAt = 32f, LongestRide = 150f, SecondsToSettle = 1.5f, JustCame = 0.4f;
        static readonly float[] Stops = { 10.3f, 22f, 27.4f, 35.6f, 40.7f };

        enum Doing { Waits, Boards, Rides, Leaves, Falls, IsBack }

        // `fallAt` is the stop, 1 to 3, that the rider leaves for the floor once; 0 for none.
        public static void Ride(string letter, int fallAt)
        {
            if (!PlaySteps.IsReady) throw new InvalidOperationException("The world isn't running yet: press Play and wait until it is ready.");
            var root = GameObject.Find("MovingFloors").transform;
            var course = GameObject.Find("MovingFloors").GetComponentsInChildren<Variables>().First(holder => holder.declarations.IsDefined("floorLane")).declarations;
            var decks = (List<GameObject>)course.Get("decks");
            var lane = letter == "A" ? 0 : 1;
            var side = decks[lane * 4].transform.localPosition.x;
            var ball = GameObject.Find("LocoBall").transform;
            var notes = new List<string>();
            var began = EditorApplication.timeSinceStartup;
            double last = began, since = began, cameAt = began;
            var (stop, doing, line) = (0, Doing.Waits, "");
            var path = $"Temp/moving-floors-{letter}.txt";
            File.WriteAllText(path, "still running");

            Place(new Vector3(side, 0.3f, Stops[0]));
            var starts = began + SecondsToSettle;
            var pressed = false;
            EditorApplication.update += Step;

            Vector3 Feet() => root.InverseTransformPoint(ball.position) + Vector3.down * 0.24f;
            void Place(Vector3 spot)
            {
                Camera.main.transform.root.position += root.TransformPoint(spot) + Vector3.up * 0.26f - ball.position;
                Physics.SyncTransforms();
            }
            void Note(string words) => notes.Add($"{EditorApplication.timeSinceStartup - began:0.0} {words}, feet {Feet():F2}");
            void Turn(Doing next)
            {
                (doing, since) = (next, EditorApplication.timeSinceStartup);
                Note($"{next} at stop {stop}");
            }
            bool Walks(float x, float z, float seconds)
            {
                var way = new Vector3(x, 0f, z) - Vector3.Scale(Feet(), new Vector3(1f, 0f, 1f));
                Camera.main.transform.root.position += root.TransformDirection(Vector3.ClampMagnitude(way, WalkSpeed * seconds));
                Physics.SyncTransforms();
                return way.magnitude < Near;
            }

            void Step()
            {
                EditorApplication.QueuePlayerLoopUpdate();
                var now = EditorApplication.timeSinceStartup;
                var seconds = Mathf.Min((float)(now - last), 0.05f);
                last = now;
                try
                {
                    if (EditorApplication.isPlaying && now - began < LongestRide)
                    {
                        if (now < starts) return;
                        if (!pressed)
                        {
                            var button = ((GameObject)course.Get("startButton")).transform;
                            PlaySteps.Press(button.parent, button.name);
                            Place(new Vector3(side, 0.3f, Stops[0]));
                            pressed = true;
                            Note("START pressed");
                            return;
                        }
                        var seen = $"running {course.Get("running")} lane {course.Get("lane")} stop {course.Get("stop")} deck {course.Get("deck")} rode {course.Get("rode")} done {course.Get("done")} took {course.Get("took")} \"{((TMPro.TMP_Text)course.Get("lineText")).text}\"";
                        if (seen != line) Note(line = seen);
                        if (!Act(seconds, now)) return;
                    }
                }
                catch (Exception fault)
                {
                    Note(fault.ToString());
                }
                EditorApplication.update -= Step;
                Note("end");
                File.WriteAllLines(path, notes);
            }

            // True once the ride is over.
            bool Act(float seconds, double now)
            {
                if (stop == 4) return now - since > 3.0;
                var deck = decks[lane * 4 + stop];
                var values = deck.GetComponent<Variables>().declarations;
                float share = Convert.ToSingle(values.Get("share")), end = Convert.ToSingle(values.Get("end"));
                var turns = stop == 2;
                if (Mathf.Abs(share - (1f - end)) > AtItsEnd) cameAt = now;
                var middle = deck.transform.localPosition;
                switch (doing)
                {
                    case Doing.Waits:
                        if (stop == fallAt && fallAt > 0)
                        {
                            fallAt = 0;
                            // Off the high stops over the side, and off the low one onto the floor in front of it.
                            Place(stop == 1 ? new Vector3(side, 0.35f, 19f) : new Vector3(side + 2.4f, 2.5f, Stops[stop]));
                            Turn(Doing.Falls);
                        }
                        else if ((turns || cameAt < now && now - cameAt < JustCame) && CountsNow()) Turn(Doing.Boards);
                        break;
                    case Doing.Falls:
                        if (now - since > 2.0) Turn(Doing.IsBack);
                        break;
                    case Doing.IsBack:
                        if (now - since > 0.5) Turn(Doing.Waits);
                        break;
                    case Doing.Boards:
                        if (!turns && Mathf.Abs(share - (1f - end)) > AtItsEnd) throw new InvalidOperationException("The deck left before the rider was on it.");
                        if (Walks(side, turns ? TableAt : middle.z, seconds)) Turn(Doing.Rides);
                        break;
                    case Doing.Rides:
                        if (turns ? now - since > 3.0 : Mathf.Abs(share - end) < AtItsEnd) Turn(Doing.Leaves);
                        break;
                    case Doing.Leaves:
                        if (!Walks(side, Stops[stop + 1], seconds)) break;
                        stop++;
                        Turn(Doing.Waits);
                        break;
                }
                return false;
            }

            // The first tram that counts leaves at zero, so the rider gets on while the last two seconds run.
            bool CountsNow() => (bool)course.Get("gone") || (bool)course.Get("running") && float.Parse(((TMPro.TMP_Text)course.Get("timeText")).text, System.Globalization.CultureInfo.InvariantCulture) < 2.1f;
        }

        static T First<T>(this T[] all, Predicate<T> fits) => Array.Find(all, fits);
    }
}
