using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using SideQuest.FlexaBody;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TestField.Building
{
    // Throws at, shoots at and walks into the wall panels of room 08 in Play mode: one line a check in `Temp`, END last.
    public static class BreakTheWallsTrials
    {
        const string Board = "BreakTheWalls/Board/StopwatchConsole", Ball = "LookSample/Ball4Kg", OtherCrate = "Crate2Kg 1";
        const float Settle = 0.8f, HitsWithin = 0.6f, ThrownFrom = 1.2f, SoftFrom = 0.32f, Hard = 8f, Soft = 1.5f, WalkSeconds = 2.5f, Cooldown = 1.7f, HomeWithin = 6f, Shortened = 6f, Fastest = 15f, WallBehind = 0.0975f, Beat = 3f;
        static readonly Vector3 Middle = new Vector3(24f, 0f, 57f), Doorway = new Vector3(10.5f, 0f, 57f);

        static GameObject Holder => GameObject.Find(BreakTheWalls.GamePath);
        static VariableDeclarations State => Variables.Object(Holder);
        static List<GameObject> Panels => State.Get<List<GameObject>>("panels");
        static string Line => GameObject.Find("BreakTheWalls/Board/Line").GetComponent<TMPro.TMP_Text>().text;

        // `parts` separated by commas: hits, shots, round, crates, window, latchkey; with player 2 in the room two-hits, two-win, two-late.
        public static void Start(string file, string parts)
        {
            var path = DoorwayTrials.Prepare(file);
            DoorwayTrials.Run(path, Trials(path, parts.Split(',')));
        }

        static IEnumerator<IEnumerator> Trials(string path, string[] parts)
        {
            var trials = new Dictionary<string, Func<string, IEnumerator>>
                { ["hits"] = Hits, ["shots"] = Shots, ["round"] = Round, ["crates"] = Crates, ["window"] = Window, ["latchkey"] = LatchkeyRefused, ["two-hits"] = TwoHits, ["two-win"] = TwoWin, ["two-late"] = TwoLate };
            foreach (var part in parts)
            {
                yield return ResizerTrials.Flat(Rebuilt());
                yield return ResizerTrials.Flat(trials[part](path));
            }
            yield return ResizerTrials.Flat(Rebuilt());
        }

        static void Say(string path, bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");

        static string Gone()
        {
            var panels = Panels;
            return "[" + string.Join(" ", Enumerable.Range(0, panels.Count).Where(index => !panels[index].activeSelf)) + "]";
        }

        static string Only(params int[] broken) => "[" + string.Join(" ", broken.OrderBy(index => index)) + "]";

        static IEnumerator Rebuilt()
        {
            PlaySteps.Press(GameObject.Find(Board).transform, "Reset");
            yield return Settle;
            PlaySteps.Teleport(Middle, Vector3.right);
            yield return Settle;
        }

        static Rigidbody Own(string thing)
        {
            var body = GameObject.Find(thing).GetComponent<Rigidbody>();
            body.GetComponent<BSSyncedObject>()._TakeOwnership();
            return body;
        }

        // Out into the room from the panel's face.
        static Vector3 Out(GameObject panel) => -panel.transform.forward;

        static void Throw(Rigidbody body, Vector3 from, Vector3 speed)
        {
            body.GetComponent<BSSyncedObject>()._TakeOwnership();
            body.isKinematic = false;
            body.transform.SetPositionAndRotation(from, Quaternion.LookRotation(speed));
            (body.position, body.rotation) = (from, body.transform.rotation);
            (body.linearVelocity, body.angularVelocity) = (speed, Vector3.zero);
            Physics.SyncTransforms();
        }

        static double Clocked => DateTime.UtcNow.TimeOfDay.TotalSeconds;

        // One crate a panel, on a beat of the clock both copies share. The crates are taken first, as a crate only strikes for the copy that owns it.
        internal static void Strike(int[] panels)
        {
            var crates = panels.Select((_, place) => Own("BreakTheWalls/Crates/" + BreakTheWalls.CrateNames[(place + (WatcherTrials.IsClone ? 3 : 0)) % BreakTheWalls.CrateNames.Length])).ToArray();
            var throwAt = (Math.Floor(Clocked / Beat) + 1d) * Beat;
            EditorApplication.CallbackFunction step = null;
            step = () =>
            {
                if (Clocked < throwAt) return;
                EditorApplication.update -= step;
                if (!EditorApplication.isPlaying) return;
                foreach (var (panel, crate) in panels.Select((index, place) => (Panels[index], crates[place]))) Throw(crate, panel.transform.position + Out(panel) * 0.6f, -Out(panel) * Hard);
            };
            EditorApplication.update += step;
        }

        // Writes every change this copy sees until Play mode stops, with the clock both copies share.
        internal static void Watch(string file)
        {
            var path = WatcherTrials.TempFolder + file + ".txt";
            File.WriteAllText(path, "");
            var last = "";
            EditorApplication.CallbackFunction step = null;
            step = () =>
            {
                if (!EditorApplication.isPlaying)
                {
                    EditorApplication.update -= step;
                    return;
                }
                if (!PlaySteps.IsReady || Holder == null) return;
                var state = State;
                var seen = $"gone {Gone()} open {state.Get<float>("open")} shards {(state.Get<ParticleSystem>("shards").particleCount > 0 ? "flying" : "none")} sound {(state.Get<AudioSource>("breakSound").isPlaying ? "playing" : "silent")} jingle {(state.Get<AudioSource>("gameSound").isPlaying ? "playing" : "silent")} window {(state.Get<GameObject>("window").activeSelf ? "on" : "off")} {Clock}";
                if (seen == last) return;
                last = seen;
                File.AppendAllText(path, $"{DateTime.UtcNow.TimeOfDay.TotalSeconds:0.00} {seen}\n");
            };
            EditorApplication.update += step;
        }

        static IEnumerator Hits(string path)
        {
            var shards = State.Get<ParticleSystem>("shards");
            var sound = State.Get<AudioSource>("breakSound");
            var broken = new List<int>();
            foreach (var (thing, index) in new[] { ("BreakTheWalls/Crates/" + BreakTheWalls.CrateNames[0], 2), ("BreakTheWalls/Crates/" + BreakTheWalls.CrateNames[1], 20), ("BreakTheWalls/Crates/" + BreakTheWalls.CrateNames[2], 30), (Ball, 12), (OtherCrate, 25) })
            {
                var panel = Panels[index];
                var body = Own(thing);
                yield return 0.1f;
                Throw(body, panel.transform.position + Out(panel) * SoftFrom, -Out(panel) * Soft);
                yield return HitsWithin;
                Say(path, Gone() == Only(broken.ToArray()), $"{thing} at {Soft} m/s against panel {index}: gone {Gone()}");
                Throw(body, panel.transform.position + Out(panel) * ThrownFrom, -Out(panel) * Hard);
                broken.Add(index);
                yield return 0.25f;
                var isThere = Vector3.Distance(shards.transform.position, panel.transform.position) < 0.01f && Vector3.Distance(sound.transform.position, panel.transform.position) < 0.01f;
                Say(path, Gone() == Only(broken.ToArray()), $"{thing} at {Hard} m/s against panel {index}: gone {Gone()}, \"{Line}\", open {State.Get<float>("open")}");
                Say(path, isThere && shards.particleCount > 0 && sound.isPlaying, $"shards {shards.particleCount} and sound {(sound.isPlaying ? "playing" : "silent")} {Vector3.Distance(shards.transform.position, panel.transform.position) * 100f:0.0} and {Vector3.Distance(sound.transform.position, panel.transform.position) * 100f:0.0} cm from the panel");
                yield return HitsWithin;

                Throw(body, panel.transform.position + Out(panel) * ThrownFrom, -Out(panel) * Fastest);
                var deepest = float.MaxValue;
                for (var began = Time.time; Time.time - began < HitsWithin;)
                {
                    deepest = Mathf.Min(deepest, Vector3.Dot(body.position - panel.transform.position, Out(panel)));
                    yield return 0f;
                }
                var ends = Vector3.Dot(body.position - panel.transform.position, Out(panel));
                Say(path, deepest > -WallBehind && ends > 0f && Gone() == Only(broken.ToArray()), $"{thing} into the hole at {Fastest} m/s: its middle comes no nearer than {(deepest + WallBehind) * 100f:0.0} cm to the hall's wall and ends {(ends + WallBehind) * 100f:0.0} cm from it, gone {Gone()}");
            }

            var walked = Panels[4];
            foreach (var isRunning in new[] { false, true })
            {
                PlaySteps.Teleport(new Vector3(33f, 0f, walked.transform.position.z), Vector3.right);
                yield return Settle;
                DoorwayTrials.Keys(isRunning ? new[] { Key.W, Key.LeftShift } : new[] { Key.W });
                yield return WalkSeconds;
                DoorwayTrials.Keys();
                Say(path, Gone() == Only(broken.ToArray()), $"player {(isRunning ? "runs" : "walks")} into panel 4, head at {Camera.main.transform.position:F2}: gone {Gone()}");
            }
        }

        static IEnumerator Shots(string path)
        {
            var gun = GameObject.Find("PhaserRange/Phaser").transform;
            var broken = new List<int>();
            foreach (var (words, stands, index, aside) in new[] { ("in the room", Middle, 11, 0f), ("in the room, by the panel's edge", Middle, 18, 1.1f), ("from the doorway", Doorway, 7, 0f), ("from the walkway, 18.1 m from the hall's middle", new Vector3(5.9f, 0f, 57f), 34, 0f) })
            {
                PlaySteps.Teleport(stands, Vector3.right);
                yield return Settle;
                while (Time.time < Variables.Object(gun.gameObject).Get<float>("readyAt")) yield return 0.1f;
                var panel = Panels[index];
                WatcherTrials.Shoot(gun, stands + new Vector3(0.6f, 1.5f, 0f), panel.transform.position + panel.transform.right * aside);
                yield return Settle;
                broken.Add(index);
                Say(path, Gone() == Only(broken.ToArray()), $"phaser {words} at panel {index}: gone {Gone()}, \"{Line}\", the shot ended at {(Vector3)Variables.Object(gun.gameObject).Get(GunAim.End):F2}");
                yield return Cooldown;
            }
        }

        static IEnumerator BreakAll()
        {
            var crates = BreakTheWalls.CrateNames.Select(name => Own("BreakTheWalls/Crates/" + name)).ToArray();
            yield return 0.2f;
            for (var index = 0; index < Panels.Count; index++)
            {
                var panel = Panels[index];
                Throw(crates[index % crates.Length], panel.transform.position + Out(panel) * 0.6f, -Out(panel) * Hard);
                yield return 0.25f;
            }
        }

        static string Clock => $"state running {State.Get<bool>("running")}, won {State.Get<bool>("won")}, lost {State.Get<bool>("lost")}, best {State.Get<float>("best"):0.0}, line \"{Line}\"";

        static IEnumerator Round(string path)
        {
            var console = GameObject.Find(Board).transform;
            PlaySteps.Press(console, "Start");
            yield return Settle;
            Say(path, State.Get<bool>("running"), $"START: {Clock}");
            PlaySteps.Teleport(Middle, Vector3.right);
            for (var breaking = BreakAll(); breaking.MoveNext();) yield return breaking.Current;
            yield return Settle;
            var best = State.Get<float>("best");
            Say(path, State.Get<bool>("won") && State.Get<float>("open") == Panels.Count && best > 0f, $"all broken: gone {Panels.Count(panel => !panel.activeSelf)}, open {State.Get<float>("open")}, {Clock}");

            PlaySteps.Press(console, "Start");
            var wins = 0;
            for (var began = Time.time; Time.time - began < 4f;)
            {
                if (Time.time - began > 0.5f && State.Get<bool>("won")) wins++;
                yield return 0f;
            }
            Say(path, wins == 0 && State.Get<bool>("running") && Gone() == Only(), $"START right after the win: frames won {wins}, gone {Gone()}, open {State.Get<float>("open")}, {Clock}");

            var limit = State.Get<float>("limit");
            State.Set("limit", Shortened);
            yield return Shortened;
            Say(path, State.Get<bool>("lost") && State.Get<float>("best") == best, $"time up, with the limit set to {Shortened} s for the trial: {Clock}");
            State.Set("limit", limit);

            Throw(Own("BreakTheWalls/Crates/" + BreakTheWalls.CrateNames[0]), Panels[3].transform.position + Out(Panels[3]) * ThrownFrom, -Out(Panels[3]) * Hard);
            yield return HitsWithin;
            var before = Gone();
            PlaySteps.Press(console, "Reset");
            yield return Settle;
            Say(path, before == Only(3) && Gone() == Only() && State.Get<float>("best") == 0f, $"RESET: gone {before} before and {Gone()} after, {Clock}");
        }

        static IEnumerator Crates(string path)
        {
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            var homes = State.Get<List<Vector3>>("homes");
            foreach (var button in new[] { "Reset", "Start" })
            {
                var crates = BreakTheWalls.CrateNames.Select(name => Own("BreakTheWalls/Crates/" + name)).ToArray();
                yield return 0.3f;
                for (var index = 1; index < crates.Length; index++) Throw(crates[index], new Vector3(16f + index, 1f, 57f), Vector3.right);
                PlaySteps.Teleport(new Vector3(20f, 0f, 61f), Vector3.right);
                yield return Settle;
                var grip = crates[0].GetComponentInChildren<BSGrabHandle>().GetComponent<Collider>();
                for (var taking = CarryTrials.PickUp(grip); taking.MoveNext();) yield return taking.Current;
                var held = CarryTrials.Holds(grip);
                PlaySteps.Press(GameObject.Find(Board).transform, button);
                var pressed = Time.time;
                float Farthest() => crates.Select((crate, index) => Vector3.Distance(crate.position, homes[index])).Max();
                while (Time.time - pressed < HomeWithin && Farthest() > 0.1f) yield return 0f;
                Say(path, held && !hand.IsGrabbing && Farthest() < 0.1f, $"{button} with one crate {(held ? "" : "NOT ")}in the hand: hand {(hand.IsGrabbing ? "still holds" : "empty")}, all within {Farthest() * 100f:0.0} cm of home after {Time.time - pressed:0.0} s");
                yield return Settle;
            }
        }

        static IEnumerator Window(string path)
        {
            var window = State.Get<GameObject>("window");
            Say(path, !window.activeSelf, $"in the room with every panel up: {(window.activeSelf ? "on" : "off")}");
            var panel = Panels[3];
            Throw(Own("BreakTheWalls/Crates/" + BreakTheWalls.CrateNames[0]), panel.transform.position + Out(panel) * ThrownFrom, -Out(panel) * Hard);
            while (panel.activeSelf) yield return 0f;
            for (var fading = Faded(path, window, true, "a panel falls"); fading.MoveNext();) yield return fading.Current;
            foreach (var (words, spot, isOn) in new[] { ("4 m before the doorway", new Vector3(8f, 0f, 57f), false), ("2.5 m before the doorway", new Vector3(9.5f, 0f, 57f), true), ("a teleport to the spawn", new Vector3(0f, 0f, 0f), false), ("room 07, behind the wall", new Vector3(24f, 0f, 43f), false), ("back in the room", Middle, true) })
            {
                PlaySteps.Teleport(spot, Vector3.right);
                for (var fading = Faded(path, window, isOn, words); fading.MoveNext();) yield return fading.Current;
            }
            PlaySteps.Press(GameObject.Find(Board).transform, "Reset");
            for (var fading = Faded(path, window, false, "RESET, still in the room"); fading.MoveNext();) yield return fading.Current;
        }

        // How long the change takes, and how many frames it is part way.
        static IEnumerator Faded(string path, GameObject window, bool isOn, string words)
        {
            var began = Time.time;
            var between = 0;
            float Seen() => State.Get<float>("seen");
            while (Time.time - began < 3f && !(window.activeSelf == isOn && Seen() == (isOn ? 1f : 0f)))
            {
                if (Seen() > 0f && Seen() < 1f) between++;
                yield return 0f;
            }
            var took = Time.time - began;
            yield return 1f;
            var opacity = window.GetComponent<Renderer>().material.GetFloat("_Opacity");
            Say(path, window.activeSelf == isOn && Mathf.Approximately(Seen(), isOn ? 1f : 0f) && (!isOn || Mathf.Approximately(opacity, 1f)), $"{words}: {(window.activeSelf ? "on" : "off")} after {took:0.00} s, {between} frames part way, opacity {opacity:0.00}");
        }

        static IEnumerator LatchkeyRefused(string path)
        {
            var gun = GameObject.Find(Latchkey.Root).transform.Find(Latchkey.GunName);
            var state = Variables.Object(gun.gameObject);
            var hole = Panels[13];
            Throw(Own("BreakTheWalls/Crates/" + BreakTheWalls.CrateNames[0]), Panels[5].transform.position + Out(Panels[5]) * ThrownFrom, -Out(Panels[5]) * Hard);
            yield return HitsWithin;
            foreach (var (words, at, isTaken) in new[] { ("a standing panel", hole.transform.position, false), ("a hole", Panels[5].transform.position, false), ("the bare wall over the panels", new Vector3(36f, 5.2f, 57f), false), ("the bare north wall", new Vector3(30.2f, 1.2f, 67f), true), ("the floor", new Vector3(26f, 0f, 61f), true) })
            {
                while (Time.time < state.Get<float>("readyAt")) yield return 0.1f;
                WatcherTrials.Shoot(gun, new Vector3(27f, 1.5f, 60f), at);
                yield return Settle;
                var took = state.Get<bool>("good");
                Say(path, took == isTaken, $"Latchkey at {words}: {(took ? "took hold" : "refused")}, gone {Gone()}");
                yield return Cooldown;
            }
        }

        // Player 2 looks for an order once a second.
        static IEnumerator Tell(string words)
        {
            WatcherTrials.Order((int)(Clocked * 10d), words);
            yield return 1.3f;
        }

        static IEnumerator Tidy()
        {
            for (var telling = Tell("teleport 20 0 53 90"); telling.MoveNext();) yield return telling.Current;
        }

        // Both sides throw on the same beat, so the order goes out right after one.
        static IEnumerator Together(int[] mine, string theirs)
        {
            while (Clocked % Beat > 0.3d) yield return 0f;
            if (theirs != null) WatcherTrials.Order((int)(Clocked * 10d), "wall " + theirs);
            Strike(mine);
            yield return Beat + 0.8f;
        }

        static Transform Other => BSScene.Instance().users.First(user => !user.isLocal).Head;

        static IEnumerator TwoHits(string path)
        {
            for (var tidying = Tidy(); tidying.MoveNext();) yield return tidying.Current;
            Watch("walls-seen-1");
            for (var telling = Tell("walls walls-seen"); telling.MoveNext();) yield return telling.Current;
            foreach (var (words, mine, theirs, broken) in new[] { ("player 1 breaks 2", new[] { 2 }, null, new[] { 2 }), ("player 2 breaks 9", new int[0], "9", new[] { 2, 9 }), ("at the same moment, 4 and 14", new[] { 4 }, "14", new[] { 2, 4, 9, 14 }), ("at the same moment, both the same panel, 6", new[] { 6 }, "6", new[] { 2, 4, 6, 9, 14 }) })
            {
                for (var striking = Together(mine, theirs); striking.MoveNext();) yield return striking.Current;
                Say(path, Gone() == Only(broken) && State.Get<float>("open") == broken.Length, $"{words}: player 1 sees gone {Gone()}, open {State.Get<float>("open")}");
            }

            var crate = Own("BreakTheWalls/Crates/" + BreakTheWalls.CrateNames[0]);
            yield return 0.3f;
            var stood = Other.position;
            Throw(crate, stood + new Vector3(-1.5f, -0.4f, 0f), Vector3.right * Hard);
            var farthest = 0f;
            for (var began = Time.time; Time.time - began < 1.5f;)
            {
                farthest = Mathf.Max(farthest, Vector3.ProjectOnPlane(Other.position - stood, Vector3.up).magnitude);
                yield return 0f;
            }
            Say(path, crate.position.x > stood.x + 1f && farthest < 0.05f, $"a crate thrown through player 2 at {stood:F2} ends at {crate.position:F2}; player 2 moved {farthest * 100f:0.0} cm at most");

            var name = BreakTheWalls.CrateNames[4];
            for (var telling = Tell("take BreakTheWalls/Crates/" + name); telling.MoveNext();) yield return telling.Current;
            yield return Settle;
            var held = GameObject.Find("BreakTheWalls/Crates/" + name).transform;
            var from = held.position;
            PlaySteps.Press(GameObject.Find(Board).transform, "Reset");
            yield return HomeWithin;
            var off = Vector3.Distance(held.position, State.Get<List<Vector3>>("homes")[4]);
            Say(path, off < 0.1f && Vector3.Distance(from, Other.position) < 1.5f && Gone() == Only(), $"RESET by player 1 with a crate in player 2's hand, {Vector3.Distance(from, Other.position):0.00} m from their head: {off * 100f:0.0} cm from home on player 1's copy, gone {Gone()}");
        }

        static IEnumerator TwoWin(string path)
        {
            for (var tidying = Tidy(); tidying.MoveNext();) yield return tidying.Current;
            Watch("walls-won-1");
            for (var telling = Tell("walls walls-won"); telling.MoveNext();) yield return telling.Current;
            PlaySteps.Press(GameObject.Find(Board).transform, "Start");
            yield return Settle;
            PlaySteps.Teleport(Middle, Vector3.right);
            for (var from = 0; from < 34; from += 6)
                for (var striking = Together(Enumerable.Range(from, 3).ToArray(), string.Join(" ", Enumerable.Range(from + 3, 3).Where(index => index < 34))); striking.MoveNext();) yield return striking.Current;
            Say(path, State.Get<float>("open") == 34f && State.Get<bool>("running"), $"two left: gone {Panels.Count(panel => !panel.activeSelf)}, {Clock}");
            for (var striking = Together(new[] { 34 }, "35"); striking.MoveNext();) yield return striking.Current;
            yield return 2f;
            Say(path, State.Get<bool>("won") && State.Get<float>("open") == 36f, $"the last two at the same moment: {Clock}");
        }

        static IEnumerator TwoLate(string path)
        {
            for (var tidying = Tidy(); tidying.MoveNext();) yield return tidying.Current;
            for (var telling = Tell("walls walls-late"); telling.MoveNext();) yield return telling.Current;
            for (var striking = Together(new[] { 1, 11, 21 }, null); striking.MoveNext();) yield return striking.Current;
            for (var telling = Tell("leave"); telling.MoveNext();) yield return telling.Current;
            yield return 2f;
            for (var striking = Together(new[] { 31 }, null); striking.MoveNext();) yield return striking.Current;
            for (var telling = Tell("join"); telling.MoveNext();) yield return telling.Current;
            yield return 12f;
            for (var striking = Together(new[] { 5 }, null); striking.MoveNext();) yield return striking.Current;
            Say(path, Gone() == Only(1, 5, 11, 21, 31), $"player 1 at the end: gone {Gone()}");
        }
    }
}
