using System.Collections.Generic;
using System.Linq;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // How the decks move, and the race: one shared start, and each copy times its own player alone.
    public static partial class MovingFloors
    {
        // A deck waits, goes, waits and comes back. An hour holds a whole number of rounds, so the race's clock agrees with the decks'.
        const float Round = 12f, Waits = 2f, Goes = 4f, TrailSeconds = 0.2f, ClockSlip = 0.1f, SecondsBetweenClockChecks = 1f, RidesWithin = 22f, StepsWithin = 12f, HourSeconds = 3600f;
        const float LeastLead = 6f, LongestLead = 30f, Limit = 120f, AtItsEnd = 0.15f, Spoilt = -10f, NoTime = 1000000f;
        const int DecksInLane = 4, StopsInLane = 5, TimeDigits = 7, StateDigits = 4;
        // A body starts well above its feet, so only the feet reach a thin zone on the floor.
        const string BodyTag = "BSLocalCharacter", FeetTag = "BSLocalCharacterFeet", AtRest = "S1000", NoBest = "1000000-";

        const int GrabbableLayer = 20;
        static readonly Bounds DeckRoom = new Bounds(Vector3.up * 1.05f, new Vector3(DeckLength, 2f, DeckWidth)), TableRoom = new Bounds(Vector3.up * (High + 1f), new Vector3(2f * TableRadius, 1.9f, 2f * TableRadius));

        static GraphWriter Writer(string name) => new GraphWriter($"{ExperimentParts.GraphFolder}/{name}.asset");

        // Unity's own time moves the decks evenly; the shared clock says where in the round it is, and only a real slip is put right.
        static void KeepClock(GraphWriter writer, float round = Round)
        {
            var shared = writer.Times(writer.Call(typeof(SyncedClock), "Phase01", new[] { typeof(double) }, null, (double)round).result, round);
            var right = writer.Maths("Repeat", writer.Subtract(shared, SoundGraphs.Now(writer)), round);
            writer.Flow(writer.Add(new Start()).trigger, writer.Set("clock", right).assign);
            var slip = writer.Subtract(writer.Maths("Repeat", writer.Plus(writer.Subtract(right, writer.Get("clock")), round / 2f), round), round / 2f);
            var slipped = writer.When(writer.IsMore(writer.Maths("Abs", slip), ClockSlip));
            writer.Flow(Resting.Every(writer, SecondsBetweenClockChecks), slipped.enter);
            writer.Flow(slipped.ifTrue, writer.Set("clock", right).assign);
        }

        static ValueOutput InRound(GraphWriter writer, ValueOutput clock, ValueOutput late) =>
            writer.Maths("Repeat", writer.Subtract(writer.Plus(SoundGraphs.Now(writer), clock), late), Round);

        // 0 at its first end, 1 at its other.
        static ValueOutput ShareAt(GraphWriter writer, ValueOutput moment)
        {
            ValueOutput Leg(float leaves) => SoundGraphs.Share(writer, leaves, leaves + Goes, moment);
            return writer.Subtract(Leg(Waits), Leg(2f * Waits + Goes));
        }

        // Nobody sees a deck move behind a wall. It works its place out from the clock, so it is where it belongs from its first step on; what lies on it keeps it moving.
        static ControlOutput Steps(GraphWriter writer, Bounds room)
        {
            var look = writer.Item(writer.Call(typeof(Component), "GetComponentsInChildren", new[] { typeof(System.Type) }, writer.Read(typeof(Component), "transform"), typeof(MeshRenderer)).result, 0);
            var carries = writer.Call(typeof(Physics), "CheckBox", new[] { typeof(Vector3), typeof(Vector3), typeof(Quaternion), typeof(int), typeof(QueryTriggerInteraction) }, null,
                writer.Sum(writer.Read(typeof(Transform), "position"), room.center), room.extents, Quaternion.identity, 1 << GrabbableLayer, QueryTriggerInteraction.Ignore).result;
            return Resting.Ticks(writer, writer.Add(new FixedUpdate()).trigger, StepsWithin, writer.Either(writer.Read(typeof(Renderer), "isVisible", look), carries));
        }

        static ScriptGraphAsset DeckGraph()
        {
            var writer = Writer("MovingDeck");
            KeepClock(writer);
            var spot = writer.Call(typeof(Vector3), "Lerp", new[] { typeof(Vector3), typeof(Vector3), typeof(float) }, null, writer.Get("from"), writer.Get("to"), writer.Get("share")).result;
            writer.InOrder(Steps(writer, DeckRoom), writer.Set("share", ShareAt(writer, InRound(writer, writer.Get("clock"), writer.Get("leaves")))),
                writer.Call(typeof(Rigidbody), "MovePosition", new[] { typeof(Vector3) }, null, spot));
            return writer.Save();
        }

        static ScriptGraphAsset TableGraph() => TurningGraph("MovingTurntable", TableRoom);

        // One turn each `round` seconds, alike on every copy.
        internal static ScriptGraphAsset TurningGraph(string name, Bounds room, float round = Round)
        {
            var writer = Writer(name);
            KeepClock(writer, round);
            var moment = writer.Maths("Repeat", writer.Plus(SoundGraphs.Now(writer), writer.Get("clock")), round);
            var turned = writer.Call(typeof(Quaternion), "AngleAxis", new[] { typeof(float), typeof(Vector3) }, null, writer.Times(moment, 360f / round), Vector3.up).result;
            writer.InOrder(Steps(writer, room), writer.Call(typeof(Rigidbody), "MoveRotation", new[] { typeof(Quaternion) }, null, turned));
            return writer.Save();
        }

        // Where the tram had this rider a moment ago, seen from the tram.
        static ScriptGraphAsset TrailGraph()
        {
            var writer = Writer("SeenByOthers");
            ValueOutput Along(float late) => ShareAt(writer, writer.Maths("Repeat", writer.Subtract(writer.Plus(SoundGraphs.Now(writer), writer.GetFrom(writer.Get("tram"), "clock")), late), Round));
            var behind = writer.Times(writer.Subtract(Along(TrailSeconds), Along(0f)), TramTravel);
            writer.InOrder(Resting.Frames(writer, RidesWithin),
                writer.Write(typeof(Transform), "localPosition", null, writer.Sum(writer.Get("home"), writer.Scaled(Vector3.forward, behind))));
            return writer.Save();
        }

        // Notes on the game's own variables that this copy's player touched something.
        static ScriptGraphAsset TouchGraph(string name, string tag, System.Func<GraphWriter, Unit[]> notes)
        {
            var writer = Writer(name);
            var entered = writer.Add(new OnTriggerEnter());
            var ours = writer.When(writer.Call(typeof(Component), "CompareTag", new[] { typeof(string) }, entered.collider, tag).result);
            writer.Flow(entered.trigger, ours.enter);
            writer.InOrder(writer.InOrder(ours.ifTrue, notes(writer)), Resting.Wake(writer, writer.Get("course")));
            return writer.Save();
        }

        static SetVariable Note(GraphWriter writer, string name, object value) => writer.Set(name, value, writer.Get("course"));

        static void Game(Transform root, GameObject course, TimedGame.Board board, List<GameObject> decks)
        {
            var deckTouch = TouchGraph("MovingFloorsDeck", BodyTag, writer => new Unit[] { Note(writer, "deck", writer.Get("number")) });
            var stopTouch = TouchGraph("MovingFloorsStop", BodyTag, writer => new Unit[] { Note(writer, "reachedLane", writer.Get("lane")), Note(writer, "reachedStop", writer.Get("number")), Note(writer, "reached", true) });
            var floorTouch = TouchGraph("MovingFloorsFloor", FeetTag, writer => new Unit[] { Note(writer, "floorLane", writer.Get("lane")), Note(writer, "fell", true) });
            var spots = new List<Transform>();
            for (var index = 0; index < Lanes.Length; index++)
            {
                var lane = Lanes[index];
                for (var deck = 0; deck < DecksInLane; deck++) Watch(decks[index * DecksInLane + deck].transform.Find("On deck").gameObject, deckTouch, index, deck + 1);
                var stops = new[] { (Low, StartFrom, StartTo), (Low, FirstStopFrom, FirstStopTo), (High, HighStopFrom, TableAt - TableRadius - 0.3f), (High, TableAt + TableRadius + 0.3f, HighStopTo), (Low, FinishFrom, FinishTo) };
                for (var stop = 0; stop < StopsInLane; stop++)
                {
                    const float inset = 0.3f;
                    var (height, from, to) = stops[stop];
                    var middle = lane.At(0f, (from + to) / 2f);
                    var zone = Zone(root, $"Reached {stop} {lane.Letter}", new Vector3(StopWidth - 0.3f, 1.2f, to - from - 2f * inset), height + 0.65f, middle.z, middle.x);
                    Watch(zone.gameObject, stopTouch, index, stop);
                    spots.Add(ExperimentParts.Child(root, $"Back to {stop} {lane.Letter}", middle + Vector3.up * (height + 0.01f)).transform);
                }
                // Thin, so whoever stands on a low deck stays out of it.
                foreach (var (from, to, wide) in new[] { (StartTo + 0.1f, FirstStopFrom - 0.1f, 2.9f), (FirstStopTo + 0.1f, HighStopFrom, 2.9f), (HighStopFrom + 0.2f, HighStopTo - 0.2f, 6.4f), (HighStopTo, FinishFrom - 0.1f, 2.9f) })
                    Watch(Zone(root, "Floor " + lane.Letter, new Vector3(wide, 0.14f, to - from), 0.07f, (from + to) / 2f, lane.At(0f, 0f).x).gameObject, floorTouch, index, 0);
            }

            var variables = ExperimentParts.Run(course, GameGraph());
            TimedGame.TellBoard(variables, "floors", board);
            board.Time.text = "-";
            board.Best.fontSize = 1f;
            var other = Object.Instantiate(board.Best, board.Best.transform.parent);
            other.name = "Best B";
            foreach (var (text, letter, up) in new[] { (board.Best, "A", 0.065f), (other, "B", -0.065f) })
            {
                text.text = letter + "  -";
                text.rectTransform.sizeDelta = new Vector2(text.rectTransform.sizeDelta.x, 0.13f);
                text.transform.localPosition += Vector3.up * up;
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                variables.Set("text" + letter, text);
                variables.Set("best" + letter, 0f);
                variables.Set("mine" + letter, 0f);
            }
            SoundGraphs.GiveTakes(variables, "chimes", WorldSound.GateChime);
            variables.Set("place", root);
            variables.Set("here", Vector3.zero);
            variables.Set("spots", spots);
            variables.Set("decks", decks);
            foreach (var flag in new[] { "running", "done", "gone", "reached", "fell" }) variables.Set(flag, false);
            foreach (var number in new[] { "lane", "stop", "deck", "rode", "round", "mark", "took", "reachedLane", "reachedStop", "floorLane" }) variables.Set(number, 0f);

            void Watch(GameObject zone, ScriptGraphAsset graph, int lane, int number)
            {
                var values = ExperimentParts.Run(zone, graph);
                values.Set("course", course);
                values.Set("lane", lane + 1f);
                values.Set("number", (float)number);
            }
        }

        static ScriptGraphAsset GameGraph()
        {
            var writer = Writer("MovingFloors");
            Buttons(writer);
            FollowRace(writer);
            foreach (var lane in Lanes) FollowBest(writer, lane.Letter);
            var here = writer.Set("here", writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, writer.Get("place"), CourseGates.Head(writer)).result);
            var rides = writer.Either(writer.IsMore(writer.Get("lane"), 0.5f), writer.Either(writer.Get("reached"), writer.Get("fell")));
            writer.Flow(Resting.Frames(writer, 0f, writer.Either(writer.Get("running"), rides)), here.assign);
            // Three things that can happen in one frame, each on its own way through.
            var steps = writer.Add(new Sequence { outputCount = 4 });
            writer.Flow(here.assigned, steps.enter);
            Arrive(writer, steps.multiOutputs[0]);
            SendBack(writer, steps.multiOutputs[1]);
            ForgetWhoLeft(writer, steps.multiOutputs[2]);
            Tick(writer, steps.multiOutputs[3]);
            return writer.Save();
        }

        static ValueOutput Since(GraphWriter writer) =>
            writer.Subtract(writer.Maths("Repeat", writer.Plus(writer.Subtract(TimedGame.Now(writer), writer.Get("mark")), LongestLead), HourSeconds), LongestLead);

        // The next time the trams leave that gives a player time to walk to one.
        static void Buttons(GraphWriter writer)
        {
            foreach (var button in new[] { "start", "reset" }) ControlParts.SinkWhenPressed(writer, button + "Button", button + "Cap");
            var rounds = writer.Maths("Ceil", writer.Over(writer.Plus(TimedGame.Now(writer), LeastLead - Waits), Round));
            var leaves = writer.Maths("Repeat", writer.Plus(writer.Times(rounds, Round), Waits), HourSeconds);
            var next = writer.Maths("Repeat", writer.Plus(writer.Get("round"), writer.Call(typeof(Random), "Range", new[] { typeof(int), typeof(int) }, null, 1, 90).result), 90f);
            writer.InOrder(TimedGame.Pressed(writer, "startButton"), writer.Set("round", next), TimedGame.Store(writer, "state", TimedGame.State(writer, "R", leaves)));
            writer.InOrder(TimedGame.Pressed(writer, "resetButton"), TimedGame.Store(writer, "state", AtRest), TimedGame.Store(writer, "bestA", NoBest), TimedGame.Store(writer, "bestB", NoBest));
        }

        static void FollowRace(GraphWriter writer)
        {
            var (from, value) = TimedGame.Changed(writer, "state");
            var runs = writer.Call(typeof(string), "StartsWith", new[] { typeof(string) }, value, "R").result;
            var seconds = writer.Times(TimedGame.Number(writer, writer.Call(typeof(string), "Substring", new[] { typeof(int) }, value, StateDigits).result), 0.001f);
            // Whoever is on the way when a race starts has to begin at Start for it.
            var fromStart = writer.Choose(writer.IsMore(writer.Get("stop"), 0.5f), Spoilt, 0f);
            writer.InOrder(from, writer.Set("running", runs), Resting.Wake(writer), writer.Set("mark", seconds), writer.Set("done", false), writer.Set("gone", false), writer.Set("rode", fromStart),
                writer.Set("round", writer.Subtract(TimedGame.Number(writer, TimedGame.Part(writer, value, 1, StateDigits - 1)), (float)TimedGame.RoundBase)),
                writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get("startGlow"), writer.Get("running")),
                TimedGame.Show(writer, "timeText", "-"), TimedGame.Say(writer, writer.Choose(writer.Get("running"), "Get on a tram. They leave at zero", "Press START")));
        }

        static ValueOutput Mine(GraphWriter writer, string letter) =>
            TimedGame.Joined(writer, writer.Reading("", writer.Plus(writer.Times(writer.Get("mine" + letter), 1000f), NoTime), ""), writer.Read(typeof(BSUser), "name", writer.Add(new GetLocalUserInfo()).info));

        // Two may finish at once and the room keeps the last word it hears, so a copy that knows a better time of its own says it again.
        static void FollowBest(GraphWriter writer, string letter)
        {
            var (from, value) = TimedGame.Changed(writer, "best" + letter);
            string best = "best" + letter, mine = "mine" + letter;
            var name = writer.Call(typeof(string), "Substring", new[] { typeof(int) }, value, TimeDigits).result;
            var known = writer.When(writer.IsMore(writer.Get(best), 0.01f));
            writer.Flow(writer.InOrder(from, writer.Set(best, writer.Times(writer.Subtract(TimedGame.Number(writer, TimedGame.Part(writer, value, 0, TimeDigits)), NoTime), 0.001f))), known.enter);
            writer.InOrder(known.ifFalse, writer.Set(mine, 0f), TimedGame.Show(writer, "text" + letter, letter + "  -"));
            var beaten = writer.When(writer.Both(writer.IsMore(writer.Get(mine), 0.01f), writer.IsMore(writer.Get(best), writer.Plus(writer.Get(mine), 0.002f))));
            writer.Flow(writer.InOrder(known.ifTrue, TimedGame.Show(writer, "text" + letter, TimedGame.Joined(writer, TimedGame.Joined(writer, letter + "  ", writer.OneDecimal(writer.Get(best), "  ")), name))), beaten.enter);
            writer.Flow(beaten.ifTrue, TimedGame.Store(writer, best, Mine(writer, letter)).inputTrigger);
        }

        static ValueOutput Whole(GraphWriter writer, ValueOutput number) => writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, number).result;

        static ValueOutput Near(GraphWriter writer, ValueOutput first, object second) => writer.IsMore(0.5f, writer.Maths("Abs", writer.Subtract(first, second)));

        static void Arrive(GraphWriter writer, ControlOutput from)
        {
            var arrived = writer.When(writer.Get("reached"));
            writer.Flow(from, arrived.enter);
            var other = writer.When(writer.Not(Near(writer, writer.Get("lane"), writer.Get("reachedLane"))));
            writer.Flow(writer.InOrder(arrived.ifTrue, writer.Set("reached", false), writer.Set("stop", writer.Get("reachedStop"))), other.enter);
            var atStart = writer.When(writer.IsMore(0.5f, writer.Get("stop")));
            writer.Flow(writer.InOrder(other.ifTrue, writer.Set("lane", writer.Get("reachedLane")), writer.Set("rode", 0f), writer.Set("deck", 0f)), atStart.enter);
            writer.Flow(other.ifFalse, atStart.enter);
            writer.Flow(atStart.ifTrue, writer.Set("rode", 0f).assign);

            var deck = writer.Item(writer.Get("decks"), Whole(writer, writer.Plus(writer.Times(writer.Subtract(writer.Get("lane"), 1f), DecksInLane), writer.Subtract(writer.Get("stop"), 1f))));
            var there = writer.IsMore(AtItsEnd, writer.Maths("Abs", writer.Subtract(writer.GetFrom(deck, "share"), writer.GetFrom(deck, "end"))));
            // The first tram of a race is the one that leaves at zero, or a later one.
            var inTime = writer.Either(writer.Not(writer.Get("running")), writer.Either(writer.IsMore(writer.Get("stop"), 1.5f), writer.IsMore(Since(writer), 0f)));
            var rides = writer.When(writer.Both(writer.Both(Near(writer, writer.Get("stop"), writer.Plus(writer.Get("rode"), 1f)), Near(writer, writer.Get("stop"), writer.Get("deck"))), writer.Both(there, inTime)));
            writer.Flow(atStart.ifFalse, rides.enter);
            var home = writer.When(writer.Both(writer.IsMore(writer.Get("stop"), StopsInLane - 1.5f), writer.Both(writer.Get("running"), writer.Not(writer.Get("done")))));
            writer.Flow(SoundGraphs.Play(writer, writer.InOrder(rides.ifTrue, writer.Set("rode", writer.Get("stop"))), "gameSound", "chimes", WorldSound.GateChime.Volume), home.enter);
            Finish(writer, home.ifTrue);

            var skipped = writer.When(writer.IsMore(writer.Get("stop"), writer.Plus(writer.Get("rode"), 0.5f)));
            writer.Flow(rides.ifFalse, skipped.enter);
            var racing = writer.When(writer.Both(writer.Get("running"), writer.Not(writer.Get("done"))));
            writer.Flow(writer.InOrder(skipped.ifTrue, writer.Set("rode", Spoilt)), racing.enter);
            var early = writer.Both(writer.IsMore(1.5f, writer.Get("stop")), writer.IsMore(0f, Since(writer)));
            writer.Flow(racing.ifTrue, TimedGame.Say(writer, writer.Choose(early, "That tram left before zero. Go back to Start", "A deck was skipped: no time for this run")).assign);
        }

        static void Finish(GraphWriter writer, ControlOutput from)
        {
            var isFirst = writer.When(writer.IsMore(1.5f, writer.Get("lane")));
            writer.Flow(TimedGame.Play(writer, writer.InOrder(from, writer.Set("done", true), writer.Set("took", Since(writer)), TimedGame.Show(writer, "timeText", writer.OneDecimal(writer.Get("took"), "")),
                TimedGame.Say(writer, "You made it across")), WorldSound.GameWin), isFirst.enter);
            foreach (var (letter, way) in new[] { ("A", isFirst.ifTrue), ("B", isFirst.ifFalse) })
            {
                var better = writer.When(writer.Either(writer.IsMore(0.01f, writer.Get("best" + letter)), writer.IsMore(writer.Get("best" + letter), writer.Get("took"))));
                writer.Flow(way, better.enter);
                writer.InOrder(better.ifTrue, writer.Set("mine" + letter, writer.Get("took")), TimedGame.Store(writer, "best" + letter, Mine(writer, letter)));
            }
        }

        static void SendBack(GraphWriter writer, ControlOutput from)
        {
            var fell = writer.When(writer.Get("fell"));
            writer.Flow(from, fell.enter);
            var ours = writer.When(Near(writer, writer.Get("lane"), writer.Get("floorLane")));
            writer.Flow(writer.InOrder(fell.ifTrue, writer.Set("fell", false)), ours.enter);
            var spot = writer.Item(writer.Get("spots"), Whole(writer, writer.Plus(writer.Times(writer.Subtract(writer.Get("lane"), 1f), StopsInLane), writer.Get("stop"))));
            var back = writer.Add(new TeleportTo());
            writer.Feed(writer.Read(typeof(Transform), "position", spot), back.targetPosition);
            writer.Feed(ExperimentParts.FacingEastAreaEntrance, back.targetRotation);
            writer.Feed(true, back.stopVelocity);
            writer.InOrder(ours.ifTrue, writer.Set("deck", 0f), back, TimedGame.Say(writer, "Back to your last stop"));
        }

        // Someone who walks out of the lane is only passing by the next time they cross its floor.
        static void ForgetWhoLeft(GraphWriter writer, ControlOutput from)
        {
            ValueOutput Here(string axis) => writer.Read(typeof(Vector3), axis, writer.Get("here"));
            var middle = writer.Subtract(writer.Times(writer.Get("lane"), 2f * LaneSide), 3f * LaneSide);
            var isHigh = writer.Both(writer.IsMore(Here("z"), HighStopFrom - 0.5f), writer.IsMore(HighStopTo + 0.5f, Here("z")));
            var aside = writer.IsMore(writer.Maths("Abs", writer.Subtract(Here("x"), middle)), writer.Choose(isHigh, 3.7f, 2f));
            var past = writer.Either(writer.IsMore(RampFrom, Here("z")), writer.IsMore(Here("z"), RampTo));
            var left = writer.When(writer.Both(writer.IsMore(writer.Get("lane"), 0.5f), writer.Either(aside, past)));
            writer.Flow(from, left.enter);
            writer.InOrder(left.ifTrue, writer.Set("lane", 0f), writer.Set("stop", 0f), writer.Set("deck", 0f), writer.Set("rode", 0f));
        }

        static void Tick(GraphWriter writer, ControlOutput from)
        {
            var runs = writer.When(writer.Get("running"));
            writer.Flow(from, runs.enter);
            var over = writer.When(writer.IsMore(Since(writer), Limit));
            writer.Flow(runs.ifTrue, over.enter);
            writer.InOrder(over.ifTrue, writer.Set("running", false), TimedGame.Store(writer, "state", AtRest));

            var timing = writer.When(writer.Not(writer.Get("done")));
            writer.Flow(over.ifFalse, timing.enter);
            var leaves = writer.When(writer.Both(writer.Not(writer.Get("gone")), writer.IsMore(Since(writer), 0f)));
            writer.Flow(writer.InOrder(timing.ifTrue, TimedGame.Show(writer, "timeText", writer.OneDecimal(writer.Maths("Abs", Since(writer)), ""))), leaves.enter);
            // Nothing for a player who arrives after it happened.
            var justNow = writer.When(writer.IsMore(2f, Since(writer)));
            var counts = writer.When(writer.IsMore(writer.Get("rode"), Spoilt / 2f));
            writer.Flow(writer.InOrder(leaves.ifTrue, writer.Set("gone", true)), counts.enter);
            writer.Flow(writer.InOrder(counts.ifTrue, TimedGame.Say(writer, "Ride to the far end")), justNow.enter);
            writer.Flow(counts.ifFalse, justNow.enter);
            TimedGame.Play(writer, justNow.ifTrue, WorldSound.GoBeep);
        }
    }
}
