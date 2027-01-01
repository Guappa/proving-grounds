using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BS;
using SideQuest.FlexaBody;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // One player picks up, carries and throws the other in Play mode's local multiplayer. Either copy can be the small one: WatcherTrials passes the same steps on to player 2.
    public static class CarryPeopleTrials
    {
        const float StepsUpTo = 0.6f, Settle = 0.6f, OrdersReadWithin = 1.3f;
        // In the order of the graph's own numbers for them, which start at 1.
        static readonly string[] PlaceNames = { "head", "left", "right" };

        static VariableDeclarations State => Variables.Object(GameObject.Find(CarryPeople.Root));
        static VariableDeclarations Player => Variables.Object(GameObject.Find(PlayerSize.Root));
        static GrabHand Hand => BSFlexaPlayer.Instance.RightGrabHand;

        // As a hit by the Resizer changes it.
        public static void Become(float size)
        {
            Player.Set(PlayerSize.Wanted, size);
            Player.Set(PlayerSize.Rests, false);
        }

        public static void PickUpOther() => DoorwayTrials.Run(DoorwayTrials.Prepare("carry-pick-up"), new List<IEnumerator> { PickUp() }.GetEnumerator());

        static IEnumerator PickUp()
        {
            var bears = State.Get<List<float>>(CarryGraphs.Bears);
            var grips = State.Get<List<Collider>>(CarryGraphs.Grips);
            // Somebody on the floor before one's own rider.
            var grip = grips.Where(each => each.enabled).OrderBy(each => bears[grips.IndexOf(each)]).First();
            if (Hand.IsGrabbing) Hand.ReleaseGrab();
            // One's own rider comes along on a step, and is in reach already.
            var isBorneByMe = bears[grips.IndexOf(grip)] > 0f;
            if (!isBorneByMe)
            {
                var feet = grip.bounds.center + Vector3.down * (CarryPeople.FeetUnder * grip.transform.localScale.x);
                PlaySteps.Teleport(feet + Vector3.back * StepsUpTo, Vector3.forward);
                yield return Settle;
            }
            ScreenGrabSystem.RequestPickupAt(grip.bounds.center);
        }

        // The hand can't be swung without a headset, so the graph is told how fast it went.
        public static void Throw(Vector3 speed)
        {
            var hands = State.Get<List<float>>(CarryGraphs.Hands);
            for (var slot = 0; slot < hands.Count; slot++)
                if (hands[slot] > 0f) State.Get<List<Vector3>>(CarryGraphs.Swings)[slot] = speed;
            Hand.ReleaseGrab();
        }

        // Lets go of whoever is held with the body at that place: the hand can't be led there without a headset.
        internal static void PutOn(string where)
        {
            var place = Array.IndexOf(PlaceNames, where);
            if (place < 0) throw new ArgumentException($"No place '{where}': use {string.Join(", ", PlaceNames)}.");
            var state = State;
            var slot = state.Get<List<float>>(CarryGraphs.Hands).FindIndex(hands => hands > 0f);
            if (slot < 0) throw new InvalidOperationException("Nobody is held on this copy: order lift first.");
            var eyes = Camera.main.transform;
            var turn = Quaternion.Euler(0f, eyes.eulerAngles.y, 0f);
            var spot = eyes.position + turn * state.Get<List<Vector3>>(CarryGraphs.ReachedPlaces)[place] * Player.Get<float>(PlayerSize.Size);
            var body = state.Get<List<Rigidbody>>(CarryGraphs.Bodies)[slot];
            body.position = body.transform.position = spot;
            Throw(Vector3.zero);
        }

        // On the spot, by the app's own teleport.
        internal static void Turn(float heading)
        {
            var ball = BSFlexaPlayer.Instance.Ball;
            PlaySteps.Teleport(ball.position + Vector3.down * ball.GetComponentInChildren<SphereCollider>().bounds.extents.y, Quaternion.Euler(0f, heading, 0f) * Vector3.forward);
        }

        // Player 2 rides on this player, who walks, turns and nods; then `off` ends it. Both copies' gaps go to WatcherTrials' told file, both players' eyes and the side to pictures.
        // Ways off: "2 getup", "2 teleport <x> <y> <z>", "1 lift", "1 stun", "2 stun", "1 become 0.25", "2 become 1", "1 leave".
        public static void PlayRide(string place, float size, params string[] off)
        {
            var name = "ride-" + place;
            string[] both = { "1 riding", "2 riding" };
            var steps = new[] { $"2 become {size.ToString(CultureInfo.InvariantCulture)}", "wait 5", "1 lift", "wait 2", $"1 puton {place}", "wait 2" }.Concat(both)
                .Concat(new[] { $"1 view {name}", $"2 view {name}", $"1 track {name}", $"2 track {name}", "1 keys W" }).Concat(both).Concat(new[] { "wait 1", "1 keys", "1 turn 90", "wait 1.5" }).Concat(both)
                .Concat(new[] { "1 look 50", "wait 1.5" }).Concat(both).Concat(new[] { "1 look -50", "wait 2" }).Concat(both).Concat(new[] { "1 look 0", "wait 2" })
                .Concat(off).Concat(new[] { "wait 5" }).Concat(both).Concat(new[] { "1 untrack", "2 untrack", $"2 check {name} {string.Join(", ", off)}" });
            Play(name, steps.ToArray());
        }

        // Up is positive. A held look up and a let-go put somebody on the head on a flat screen; up and down again is a nod.
        internal static void Look(float up) => DoorwayTrials.Run(DoorwayTrials.Prepare("carry-look"), new List<IEnumerator> { GunAimTrials.Look(up) }.GetEnumerator());

        // Each rider's seat against the bearer's avatar as this copy draws it: sideways, up and ahead of the anchor, in metres.
        internal static string Riding()
        {
            var state = State;
            var riders = Enumerable.Range(0, CarryPeople.Slots).Where(slot => state.Get<List<float>>(CarryGraphs.Rides)[slot] > 0f).Select(slot =>
            {
                var seat = state.Get<List<BSSeat>>(CarryGraphs.Seats)[slot].transform;
                var anchor = state.Get<List<BSAttachedObject>>(CarryGraphs.Anchors)[slot].transform;
                var isTied = anchor.parent != GameObject.Find(CarryPeople.Root).transform || state.Get<List<float>>(CarryGraphs.Bears)[slot] > 0f;
                var gap = Quaternion.Inverse(seat.rotation) * (seat.position - anchor.position);
                return $"[{slot}: on {PlaceNames[(int)state.Get<List<float>>(CarryGraphs.Rides)[slot] - 1]}, borne by me {state.Get<List<float>>(CarryGraphs.Bears)[slot] > 0f}, bearer {state.Get<List<float>>(CarryGraphs.BearerSizes)[slot]}, "
                    + $"tied {isTied}, seat off anchor {gap.ToString("0.000", CultureInfo.InvariantCulture)}, body off seat {Vector3.Distance(state.Get<List<Rigidbody>>(CarryGraphs.Bodies)[slot].position, seat.position).ToString("0.000", CultureInfo.InvariantCulture)}]";
            }).ToArray();
            return $"player {WatcherTrials.PlayerNumber} {Time.time:0.00} riding {(riders.Length == 0 ? "nobody" : string.Join(" ", riders))}";
        }

        // Each step is "1 <order>" for this copy, "2 <order>" or "3 <order>" for those players, or "wait <seconds>": the orders are WatcherTrials' own.
        public static void Play(string file, params string[] steps) => DoorwayTrials.Run(DoorwayTrials.Prepare(file), new List<IEnumerator> { Steps($"Temp/{file}.txt", steps) }.GetEnumerator());

        static IEnumerator Steps(string path, string[] steps)
        {
            var number = (int)EditorApplication.timeSinceStartup * 100;
            foreach (var step in steps)
            {
                var words = step.Split(' ');
                if (words[0] == "wait")
                {
                    yield return Parsed(words[1]);
                    continue;
                }
                File.AppendAllText(path, $"{Clock} {step} | {Standing()}\n");
                if (words[0] == "1") WatcherTrials.Obey(words.Skip(1).ToArray());
                else
                {
                    WatcherTrials.Order(++number, string.Join(" ", words.Skip(1)), int.Parse(words[0]));
                    yield return OrdersReadWithin;
                }
            }
            File.AppendAllText(path, $"{Clock} done | {Standing()}\n");
        }

        static float Parsed(string number) => float.Parse(number, CultureInfo.InvariantCulture);

        static string Clock => DateTime.UtcNow.TimeOfDay.TotalSeconds.ToString("0.000", CultureInfo.InvariantCulture);

        static Action untrack;

        internal static void Untrack()
        {
            untrack?.Invoke();
            untrack = null;
        }

        // One line a frame: clock, mode, slot, hands, whose the body is, who sits, then body, seat, own head, view, walking ball, right hand, the other's head and the anchor a rider hangs on.
        internal static void Track(string file)
        {
            Untrack();
            var lines = new List<string>();
            var slot = 0;
            void Look()
            {
                var state = State;
                var mine = state.Get<int>(CarryGraphs.Mine);
                var seats = state.Get<List<BSSeat>>(CarryGraphs.Seats);
                var used = Enumerable.Range(0, CarryPeople.Slots).Where(each => state.Get<List<float>>(CarryGraphs.Sizes)[each] > 0f || seats[each].IsOccupiedByOther).ToArray();
                slot = mine >= 0 ? mine : used.Length > 0 ? used[0] : slot;
                var body = state.Get<List<Rigidbody>>(CarryGraphs.Bodies)[slot];
                var other = BSScene.Instance().users.FirstOrDefault(user => !user.isLocal);
                var spots = new[] { body.position, seats[slot].transform.position, Camera.main.transform.position, Camera.main.transform.eulerAngles, BSFlexaPlayer.Instance.Ball.position, Hand.PhysicsHand.RB.position, other?.Head == null ? Vector3.zero : other.Head.position,
                    state.Get<List<BSAttachedObject>>(CarryGraphs.Anchors)[slot].transform.position };
                lines.Add($"{Clock} {state.Get<float>(CarryGraphs.Mode)} {slot} {state.Get<List<float>>(CarryGraphs.Hands)[slot]} {(state.Get<List<BSSyncedObject>>(CarryGraphs.Syncs)[slot]._DoIOwn() ? 1 : 0)} {(seats[slot].IsOccupiedByLocalPlayer ? 1 : seats[slot].IsOccupiedByOther ? 2 : 0)} "
                    + string.Join(" ", spots.Select(spot => $"{Number(spot.x)} {Number(spot.y)} {Number(spot.z)}")));
            }
            Application.onBeforeRender += Look;
            untrack = () =>
            {
                Application.onBeforeRender -= Look;
                File.WriteAllLines(WatcherTrials.TempFolder + file + ".track", lines);
            };
        }

        static string Number(float number) => number.ToString("0.0000", CultureInfo.InvariantCulture);

        // Whether this copy's player stands free on something, sits nowhere and walks the way they look.
        internal static void CheckStanding(string told, string label) => DoorwayTrials.Run(DoorwayTrials.Prepare("carry-check"), new List<IEnumerator> { ResizerTrials.Flat(StandsWell(told, label)) }.GetEnumerator());

        static IEnumerator StandsWell(string told, string label)
        {
            const float overBall = 0.05f, under = 0.3f;
            var size = Player.Get<float>(PlayerSize.Size);
            var ball = BSFlexaPlayer.Instance.Ball;
            var radius = ball.GetComponentInChildren<SphereCollider>().bounds.extents.y;
            var solid = PhaserGraphs.Solid;
            var isOnFloor = Physics.Raycast(ball.position + Vector3.up * overBall, Vector3.down, out var floor, radius + under, solid, QueryTriggerInteraction.Ignore);
            var inside = Physics.OverlapCapsule(ball.position + Vector3.up * (radius + overBall), Camera.main.transform.position, 0.1f * size, solid, QueryTriggerInteraction.Ignore).Where(part => !part.transform.IsChildOf(ball.transform.root)).Select(part => part.name).ToArray();
            var isSeated = BSFlexaPlayer.Instance.IsSeated;
            var walks = "";
            var isStraight = false;
            var spot = ball.position;
            yield return ResizerTrials.WalkEachWay(size, (straight, words) => (isStraight, walks) = (straight, words));
            var isWell = isOnFloor && inside.Length == 0 && !isSeated && isStraight;
            File.AppendAllText(told, $"{Clock} {(isWell ? "ok" : "FAIL")} {label} | on {(isOnFloor ? floor.collider.name : "nothing")}, inside [{string.Join(", ", inside)}], seated {isSeated}, at {Said(spot)}, {walks} | {Standing()}\n");
        }

        internal static void TakeView(string name)
        {
            const float aside = 1.7f, over = 0.2f;
            var own = Camera.main.transform.position;
            var other = BSScene.Instance().users.Where(user => !user.isLocal && user.Head != null).Select(user => user.Head.position).OrderBy(head => Vector3.Distance(head, own)).First();
            Picture.TakeOwnView(name, other);
            var middle = (own + other) / 2f;
            Picture.Take(name + "-side", middle + new Vector3(aside, over, 0f), middle);
        }

        // As the jump does it: the seat lets its player go.
        internal static void GetUp() => WatcherTrials.Tap(UnityEngine.InputSystem.Key.Space);

        // The range's own STUN ME button, pressed from anywhere: its graph hears the click as it hears a hit.
        internal static void Stun() => EventBus.Trigger("OnClick", new CustomEventArgs(BSScene.UnityId(Variables.Object(GameObject.Find("PhaserRange/Stun")).Get<GameObject>("button")).ToString(), new object[] { Vector3.zero, Vector3.up }));

        // Both copies' answers side by side show whether they see the same.
        public static string Standing()
        {
            var state = State;
            var slots = Enumerable.Range(0, CarryPeople.Slots).Where(slot => state.Get<List<float>>(CarryGraphs.Sizes)[slot] > 0f || state.Get<List<Rigidbody>>(CarryGraphs.Bodies)[slot].position.y > -10f).Select(slot =>
            {
                var seat = state.Get<List<BSSeat>>(CarryGraphs.Seats)[slot];
                return $"[{slot}: size {state.Get<List<float>>(CarryGraphs.Sizes)[slot]}, body {Said(state.Get<List<Rigidbody>>(CarryGraphs.Bodies)[slot].position)}, seat {Said(seat.transform.position)}, " +
                    $"mine {state.Get<List<BSSyncedObject>>(CarryGraphs.Syncs)[slot]._DoIOwn()}, grip {state.Get<List<Collider>>(CarryGraphs.Grips)[slot].enabled}, hands {state.Get<List<float>>(CarryGraphs.Hands)[slot]}, sat on by me {seat.IsOccupiedByLocalPlayer}, by another {seat.IsOccupiedByOther}]";
            });
            var heads = BSScene.Instance().users.Where(user => user.Head != null).Select(user => $"{(user.isLocal ? "me" : "other")} {Said(user.Head.position)}");
            return $"{Time.time:0.00} size {Player.Get<float>(PlayerSize.Size)}, mode {state.Get<float>(CarryGraphs.Mode)}, slot {state.Get<int>(CarryGraphs.Mine)}, view {Said(Camera.main.transform.eulerAngles)}, seated {BSFlexaPlayer.Instance.IsSeated} | {string.Join(" ", slots)} | {string.Join(", ", heads)}";
        }

        static string Said(Vector3 spot) => spot.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
