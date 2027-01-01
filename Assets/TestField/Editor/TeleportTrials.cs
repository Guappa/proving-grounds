using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using BS;
using BS.VisualScripting;
using SideQuest.FlexaBody;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TestField.Building
{
    // Teleports a player who holds something, by every way the SDK has, and measures each physics step what becomes of it: one line a trip in `Temp`, END last, the steps in `.track`.
    public static class TeleportTrials
    {
        public const string Hop = "own hop", Net = "safety net";

        const float Settle = 0.7f, Sits = 1f, Watch = 1.5f, HopKeyDown = 1.2f, HopLength = 4.6f, NetAbovePlayer = 5f, SeatHeight = 0.5f, SeatReady = 0.2f;
        const int PickUpTries = 3;
        // What counts as moved at once, as the hand's usual hold on a thing, and as landed in place.
        const float JumpLength = 0.5f, SameGap = 0.15f, LandsWithin = 0.6f;
        const float TurnedBy = 90f, ScanStep = 10f, FloorUneven = 0.1f, BodyRadius = 0.35f, BodyTop = 1.7f, ChestHeight = 1.2f;
        const int WallLayer = 14;
        // Along the arrival hall, from its middle to its walls.
        static readonly float[] Across = { 0f, 5f, -5f, 8.5f, -8.5f, 10.2f, -10.2f }, Along = { 20f, 16f, 10f, 30f, 0f, 40f, -10f };

        struct Moment
        {
            public float time, speed;
            public Vector3 head, hand, thing;
            public bool isHeld;
        }

        sealed class Record
        {
            public readonly List<Moment> steps = new List<Moment>();
            public int eventStep = -1;
            public Vector3 handAtEvent, landing;
            public float Gap(int step) => Vector3.Distance(steps[step].hand, steps[step].thing);
        }

        static Transform Head => Camera.main.transform;

        // `items` are scene paths of the colliders to hold. No trip begins once `seconds` are up, and what is left out is written down.
        public static void Start(string file, string[] items, string[] routes, float[] distances, float seconds)
        {
            var unknown = routes.Except(Routes.Select(route => route.name)).ToArray();
            if (unknown.Length > 0) throw new ArgumentException($"No way of teleporting is called {string.Join(", ", unknown)}. There are: {string.Join(", ", Routes.Select(route => route.name))}.");
            var path = DoorwayTrials.Prepare(file);
            File.WriteAllText(path + ".track", "");
            DoorwayTrials.Run(path, UntilDue(path, Trips(path, items, routes, distances), seconds));
        }

        static readonly (string name, Func<Vector3, float, GameObject> act)[] Routes =
        {
            ("teleporter pad", Pad), ("graph node", Node), ("page TeleportTo", Page), ("spawn", Spawn), (Hop, HopAhead), ("leaving a seat", Seat), (Net, FallCaught)
        };

        static IEnumerator<IEnumerator> UntilDue(string path, IEnumerator<IEnumerator> trips, float seconds)
        {
            var due = Time.realtimeSinceStartup + seconds;
            while (trips.MoveNext())
            {
                if (Time.realtimeSinceStartup > due)
                {
                    var left = 1;
                    while (trips.MoveNext()) left++;
                    File.AppendAllText(path, $"STOPPED at {seconds:0} s with {left} trips left\n");
                    yield break;
                }
                yield return trips.Current;
            }
        }

        static IEnumerator<IEnumerator> Trips(string path, string[] items, string[] routes, float[] distances)
        {
            foreach (var item in items)
                foreach (var (name, act) in routes.Select(route => Routes.First(each => each.name == route)))
                    if (name == Hop)
                        // How far it goes is the player's aim, so it has no set distance.
                        for (var turn = 0f; turn < 360f; turn += 120f) yield return Trip(path, item, name, act, turn, false);
                    else
                        foreach (var distance in distances)
                            foreach (var isWalled in name == Net ? new[] { false } : new[] { false, true })
                                yield return Trip(path, item, name, act, distance, isWalled);
        }

        static IEnumerator Trip(string path, string item, string route, Func<Vector3, float, GameObject> act, float distance, bool isWalled)
        {
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            var isHop = route == Hop;
            var label = $"{item.Split('/')[1]} | {route} | {(isHop ? $"facing {distance:0}" : $"{distance:0} m, {(isWalled ? "wall between" : "open")}")} | ";
            void Say(string words) => File.AppendAllText(path, label + words + "\n");

            DoorwayTrials.Keys();
            if (hand.IsGrabbing) hand.ReleaseGrab();
            var way = isHop ? (from: new Vector3(Across[0], 0f, Along[0]), to: Vector3.zero) : Way(Along.SelectMany(z => Across.Select(x => new Vector3(x, 0f, z))), distance, isWalled);
            if (way == null)
            {
                Say("VOID found no two clear spots like that");
                yield break;
            }
            var (start, landing) = way.Value;
            var facing = isHop ? distance : Quaternion.LookRotation(landing - start).eulerAngles.y;
            var ahead = Quaternion.Euler(0f, facing, 0f) * Vector3.forward;
            PlaySteps.Teleport(route == Net ? landing : start, route == Net ? -ahead : ahead);
            yield return Settle;
            // The net puts a player back where the world last placed them, so they leave that spot by their own hops.
            for (var hop = 0; route == Net && hop < Mathf.RoundToInt(distance / HopLength); hop++)
            {
                DoorwayTrials.Keys(Key.Tab);
                yield return HopKeyDown;
                DoorwayTrials.Keys();
                yield return Settle;
            }
            var held = GameObject.Find(item).GetComponent<Collider>();
            for (var tries = 0; tries < PickUpTries && !CarryTrials.Holds(held); tries++)
                for (var taking = CarryTrials.PickUp(held); taking.MoveNext();) yield return taking.Current;
            if (!CarryTrials.Holds(held))
            {
                Say("VOID the hand didn't take it, so nothing was tried");
                yield break;
            }

            var record = new Record { landing = landing };
            var unwatch = WatchSteps(record, held.attachedRigidbody);
            try
            {
                yield return Settle;
                if (!CarryTrials.Holds(held))
                {
                    Say("VOID it slipped out of the hand before the teleport");
                    yield break;
                }
                var before = Head.position;
                var made = act(landing, facing + TurnedBy);
                if (made != null && made.TryGetComponent<BSSeat>(out var seat))
                {
                    yield return SeatReady;
                    seat._Sit();
                    yield return Sits;
                    if (!seat.IsOccupiedByLocalPlayer || !CarryTrials.Holds(held))
                    {
                        Say($"VOID {(seat.IsOccupiedByLocalPlayer ? "sitting down let go of it" : "never got seated")}");
                        UnityEngine.Object.Destroy(made);
                        yield break;
                    }
                    record.steps.Clear();
                    record.eventStep = -1;
                    yield return SeatReady;
                    before = Head.position;
                    seat._Stand();
                }
                if (isHop)
                {
                    yield return HopKeyDown;
                    DoorwayTrials.Keys();
                }
                yield return Watch;
                if (made != null) UnityEngine.Object.Destroy(made);
                Say(Verdict(record, before, isHop || route == Net));
                File.AppendAllText(path + ".track", label + "\n" + string.Concat(record.steps.Select(at => FormattableString.Invariant(
                    $"{at.time:0.000} head {at.head.x:0.00} {at.head.y:0.00} {at.head.z:0.00} hand {at.hand.x:0.00} {at.hand.y:0.00} {at.hand.z:0.00} thing {at.thing.x:0.00} {at.thing.y:0.00} {at.thing.z:0.00} speed {at.speed:0.0} held {at.isHeld}\n"))));
            }
            finally
            {
                unwatch();
                DoorwayTrials.Keys();
            }
        }

        static string Verdict(Record record, Vector3 before, bool isLandingAsked)
        {
            var steps = record.steps;
            var jump = Enumerable.Range(1, Mathf.Max(0, steps.Count - 1)).FirstOrDefault(step => Vector3.Distance(steps[step].hand, steps[step - 1].hand) > JumpLength);
            var seen = record.eventStep < 0 ? "no event" : jump == 0 ? "event" : record.eventStep <= jump ? "event before the next physics step" : $"event {record.eventStep - jump} steps late";
            if (jump == 0) return $"VOID the hand never jumped, {seen}, head moved {Vector3.Distance(before, steps[^1].head):0.00} m";

            // The hop tells no one where it lands: there the head's first place after it stands in.
            var landing = isLandingAsked && record.eventStep < 0 ? steps[Mathf.Min(jump + 1, steps.Count - 1)].head : record.landing;
            var usual = record.Gap(jump - 1);
            var after = Enumerable.Range(jump, steps.Count - jump).ToArray();
            var lastOff = after.LastOrDefault(step => Mathf.Abs(record.Gap(step) - usual) > SameGap);
            var isBack = lastOff != steps.Count - 1;
            var off = lastOff == 0 ? 0f : steps[lastOff].time - steps[jump].time + Time.fixedDeltaTime;
            var missed = Vector3.ProjectOnPlane(steps[^1].head - landing, Vector3.up).magnitude;
            var isHeld = steps[^1].isHeld;
            // Against its place before: by the next sample the thing may have dragged it back.
            var handThere = record.eventStep < 1 ? "" : $", hand {Vector3.Distance(record.handAtEvent, steps[record.eventStep - 1].hand):0.0} m on at the event";
            return $"{(isHeld && lastOff == 0 && missed < LandsWithin ? "ok" : "FAIL")} jumped {Vector3.Distance(landing, before):0.0} m, {seen}{handThere}, "
                + $"gap {usual:0.00} m before, at most {after.Max(record.Gap):0.00} after, {(isBack ? $"usual again after {off:0.00} s" : "never usual again")}, top speed {after.Max(step => steps[step].speed):0.0} m/s, "
                + $"{(isHeld ? "still held" : "let go")}, ends {missed:0.00} m from the landing";
        }

        // Two spots with floor and room for a body, that far apart, with a clear way or a wall between them.
        static (Vector3 from, Vector3 to)? Way(IEnumerable<Vector3> froms, float distance, bool isWalled)
        {
            foreach (var from in froms.Where(HasRoom))
                for (var turn = 0f; turn < 360f; turn += ScanStep)
                {
                    var to = from + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * distance;
                    if (!HasRoom(to)) continue;
                    var isBlocked = isWalled
                        ? Physics.Linecast(from + Vector3.up * ChestHeight, to + Vector3.up * ChestHeight, 1 << WallLayer, QueryTriggerInteraction.Ignore)
                        : Physics.SphereCastAll(from + Vector3.up * ChestHeight, BodyRadius, to - from, distance, ~0, QueryTriggerInteraction.Ignore).Any(hit => !IsPlayer(hit.collider));
                    if (isBlocked == isWalled) return (from, to);
                }
            return null;
        }

        static bool HasRoom(Vector3 spot)
        {
            var floors = Physics.RaycastAll(spot + Vector3.up * ChestHeight, Vector3.down, ChestHeight + FloorUneven, ~0, QueryTriggerInteraction.Ignore).Where(hit => !IsPlayer(hit.collider)).ToArray();
            return floors.Any() && floors.Max(hit => hit.point.y) < spot.y + FloorUneven
                && !Physics.OverlapCapsule(spot + Vector3.up * (FloorUneven + BodyRadius), spot + Vector3.up * (BodyTop - BodyRadius), BodyRadius, ~0, QueryTriggerInteraction.Ignore).Any(each => !IsPlayer(each));
        }

        static bool IsPlayer(Collider part) => part.transform.IsChildOf(Head.root);

        // Notes the player and the thing after each physics step and at the event, until the answer is called.
        static Action WatchSteps(Record record, Rigidbody thing)
        {
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            var body = hand.PhysicsHand.RB;
            void Step() => record.steps.Add(new Moment
            {
                time = Time.fixedTime, head = Head.position, hand = body.position, thing = thing.worldCenterOfMass, speed = thing.linearVelocity.magnitude,
                isHeld = hand.IsGrabbing && hand.GrabbedCollider != null && hand.GrabbedCollider.attachedRigidbody == thing
            });
            void Teleported(CustomEventArgs told)
            {
                if (record.eventStep >= 0) return;
                record.eventStep = record.steps.Count;
                record.handAtEvent = body.position;
                if ((bool)told.arguments[2]) record.landing = (Vector3)told.arguments[0];
                ResetNet();
            }

            var unwatch = PhysicsSteps.Watch(Step, Teleported);
            return () =>
            {
                unwatch();
                ResetNet();
            };
        }

        // Each way makes what it needs, moves the player, and hands back what to clear away.
        static GameObject Pad(Vector3 landing, float facing)
        {
            var pad = new GameObject("Trial pad");
            pad.SetActive(false);
            pad.transform.position = new Vector3(Head.position.x, 0f, Head.position.z);
            var zone = pad.AddComponent<BoxCollider>();
            (zone.isTrigger, zone.center, zone.size) = (true, Vector3.up, new Vector3(1f, 2f, 1f));
            var exit = new GameObject("Trial landing").transform;
            exit.SetPositionAndRotation(landing, Quaternion.Euler(0f, facing, 0f));
            exit.SetParent(pad.transform, true);
            var teleporter = pad.AddComponent<BSTeleporter>();
            teleporter.ShowRuntimeVisual = false;
            teleporter.Destination = exit;
            pad.SetActive(true);
            return pad;
        }

        static GameObject Node(Vector3 landing, float facing)
        {
            const string go = "Go";
            var graph = new FlowGraph();
            var starts = new CustomEvent();
            var moves = new TeleportTo();
            graph.units.Add(starts);
            graph.units.Add(moves);
            starts.name.SetDefaultValue(go);
            moves.targetPosition.SetDefaultValue(landing);
            moves.targetRotationVector.SetDefaultValue(Vector3.up * facing);
            moves.stopVelocity.SetDefaultValue(true);
            graph.controlConnections.Add(new ControlConnection(starts.trigger, moves.inputTrigger));
            var holder = new GameObject("Trial graph");
            holder.SetActive(false);
            holder.AddComponent<ScriptMachine>().nest.SwitchToEmbed(graph);
            holder.SetActive(true);
            CustomEvent.Trigger(holder, go);
            return holder;
        }

        static GameObject Page(Vector3 landing, float facing)
        {
            var words = string.Format(CultureInfo.InvariantCulture, "BS.Scene.GetInstance().TeleportTo(new BS.Vector3({0:0.000}, {1:0.000}, {2:0.000}), {3:0.0}, true)", landing.x, landing.y, landing.z, facing);
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            object view = BSScene.Instance().link.pipe;
            view = view.GetType().GetField("view", any)?.GetValue(view) ?? view.GetType().GetProperty("view", any).GetValue(view);
            var runs = view.GetType().GetMethods(any).First(each => each.Name == "EvaluateJS" && each.GetParameters().Length == 2);
            runs.Invoke(view, new object[] { words, null });
            return null;
        }

        static GameObject Spawn(Vector3 landing, float facing)
        {
            var holder = new GameObject("Trial spawn");
            holder.transform.SetPositionAndRotation(landing, Quaternion.Euler(0f, facing, 0f));
            holder.AddComponent<BSSpawn>()._Spawn();
            return holder;
        }

        static GameObject Seat(Vector3 landing, float facing)
        {
            var holder = new GameObject("Trial seat");
            holder.SetActive(false);
            holder.transform.SetPositionAndRotation(new Vector3(Head.position.x, SeatHeight, Head.position.z), Quaternion.Euler(0f, facing, 0f));
            Mounts.TieToBody(holder);
            var seat = holder.AddComponent<BSSeat>();
            seat.UseExitPosition = true;
            seat.ExitPosition = holder.transform.InverseTransformPoint(landing);
            seat.ShowRuntimeVisual = false;
            holder.SetActive(true);
            return holder;
        }

        // The net catches whoever is below its height, so it is raised over the player until it has.
        static GameObject FallCaught(Vector3 landing, float facing)
        {
            var events = BSScene.Instance().events;
            events.OnEnableSafetyNetChanged.Invoke(true);
            events.OnSafetyNetHeightChanged.Invoke(Head.position.y + NetAbovePlayer);
            return null;
        }

        static void ResetNet()
        {
            var scene = BSScene.Instance();
            scene.events.OnSafetyNetHeightChanged.Invoke(scene.settings.SafetyNetHeight);
            scene.events.OnEnableSafetyNetChanged.Invoke(scene.settings.EnableSafetyNet);
        }

        static GameObject HopAhead(Vector3 landing, float facing)
        {
            DoorwayTrials.Keys(Key.Tab);
            return null;
        }
    }
}
