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
    // Tries the door, the cube, RESET, OUT, the lamp, the pits' stairs and the panels of area 16 in Play mode: one line a try in `Temp`, END last.
    // Places are in the room's own frame: X right, Y up, Z in from the way in.
    public static class PuzzleRoomDoorTrials
    {
        const float Settle = 0.8f, DoorSettles = 2.4f, Looks = 0.5f, ArmsReach = 0.7f, Home = 0.3f;
        static readonly Vector3 Rest = new Vector3(0f, 0f, 1.2f), OnPlate = PuzzleRoom.PlateSpot + Vector3.up * 0.3f, Aside = new Vector3(-1f, 0.3f, 24f), InDoorway = new Vector3(6.5f, 0f, 32f), PastDoor = new Vector3(6.5f, 0f, 34.5f);

        static readonly (string name, Vector3 from, Vector3 at, bool takes)[] Panels =
        {
            ("the floor to fall through", new Vector3(7f, 1.5f, 3.9f), new Vector3(7f, 0f, 6.1f), true),
            ("the ceiling over it", new Vector3(7f, 1.5f, 5f), new Vector3(7f, 5.6f, 6.1f), true),
            ("the panel before pit 1", new Vector3(-6.5f, 1.5f, 6.1f), new Vector3(-10.5f, 1.2f, 6.1f), true),
            ("the panel past pit 1", new Vector3(-6.4f, 1.5f, 6.5f), new Vector3(-6.4f, 1.2f, 16.9f), true),
            ("the panel on the right wall", new Vector3(6f, 1.5f, 22f), new Vector3(10.5f, 1.2f, 22f), true),
            ("the panel over the cube's ledge", new Vector3(-6.5f, 5f, 29.4f), new Vector3(-10.5f, 4.7f, 29.4f), true),
            ("the panel over the last ledge", new Vector3(-6.5f, 6f, 34.1f), new Vector3(-10.5f, 5.7f, 34.1f), true),
            ("the way back in", new Vector3(3.2f, 1.5f, 35.4f), new Vector3(3.2f, 1.2f, 32.1f), true),
            ("the launch panel", new Vector3(-7f, 5.9f, 35.6f), new Vector3(-0.9f, 6.5f, 32.15f), true),
            ("the last pit's floor", new Vector3(-7f, 5.9f, 35.6f), new Vector3(-8f, -3f, 40f), true),
            ("steel on the right wall", new Vector3(6f, 1.5f, 10f), new Vector3(10.5f, 1.4f, 14.5f), false),
            ("steel on the first cross wall", new Vector3(0f, 1.5f, 14f), new Vector3(0f, 1.4f, 16.9f), false),
            ("steel on the second cross wall", new Vector3(0f, 1.5f, 28f), new Vector3(0f, 1.4f, 31.9f), false),
            ("steel on the end wall", new Vector3(3f, 1.5f, 44f), new Vector3(3f, 1.4f, 48f), false),
            ("the screen wall", new Vector3(2f, 1.5f, 5.5f), new Vector3(2f, 1.4f, 3.2f), false),
            ("the door", new Vector3(6.5f, 1.5f, 28f), new Vector3(6.5f, 1.4f, 32f), false),
            ("the grey floor", new Vector3(0f, 1.6f, 20f), new Vector3(0f, 0f, 22f), false),
            ("the first pit's floor", new Vector3(-5f, 0.5f, 9f), new Vector3(-5f, -2.5f, 10.8f), false),
            ("the first pit's wall", new Vector3(-5f, -0.8f, 9f), new Vector3(-5f, -1.2f, 13f), false),
            ("the cube's ledge", new Vector3(-6f, 5.1f, 28f), new Vector3(-6f, 3.5f, 29.5f), false),
            ("the roof", new Vector3(0f, 1.6f, 22f), new Vector3(0f, 9.4f, 22.6f), false),
        };

        static Transform Room => GameObject.Find(PuzzleRoom.RootName).transform;
        static VariableDeclarations Game => Variables.Object(Room.Find("Game").gameObject);
        static Rigidbody Cube => Game.Get<Rigidbody>("cubeBody");
        static Vector3 Head => Room.InverseTransformPoint(Camera.main.transform.position);

        // `parts` picks from door, dash, reset, out, lamp, stairs and panels; none means all of them.
        public static void Start(string file, params string[] parts)
        {
            var path = DoorwayTrials.Prepare(file);
            var all = new (string name, Func<string, IEnumerable<IEnumerator>> tries)[]
            {
                ("door", Doors), ("dash", Dashes), ("reset", Resets), ("out", Outs), ("lamp", Lamps), ("stairs", Stairs), ("panels", at => Panels.Select(panel => Shot(at, panel))),
            };
            DoorwayTrials.Run(path, all.Where(part => parts.Length == 0 || parts.Contains(part.name)).SelectMany(part => part.tries(path)).GetEnumerator());
        }

        // Where area 16's cube is on this copy, whether it is loose, ours and in the right hand.
        internal static string CubeState()
        {
            var (at, hand) = (In(Cube.position), BSFlexaPlayer.Instance.RightGrabHand);
            return FormattableString.Invariant($"{at.x:0.00},{at.y:0.00},{at.z:0.00},{(Cube.isKinematic ? "fixed" : "loose")},{(Cube.GetComponent<BSSyncedObject>()._DoIOwn() ? "mine" : "other")},{(hand.IsGrabbing ? "held" : "free")}");
        }

        // How the room stands on this copy, in one line.
        internal static string Standing()
        {
            var state = Game;
            var facts = new[] { "open", "opened", "weighed", "onPlate", "inWay", "blocked", "cubeHolds", "reached" }.Select(name => $"{name}={state.Get(name):0.##}");
            var sync = Cube.GetComponent<BSSyncedObject>();
            return $"PuzzleRoom {string.Join(" ", facts)} door up {DoorUp():0.00} cube {In(Cube.position):F2} {(sync._DoIOwn() ? "mine" : "not mine")} {(Cube.isKinematic ? "fixed" : "loose")} head {Head:F2}";
        }

        static IEnumerable<IEnumerator> Doors(string path)
        {
            yield return CubeHoldsDoor(path);
            yield return PlayerHoldsDoor(path);
            yield return DoorWaits(path);
        }

        static IEnumerator CubeHoldsDoor(string path)
        {
            Move(Aside);
            Put(Aside + Vector3.right * 1.5f);
            yield return DoorSettles;
            Say(path, DoorUp() < 0.02f && !Game.Get<bool>("open"), $"nothing on the plate: door {DoorUp():0.00} m up");
            Put(OnPlate);
            yield return DoorSettles;
            Say(path, IsUp() && Game.Get<bool>("cubeHolds"), $"cube on the plate: door {DoorUp():0.00} m up, its line {(Game.Get<bool>("cubeHolds") ? "green" : "amber")}");
            Move(new Vector3(0f, 0f, -20f));
            yield return 6f;
            Say(path, IsUp(), $"nobody within 48 m for 6 s: door {DoorUp():0.00} m up");
            Move(Aside);
            yield return Settle;
            Say(path, IsUp(), $"back in the room: door {DoorUp():0.00} m up");
            Put(Aside + Vector3.right * 1.5f);
            yield return DoorSettles;
            Say(path, DoorUp() < 0.02f && !Game.Get<bool>("cubeHolds"), $"cube taken off: door {DoorUp():0.00} m up, its line {(Game.Get<bool>("cubeHolds") ? "green" : "amber")}");
        }

        static IEnumerator PlayerHoldsDoor(string path)
        {
            Move(new Vector3(OnPlate.x, 0f, OnPlate.z));
            yield return DoorSettles;
            Say(path, IsUp() && !Game.Get<bool>("cubeHolds"), $"player on the plate: door {DoorUp():0.00} m up, the cube's line {(Game.Get<bool>("cubeHolds") ? "green" : "amber")}");
            Move(Aside);
            yield return DoorSettles;
            Say(path, DoorUp() < 0.02f, $"player off the plate: door {DoorUp():0.00} m up");
        }

        static IEnumerator DoorWaits(string path)
        {
            Put(OnPlate);
            yield return DoorSettles;
            Move(InDoorway);
            yield return Settle;
            Put(Aside);
            yield return 5f;
            Say(path, IsUp(), $"player in the doorway, plate empty for 5 s: door {DoorUp():0.00} m up, head {Head:F2}");
            Move(PastDoor);
            yield return DoorSettles;
            Say(path, DoorUp() < 0.02f, $"player past the doorway: door {DoorUp():0.00} m up");
        }

        // Off the plate at a sprint, from where the plate still counts and nearest the door, straight at the doorway's near and far side.
        static IEnumerable<IEnumerator> Dashes(string path)
        {
            foreach (var jumps in new[] { false, true })
                foreach (var side in new[] { 5.4f, 6.5f })
                    for (var run = 0; run < 2; run++)
                        yield return Dash(path, side, jumps, run);
        }

        static IEnumerator Dash(string path, float side, bool jumps, int run)
        {
            DoorwayTrials.Keys();
            Put(Aside);
            var target = new Vector3(side, 0f, 32f);
            var way = Vector3.ProjectOnPlane(target - OnPlate, Vector3.up).normalized;
            var from = new Vector3(OnPlate.x, 0f, OnPlate.z) - way * 0.6f;
            PlaySteps.Teleport(Room.TransformPoint(from), Room.TransformDirection(way));
            yield return DoorSettles;
            var wasUp = IsUp();
            var began = Time.time;
            var highest = 0f;
            var lowestAhead = 3f;
            DoorwayTrials.Keys(jumps ? new[] { Key.W, Key.LeftShift, Key.Space } : new[] { Key.W, Key.LeftShift });
            while (Time.time - began < 3.5f)
            {
                highest = Mathf.Max(highest, Head.z);
                lowestAhead = Mathf.Min(lowestAhead, DoorUp());
                yield return 0f;
            }
            DoorwayTrials.Keys();
            Say(path, wasUp && highest < 32f, $"dash {run} at x {side:0.0}{(jumps ? ", jumping" : "")}: furthest d {highest:0.00}, door down to {lowestAhead:0.00} m, now {DoorUp():0.00} m{(wasUp ? "" : ", but it was never open")}");
            Move(Rest);
            yield return DoorSettles;
        }

        static IEnumerable<IEnumerator> Resets(string path)
        {
            yield return Reset(path, "on the plate", OnPlate, false);
            yield return Reset(path, "in pit 1", new Vector3(-3f, -2.2f, 10f), false);
            yield return Reset(path, "in pit 2", new Vector3(0f, -2.7f, 40f), false);
            yield return Reset(path, "in the hand", Vector3.zero, true);
        }

        static IEnumerator Reset(string path, string where, Vector3 spot, bool isHeld)
        {
            var button = Game.Get<GameObject>("resetButton").transform;
            LatchkeyTrials.Tell(0, Room.TransformPoint(new Vector3(-10.4f, 0f, 6f)), Room.right);
            PlaySteps.Teleport(button.position - button.parent.forward * ArmsReach - Vector3.up * (button.position.y - Room.position.y), button.parent.forward);
            if (!isHeld) Put(spot);
            yield return Settle;
            var solid = Cube.GetComponentsInChildren<Collider>().First(part => !part.isTrigger);
            if (isHeld)
            {
                for (var taking = CarryTrials.PickUp(solid); taking.MoveNext();) yield return taking.Current;
                if (!CarryTrials.Holds(solid)) File.AppendAllText(path, "VOID RESET with the cube in the hand: the hand didn't take it\n");
            }
            var before = In(Cube.position);
            BSScene.Instance().Click(button.gameObject, button.GetComponent<Collider>().bounds.center, Vector3.up);
            var began = Time.time;
            while (!IsHome() && Time.time - began < 6f) yield return 0f;
            var took = Time.time - began;
            yield return 1f;
            var doorways = GameObject.Find(Latchkey.Root).GetComponentsInChildren<BSTeleporter>(true).Count(doorway => doorway.enabled);
            Say(path, IsHome() && !CarryTrials.Holds(solid) && doorways == 0, $"RESET with the cube {where} ({before:F1}): {(IsHome() ? $"home in {took:0.00} s" : $"still at {In(Cube.position):F2}")}, {(CarryTrials.Holds(solid) ? "still held" : "in no hand")}, {doorways} doorways open");
        }

        static IEnumerable<IEnumerator> Outs(string path) => new[] { "outOne", "outTwo", "outThree" }.Select(name => Out(path, name));

        static IEnumerator Out(string path, string name)
        {
            var button = Game.Get<GameObject>(name + "Button").transform;
            PlaySteps.Teleport(button.position - button.parent.forward * ArmsReach - Vector3.up * (button.position.y - Room.position.y), button.parent.forward);
            yield return Settle;
            var from = Head;
            BSScene.Instance().Click(button.gameObject, button.GetComponent<Collider>().bounds.center, Vector3.up);
            yield return 1.2f;
            var entry = In(Game.Get<Transform>("entry").position);
            Say(path, Vector2.Distance(new Vector2(Head.x, Head.z), new Vector2(entry.x, entry.z)) < 0.4f, $"{name} from {from:F1}: head at {Head:F2}, the way in is {entry:F1}");
        }

        static IEnumerable<IEnumerator> Lamps(string path)
        {
            yield return Lamp(path);
        }

        static IEnumerator Lamp(string path)
        {
            GameObject waits = Game.Get<GameObject>("lampWaits"), reached = Game.Get<GameObject>("lampReached");
            Move(Rest);
            yield return Settle;
            Say(path, waits.activeSelf && !reached.activeSelf, "lamp amber at the way in");
            Move(new Vector3(0f, 0f, 44.8f));
            yield return Settle;
            Say(path, !waits.activeSelf && reached.activeSelf, "lamp green beside it");
            Move(new Vector3(6f, 0f, 45f));
            yield return Settle;
            Say(path, reached.activeSelf, "lamp still green 6 m off");
            Move(Rest);
            yield return Settle;
            Say(path, waits.activeSelf && !reached.activeSelf, "lamp amber again at the way in");
        }

        // From each pit's floor up its stairs, and from under the far wall round to them.
        static IEnumerable<IEnumerator> Stairs(string path)
        {
            yield return Climb(path, "pit 1", PuzzleRoomShell.FirstPit, 2.5f, 11, 9f);
            yield return Climb(path, "pit 2", PuzzleRoomShell.SecondPit, 3f, 13, 9f);
            yield return Climb(path, "pit 2, along the wall", PuzzleRoomShell.SecondPit, 3f, 13, 10.1f);
            yield return Climb(path, "pit 1, along the stairs' open side", PuzzleRoomShell.FirstPit, 2.5f, 11, 8f);
        }

        static IEnumerator Climb(string path, string name, Rect pit, float deep, int steps, float across)
        {
            PlaySteps.Teleport(Room.TransformPoint(new Vector3(across, -deep, Mathf.Min(pit.yMax - 0.4f, pit.yMin + steps * 0.32f + 0.7f))), -Room.forward);
            yield return Settle;
            var from = Head;
            var began = Time.time;
            DoorwayTrials.Keys(Key.W);
            while (Head.z > pit.yMin - 1f && Time.time - began < 6f) yield return 0f;
            DoorwayTrials.Keys();
            Say(path, Head.z < pit.yMin && Head.y > 1f, $"stairs of {name}: from {from:F1} to {Head:F2} in {Time.time - began:0.0} s of walking");
            yield return Settle;
        }

        static IEnumerator Shot(string path, (string name, Vector3 from, Vector3 at, bool takes) panel)
        {
            if (Vector3.Distance(Head, Rest) > 3f)
            {
                Move(Rest);
                yield return Settle;
            }
            var gun = GameObject.Find(Latchkey.Root).transform.Find(Latchkey.GunName);
            gun.GetComponent<Rigidbody>().isKinematic = true;
            LatchkeyTrials.Aim(gun, Room.TransformPoint(panel.from), Room.TransformPoint(panel.at));
            yield return 0.1f;
            var state = Variables.Object(gun.gameObject);
            LatchkeyTrials.Press("OnGunTrigger", state.Get<GameObject>(PhaserGun.FlatScreenGrip), HandSide.RIGHT);
            yield return Looks;
            Say(path, state.Get<bool>("good") == panel.takes, $"{panel.name}: {(state.Get<bool>("good") ? "takes" : "refuses")}");
        }

        static float DoorUp() => Game.Get<Transform>("door").localPosition.y - Game.Get<Vector3>("doorHome").y;

        static bool IsUp() => DoorUp() > PuzzleRoom.DoorRise - 0.02f;

        static bool IsHome() => Vector3.Distance(Cube.position, Game.Get<Vector3>("cubeHome")) < Home;

        static void Move(Vector3 spot) => PlaySteps.Teleport(Room.TransformPoint(spot), Room.forward);

        static void Put(Vector3 spot)
        {
            var body = Cube;
            body.GetComponent<BSSyncedObject>()._TakeOwnership();
            body.isKinematic = false;
            body.transform.SetPositionAndRotation(Room.TransformPoint(spot), Room.rotation);
            body.position = Room.TransformPoint(spot);
            body.linearVelocity = body.angularVelocity = Vector3.zero;
        }

        static Vector3 In(Vector3 spot) => Room.InverseTransformPoint(spot);

        static void Say(string path, bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");
    }
}
