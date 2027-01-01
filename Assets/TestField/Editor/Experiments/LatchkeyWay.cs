using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // The way through an open doorway for the player's own body and what it holds, one graph for both doorways and every way they can lie.
    // The SDK carries whoever's head passes the film. This lets the body reach it, turns a fall's speed to where the exit points, and carries a player too fast for the SDK.
    // `CarryOnTeleport` brings held things across. Nothing here changes gravity. Only an endless fall has a top speed.
    static class LatchkeyWay
    {
        const string One = "One", Two = "Two";
        const string LeftHand = "BSLocalCharacterLeftHand", RightHand = "BSLocalCharacterRightHand";
        static readonly string[] BodyTags = { "BSLocalCharacter", LeftHand, RightHand, "BSLocalCharacterFeet" };
        const int BodyLayer = 23, HandLayer = 24, FloorLayer = 0, Bodies = 5;
        const int Walls = 1 << LatchkeyGraphs.WallLayer, Ground = 1 << FloorLayer | Walls, Panels = 1 << LatchkeyDoorways.BackstopLayer;
        // All of the player's bodies lie this near their head, and their feet are a ball of this radius.
        const float BodyReach = 2f, FeetRadius = 0.24f;
        // Where hands and what they hold go through walls: before and behind the film, and to each side of its middle.
        const float ClearFrom = -1.3f, ClearTo = 1.4f, ClearAside = LatchkeyDoorways.OuterRadius + 0.3f, SettleSeconds = 0.1f;
        // The feet's middle has to be this near a hole's own for the floor to give way: no nearer the shaft than the feet are wide. Whoever stands on a closed hole has stepped off it at the next figure, and whoever is in one is held by the shaft.
        const float GivesWayWithin = LatchkeyDoorways.ShaftInside - 0.2f, SteppedOff = 1.25f, InShaft = 1.6f, AtDoorway = 3f;
        // The floor gives way before the feet are there, or a fast fall would strike it between two physics steps.
        const float LooksAhead = 4f, FeetSunk = 0.05f, FromCeiling = 1.9f;
        // The SDK carries the head as it passes the film, with the torso this far through; past that, and what a frame or two adds to it, the SDK has missed.
        const float TorsoAtTrip = 0.8f, SpeedLag = 0.03f, LagAtMost = 1.2f, IntoFilm = 1f;
        const float LandsWithin = 1.6f, LandsWithinPerSpeed = 0.05f;
        // Rising out of a floor slower than this wouldn't lift the feet clear of it.
        const float ClearsFloor = 6.5f;
        const float InFrontOfWall = 0.5f, FlungFrom = 5f, FlungUp = 0.3f, UnderCeiling = 1.8f, FastestIntoFall = 22f, OverFloor = 0.05f, TurnsFrom = 1f, CarryGivesUp = 0.5f;

        internal static void Declare(VariableDeclarations variables)
        {
            foreach (var list in new[] { "bodies", "kept", "passing" }) variables.Set(list, new AotList());
            foreach (var thing in new[] { "torso", "feet", "entrance", "exit" }) variables.Set(thing, null);
            foreach (var flag in new[] { "at", "under", "carries", "lost" }) variables.Set(flag, false);
            foreach (var name in new[] { "hole", "nextHole", "stands", "to" }) variables.Set(name, "");
            foreach (var place in new[] { "mouth", "was", "speed", "wants", "change", "heading" }) variables.Set(place, Vector3.zero);
            foreach (var number in new[] { "settlesAt", "carriedAt" }) variables.Set(number, 0f);
            variables.Set("mask", 0);
            variables.Set("exitKind", LatchkeyGraphs.OnWall);
        }

        public static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/LatchkeyWay.asset");
            var head = writer.Add(new GetLocalUserState()).userPosition;
            var nearest = writer.Maths("Min", Away(writer, head, One), Away(writer, head, Two));
            var isBusy = writer.Either(writer.IsMore(LatchkeyGraphs.Count(writer, "passing"), 0f), IsInHole(writer));
            var step = Resting.Ticks(writer, writer.Add(new FixedUpdate()).trigger, 0f, writer.Either(writer.Both(IsLinked(writer), writer.IsMore(LatchkeyGraphs.RunsWithin, nearest)), isBusy));
            var isAt = writer.Both(IsLinked(writer), writer.Either(IsNear(writer, head, One), IsNear(writer, head, Two)));
            var starts = writer.When(writer.Both(isAt, writer.Not(writer.Get("at"))));
            writer.Flow(step, starts.enter);
            var due = writer.When(writer.Either(isAt, isBusy));
            writer.Flow(writer.InOrder(starts.ifTrue, LatchkeyGraphs.Clear(writer, "bodies")), due.enter);
            writer.Flow(starts.ifFalse, due.enter);
            writer.InOrder(due.ifFalse, writer.Set("at", false));
            var found = FindBodies(writer, writer.InOrder(due.ifTrue, writer.Set("at", isAt)), head);

            var arrives = writer.Add(new Sequence { outputCount = 1 });
            Arrive(writer, arrives.multiOutputs[0]);
            HearTrips(writer, arrives.enter);
            var isWhole = writer.When(writer.Both(writer.IsMore(LatchkeyGraphs.Count(writer, "bodies"), Bodies - 0.5f), writer.Not(writer.Get("carries"))));
            writer.Flow(found, isWhole.enter);
            LetPass(writer, Resting.Joined(writer, Fall(writer, isWhole.ifTrue, arrives.enter), GiveUp(writer, isWhole.ifFalse)), head);
            return writer.Save();
        }

        static ValueOutput IsLinked(GraphWriter writer) => writer.Get("linked", writer.Get("pair"));

        static ValueOutput IsOpen(GraphWriter writer) => writer.Both(IsLinked(writer), writer.Get("takes", writer.Get("pair")));

        static ValueOutput Lies(GraphWriter writer, string name, string kind) => writer.IsSame(writer.Get(LatchkeyGraphs.Kind + name, writer.Get("pair")), kind);

        static ValueOutput IsInHole(GraphWriter writer) => writer.Not(writer.IsSame(writer.Get("hole"), ""));

        static ValueOutput Away(GraphWriter writer, ValueOutput spot, string name) => LatchkeyGraphs.Off(writer, spot, LatchkeyGraphs.Place(writer, name));

        // A flat doorway is reached from far off, falling.
        static ValueOutput IsNear(GraphWriter writer, ValueOutput head, string name) =>
            writer.IsMore(writer.Choose(Lies(writer, name, LatchkeyGraphs.OnWall), AtDoorway, LatchkeyGraphs.RunsWithin), Away(writer, head, name));

        static ValueOutput Middle(GraphWriter writer, string name) => LatchkeyGraphs.MiddleOf(writer, writer.Get("doorway" + name));

        static ValueOutput Local(GraphWriter writer, ValueOutput doorway, ValueOutput spot) => writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, doorway, spot).result;

        static ValueOutput Spot(GraphWriter writer, string body) => writer.Read(typeof(Rigidbody), "position", writer.Get(body));

        static ValueOutput Speed(GraphWriter writer, ValueOutput body) => writer.Read(typeof(Rigidbody), "linearVelocity", body);

        static ValueOutput Depth(GraphWriter writer, string name, string body) => writer.Read(typeof(Vector3), "z", Local(writer, writer.Get("doorway" + name), Spot(writer, body)));

        // How far a body is from the line through the middle of an opening.
        static ValueOutput Aside(GraphWriter writer, string name, string body)
        {
            var off = writer.Less(Local(writer, writer.Get("doorway" + name), Spot(writer, body)), Vector3.up * LatchkeyDoorways.Middle);
            return writer.Length(writer.Call(typeof(Vector3), "Scale", new[] { typeof(Vector3), typeof(Vector3) }, null, off, new Vector3(1f, 1f, 0f)).result);
        }

        static ControlOutput FindBodies(GraphWriter writer, ControlOutput from, ValueOutput head)
        {
            var isMissing = writer.When(writer.IsMore(Bodies - 0.5f, LatchkeyGraphs.Count(writer, "bodies")));
            writer.Flow(from, isMissing.enter);
            var search = writer.Call(typeof(Physics), "OverlapSphere", new[] { typeof(Vector3), typeof(float), typeof(int) }, null, head, BodyReach, 1 << BodyLayer | 1 << HandLayer);
            var each = writer.Add(new ForEach());
            writer.Feed(search.result, each.collection);
            writer.Flow(writer.InOrder(isMissing.ifTrue, writer.Set("torso", writer.Add(new Null()).@null), writer.Set("feet", writer.Add(new Null()).@null), LatchkeyGraphs.Clear(writer, "bodies"), search), each.enter);
            ValueOutput Is(string tag) => writer.Call(typeof(Component), "CompareTag", new[] { typeof(string) }, each.currentItem, tag).result;
            var isOwn = Is(BodyTags[0]);
            for (var index = 1; index < BodyTags.Length; index++) isOwn = writer.Either(isOwn, Is(BodyTags[index]));
            var body = writer.Read(typeof(Collider), "attachedRigidbody", each.currentItem);
            var isBody = writer.Add(new NullCheck());
            writer.Feed(body, isBody.input);
            var ours = writer.When(isOwn);
            writer.Flow(each.body, ours.enter);
            writer.Flow(ours.ifTrue, isBody.enter);
            var isNew = writer.When(writer.Not(LatchkeyGraphs.Has(writer, "bodies", body)));
            writer.Flow(isBody.ifNotNull, isNew.enter);
            var isTorso = writer.When(Is(BodyTags[0]));
            writer.Flow(writer.InOrder(isNew.ifTrue, LatchkeyGraphs.Remember(writer, "bodies", body)), isTorso.enter);
            writer.InOrder(isTorso.ifTrue, writer.Set("torso", body));
            var isFoot = writer.When(Is(BodyTags[3]));
            writer.Flow(isTorso.ifFalse, isFoot.enter);
            // Two bodies share the feet's tag, and the ball the player rolls on is the lower one.
            var isFirst = writer.Add(new NullCheck());
            writer.Feed(writer.Get("feet"), isFirst.input);
            writer.Flow(isFoot.ifTrue, isFirst.enter);
            var takes = writer.Set("feet", body);
            writer.Flow(isFirst.ifNull, takes.assign);
            var isLower = writer.When(writer.IsMore(Height(writer, Spot(writer, "feet")), Height(writer, writer.Read(typeof(Rigidbody), "position", body))));
            writer.Flow(isFirst.ifNotNull, isLower.enter);
            writer.Flow(isLower.ifTrue, takes.assign);
            return Resting.Joined(writer, each.exit, isMissing.ifFalse);
        }

        static ValueOutput Height(GraphWriter writer, ValueOutput spot) => writer.Read(typeof(Vector3), "y", spot);

        // Which hole in a floor the player is over or in, if any, and what has to be done about it before this physics step.
        static ControlOutput Fall(GraphWriter writer, ControlOutput from, ControlInput arrives)
        {
            var stays = writer.Choose(writer.IsSame(writer.Get("stands"), One), IsOn(One), IsOn(Two));
            var hole = writer.Choose(IsIn(One), One, writer.Choose(IsIn(Two), Two, ""));
            var closes = writer.When(writer.Both(writer.Both(IsInHole(writer), writer.IsSame(writer.Get("nextHole"), "")),
                writer.Both(writer.IsMore(Height(writer, writer.Get("mouth")), Height(writer, Spot(writer, "feet"))), writer.IsMore(InShaft, FlatAway(writer, writer.Get("mouth"), Spot(writer, "feet"))))));
            var step = writer.InOrder(from, writer.Set("stands", writer.Choose(writer.Both(writer.Not(writer.IsSame(writer.Get("stands"), "")), stays), writer.Get("stands"), "")),
                writer.Set("under", writer.Either(IsUnder(One), IsUnder(Two))), writer.Set("nextHole", hole));
            writer.Flow(step, closes.enter);
            // The doorway went while they were in it: up onto the floor that is whole again.
            var up = Carry(writer, writer.InOrder(closes.ifTrue, writer.Set("nextHole", ""), writer.Set("wants", Vector3.zero), writer.Set("heading", Heading(writer))),
                writer.Sum(writer.Get("mouth"), Vector3.up * OverFloor), true);

            var isIn = writer.When(IsInHole(writer));
            writer.Flow(writer.InOrder(closes.ifFalse, writer.Set("hole", writer.Get("nextHole"))), isIn.enter);
            var inOne = writer.IsSame(writer.Get("hole"), One);
            ValueOutput Of(string part) => writer.Choose(inOne, writer.Get(part + One), writer.Get(part + Two));
            var mouth = writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, Of("doorway"), new Vector3(0f, LatchkeyDoorways.Middle, LatchkeyGraphs.FloorFilm)).result;
            var down = writer.Maths("Max", 0f, writer.Times(Height(writer, Speed(writer, writer.Get("torso"))), -1f));
            var isLost = writer.When(writer.Both(writer.IsMore(down, IntoFilm),
                writer.IsMore(writer.Choose(inOne, Depth(writer, One, "torso"), Depth(writer, Two, "torso")), writer.Plus(TorsoAtTrip, writer.Maths("Min", LagAtMost, writer.Times(down, SpeedLag))))));
            writer.Flow(writer.InOrder(isIn.ifTrue, writer.Set("mouth", mouth)), isLost.enter);
            writer.Flow(writer.InOrder(Note(writer, isLost.ifTrue), writer.Set("lost", true), writer.Set("to", writer.Choose(inOne, Two, One)), writer.Set("entrance", Of("doorway")),
                writer.Set("exit", writer.Choose(inOne, writer.Get("doorway" + Two), writer.Get("doorway" + One))),
                writer.Set("exitKind", writer.Choose(inOne, writer.Get(LatchkeyGraphs.Kind + Two, writer.Get("pair")), writer.Get(LatchkeyGraphs.Kind + One, writer.Get("pair")))),
                writer.Set("heading", Heading(writer))), arrives);
            return Resting.Joined(writer, Note(writer, Resting.Joined(writer, isIn.ifFalse, isLost.ifFalse)), up);

            ValueOutput IsOn(string name) => writer.Both(IsOpen(writer), writer.IsMore(SteppedOff, Aside(writer, name, "feet")));

            ValueOutput IsIn(string name)
            {
                var sunk = writer.Plus(Depth(writer, name, "feet"), FeetRadius - LatchkeyGraphs.FloorFilm);
                var isBelow = writer.IsMore(sunk, FeetSunk);
                var aside = Aside(writer, name, "feet");
                var comes = writer.Both(writer.Not(isBelow), writer.Both(writer.IsMore(GivesWayWithin, aside), writer.IsMore(sunk, -LooksAhead)));
                var isStill = writer.Both(writer.IsSame(writer.Get("hole"), name), writer.Both(isBelow, writer.IsMore(InShaft, aside)));
                return writer.Both(writer.Both(IsOpen(writer), Lies(writer, name, LatchkeyGraphs.OnFloor)), writer.Both(writer.Not(writer.IsSame(writer.Get("stands"), name)), writer.Either(comes, isStill)));
            }

            ValueOutput IsUnder(string name) => writer.Both(writer.Both(IsOpen(writer), Lies(writer, name, LatchkeyGraphs.OnCeiling)),
                writer.Both(writer.IsMore(SteppedOff, Aside(writer, name, "torso")), writer.IsMore(Depth(writer, name, "torso"), -FromCeiling)));
        }

        // Where the player is and how fast, for a trip that comes before the next step.
        static ControlOutput Note(GraphWriter writer, ControlOutput from) =>
            writer.InOrder(from, writer.Set("was", Spot(writer, "torso")), writer.Set("speed", Speed(writer, writer.Get("torso"))));

        static ControlOutput GiveUp(GraphWriter writer, ControlOutput from)
        {
            var isLate = writer.When(writer.Both(writer.Get("carries"), writer.IsMore(LatchkeyGraphs.Now(writer), writer.Plus(writer.Get("carriedAt"), CarryGivesUp))));
            writer.Flow(from, isLate.enter);
            return Resting.Joined(writer, isLate.ifFalse, writer.InOrder(isLate.ifTrue, writer.Set("carries", false), writer.Set("hole", "")));
        }

        static ValueOutput FlatAway(GraphWriter writer, ValueOutput from, ValueOutput to) =>
            writer.Length(writer.Call(typeof(Vector3), "Scale", new[] { typeof(Vector3), typeof(Vector3) }, null, writer.Less(to, from), new Vector3(1f, 0f, 1f)).result);

        static ValueOutput Heading(GraphWriter writer)
        {
            var turn = writer.Read(typeof(Quaternion), "eulerAngles", writer.Add(new GetLocalUserState()).userRotation);
            return writer.Scaled(Vector3.up, writer.Read(typeof(Vector3), "y", turn));
        }

        // Every teleport comes by here: our own, the SDK's trips through a doorway, and all others.
        static void HearTrips(GraphWriter writer, ControlInput arrives)
        {
            var moved = writer.Add(new OnPlayerTeleported());
            var isOurs = writer.When(writer.Get("carries"));
            writer.Flow(moved.trigger, isOurs.enter);
            Settle(writer, writer.InOrder(isOurs.ifTrue, writer.Set("carries", false)));

            var isKnown = writer.Add(new NullCheck());
            writer.Feed(writer.Get("torso"), isKnown.input);
            writer.Flow(isOurs.ifFalse, isKnown.enter);
            var first = writer.When(IsTrip(One, Two));
            writer.Flow(isKnown.ifNotNull, first.enter);
            Note(One, Two, first.ifTrue);
            var second = writer.When(IsTrip(Two, One));
            writer.Flow(first.ifFalse, second.enter);
            Note(Two, One, second.ifTrue);
            writer.InOrder(second.ifFalse, writer.Set("hole", ""), writer.Set("stands", ""));

            void Note(string from, string to, ControlOutput trip)
            {
                var isFlat = writer.When(writer.Not(writer.Both(Lies(writer, from, LatchkeyGraphs.OnWall), Lies(writer, to, LatchkeyGraphs.OnWall))));
                writer.Flow(writer.InOrder(trip, writer.Set("settlesAt", writer.Plus(LatchkeyGraphs.Now(writer), SettleSeconds)), Resting.Wake(writer)), isFlat.enter);
                writer.Flow(writer.InOrder(isFlat.ifTrue, writer.Set("lost", false), writer.Set("to", to), writer.Set("entrance", writer.Get("doorway" + from)), writer.Set("exit", writer.Get("doorway" + to)),
                    writer.Set("exitKind", writer.Get(LatchkeyGraphs.Kind + to, writer.Get("pair"))), writer.Set("heading", moved.rotation)), arrives);
            }

            ValueOutput IsTrip(string from, string to)
            {
                var reach = writer.Plus(LandsWithin, writer.Times(writer.Length(writer.Get("speed")), LandsWithinPerSpeed));
                var landed = LatchkeyGraphs.Off(writer, Spot(writer, "torso"), Middle(writer, to));
                var isThere = writer.Both(writer.IsMore(reach, landed), writer.IsMore(LatchkeyGraphs.Off(writer, Spot(writer, "torso"), Middle(writer, from)), landed));
                return writer.Both(writer.Both(IsOpen(writer), writer.Not(moved.isSpawn)), writer.Both(isThere, writer.IsMore(reach, LatchkeyGraphs.Off(writer, writer.Get("was"), Middle(writer, from)))));
            }
        }

        // From `entrance` to `exit`, by the SDK or, where it missed, by ourselves. The speed is what it was, turned as the view through the doorway is.
        static void Arrive(GraphWriter writer, ControlOutput from)
        {
            ValueOutput Turned(string way, string back, ValueOutput vector)
            {
                var local = writer.Call(typeof(Transform), way, new[] { typeof(Vector3) }, writer.Get("entrance"), vector).result;
                return writer.Call(typeof(Transform), back, new[] { typeof(Vector3) }, writer.Get("exit"), writer.Call(typeof(Vector3), "Scale", new[] { typeof(Vector3), typeof(Vector3) }, null, local, new Vector3(-1f, 1f, -1f)).result).result;
            }

            var isWall = writer.When(writer.IsSame(writer.Get("exitKind"), LatchkeyGraphs.OnWall));
            var turned = Turned("InverseTransformDirection", "TransformDirection", writer.Get("speed"));
            // A fall from floor to ceiling gains speed each time round, until no frame rate keeps up with it. Anywhere else the player keeps all of their speed.
            var limited = writer.Call(typeof(Vector3), "ClampMagnitude", new[] { typeof(Vector3), typeof(float) }, null, turned, FastestIntoFall).result;
            var isEndless = writer.Both(writer.IsSame(writer.Get("exitKind"), LatchkeyGraphs.OnCeiling), writer.IsMore(-0.5f, Height(writer, writer.Read(typeof(Transform), "forward", writer.Get("entrance")))));
            writer.Flow(writer.InOrder(from, writer.Set("nextHole", ""), writer.Set("wants", writer.Choose(isEndless, limited, turned))), isWall.enter);
            // Out of the middle of the opening the feet would hang in the floor. A flung player starts clear of it, as feet that scrape along it take a third of the speed.
            var isFlung = writer.IsMore(writer.Length(writer.Get("wants")), FlungFrom);
            Carry(writer, isWall.ifTrue, writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, writer.Get("exit"),
                writer.Choose(isFlung, new Vector3(0f, FlungUp, -InFrontOfWall), new Vector3(0f, 0f, -InFrontOfWall))).result, false);

            var isFloor = writer.IsSame(writer.Get("exitKind"), LatchkeyGraphs.OnFloor);
            var isSlow = writer.When(writer.Both(isFloor, writer.IsMore(ClearsFloor, Height(writer, writer.Get("wants")))));
            writer.Flow(isWall.ifFalse, isSlow.enter);
            var onFloor = writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, writer.Get("exit"), new Vector3(0f, LatchkeyDoorways.Middle, LatchkeyGraphs.FloorFilm - OverFloor)).result;
            Carry(writer, writer.InOrder(isSlow.ifTrue, writer.Set("wants", Vector3.zero), writer.Set("stands", writer.Get("to"))), onFloor, true);

            // The SDK sets a player who walked into a wall down with their feet in the ceiling's film.
            var isFromWall = writer.IsMore(Height(writer, writer.Read(typeof(Transform), "up", writer.Get("entrance"))), 0.5f);
            var hangs = writer.When(writer.Both(isFromWall, writer.Not(isFloor)));
            writer.Flow(writer.InOrder(isSlow.ifFalse, writer.Set("nextHole", writer.Choose(isFloor, writer.Get("to"), ""))), hangs.enter);
            Carry(writer, hangs.ifTrue, writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, writer.Get("exit"), new Vector3(0f, LatchkeyDoorways.Middle, -UnderCeiling)).result, false);

            var isLost = writer.When(writer.Get("lost"));
            writer.Flow(hangs.ifFalse, isLost.enter);
            var feet = writer.Less(writer.Less(Spot(writer, "feet"), Spot(writer, "torso")), Vector3.up * FeetRadius);
            Carry(writer, isLost.ifTrue, writer.Sum(Turned("InverseTransformPoint", "TransformPoint", Spot(writer, "torso")), feet), false);
            Settle(writer, isLost.ifFalse);
        }

        // The SDK's own teleport. It comes up to a frame later, in which a fast player would fall metres, past the app's own limit under the world: they wait for it, and `Settle` gives the speed back.
        static ControlOutput Carry(GraphWriter writer, ControlOutput from, ValueOutput place, bool stops)
        {
            var teleport = writer.Add(new TeleportTo());
            writer.Feed(place, teleport.targetPosition);
            writer.Feed(writer.Get("heading"), teleport.targetRotationVector);
            writer.Feed(stops, teleport.stopVelocity);
            var waits = GiveSpeed(writer, writer.InOrder(from, writer.Set("carries", true), writer.Set("carriedAt", LatchkeyGraphs.Now(writer)), writer.Set("hole", One)), _ => (object)Vector3.zero, Vector3.zero);
            return writer.InOrder(waits, teleport);
        }

        // To all of the player's bodies and to what the hands hold, which would drag on them.
        static ControlOutput GiveSpeed(GraphWriter writer, ControlOutput from, System.Func<ValueOutput, object> ofBody, object ofHeld)
        {
            var (each, body, all) = LatchkeyGraphs.Each(writer, from, "bodies");
            var isHand = writer.When(IsHand(writer, body));
            writer.Flow(writer.InOrder(each, writer.Write(typeof(Rigidbody), "linearVelocity", body, ofBody(body))), isHand.enter);
            var (looks, holds, held) = LatchkeyGraphs.Held(writer, body);
            writer.Flow(isHand.ifTrue, looks);
            writer.InOrder(holds, writer.Write(typeof(Rigidbody), "linearVelocity", held, ofHeld));
            return all;
        }

        static void Settle(GraphWriter writer, ControlOutput from)
        {
            var turns = writer.When(writer.IsMore(writer.Length(writer.Get("change")), TurnsFrom));
            writer.Flow(writer.InOrder(from, writer.Set("hole", writer.Get("nextHole")), writer.Set("settlesAt", writer.Plus(LatchkeyGraphs.Now(writer), SettleSeconds)),
                writer.Set("change", writer.Less(writer.Get("wants"), Speed(writer, writer.Get("torso")))), Resting.Wake(writer)), turns.enter);
            GiveSpeed(writer, turns.ifTrue, body => writer.Sum(Speed(writer, body), writer.Get("change")), writer.Get("wants"));
        }

        // Only a hand's collider is on the hands' layer, but its body has the tag too.
        static ValueOutput IsHand(GraphWriter writer, ValueOutput body)
        {
            ValueOutput Is(string tag) => writer.Call(typeof(Component), "CompareTag", new[] { typeof(string) }, body, tag).result;
            return writer.Either(Is(LeftHand), Is(RightHand));
        }

        // Which layers each of the player's bodies, and what the hands hold, leaves out of this step. Written only as it changes: each writing makes the physics look for the body's contacts afresh.
        static void LetPass(GraphWriter writer, ControlOutput from, ValueOutput head)
        {
            var falls = IsInHole(writer);
            var under = writer.Get("under");
            var (each, body, all) = LatchkeyGraphs.Each(writer, writer.InOrder(from, LatchkeyGraphs.Clear(writer, "kept")), "bodies");
            var isHand = writer.When(IsHand(writer, body));
            writer.Flow(each, isHand.enter);
            // Out of a ceiling the head comes to rest above the SDK's panel and would hang on it, and a held thing in the roof. In a hole the shaft, on the panel's layer, has to hold the body.
            Pass(writer, isHand.ifFalse, body, writer.Choose(falls, Ground, writer.Choose(under, Ground | Panels, 0)));
            var (looks, holds, held) = LatchkeyGraphs.Held(writer, body);
            writer.Flow(Pass(writer, isHand.ifTrue, body, Hands(body)), looks);
            Pass(writer, holds, held, Hands(held));

            var (ending, ended, allEnded) = LatchkeyGraphs.Each(writer, all, "passing");
            var isOver = writer.When(writer.Not(LatchkeyGraphs.Has(writer, "kept", ended)));
            writer.Flow(ending, isOver.enter);
            Exclude(writer, isOver.ifTrue, ended, 0);
            var (keeping, kept, _) = LatchkeyGraphs.Each(writer, writer.InOrder(allEnded, LatchkeyGraphs.Clear(writer, "passing")), "kept");
            writer.InOrder(keeping, LatchkeyGraphs.Remember(writer, "passing", kept));

            ValueOutput Hands(ValueOutput thing) => writer.Choose(writer.Either(falls, under), Ground | Panels, writer.Choose(MayPass(writer, head, thing), Walls | Panels, 0));
        }

        static ControlOutput Pass(GraphWriter writer, ControlOutput from, ValueOutput body, ValueOutput layers)
        {
            var passes = writer.When(writer.Not(writer.IsSame(writer.Get("mask"), 0)));
            writer.Flow(writer.InOrder(from, writer.Set("mask", layers)), passes.enter);
            var changes = writer.When(writer.Not(writer.IsSame(writer.Get("mask"), Excluded(writer, body))));
            writer.Flow(Resting.Joined(writer, writer.InOrder(passes.ifTrue, LatchkeyGraphs.Remember(writer, "kept", body)), passes.ifFalse), changes.enter);
            return Resting.Joined(writer, changes.ifFalse, Exclude(writer, changes.ifTrue, body, writer.Get("mask")));
        }

        internal static ValueOutput Excluded(GraphWriter writer, ValueOutput body) => writer.Read(typeof(LayerMask), "value", writer.Read(typeof(Rigidbody), "excludeLayers", body));

        internal static ControlOutput Exclude(GraphWriter writer, ControlOutput from, ValueOutput body, object layers)
        {
            var mask = writer.Call(typeof(LayerMask), "op_Implicit", new[] { typeof(int) }, null, layers);
            return writer.InOrder(from, mask, writer.Write(typeof(Rigidbody), "excludeLayers", body, mask.result));
        }

        // At a doorway in a wall, hands and what they hold trail the head into the wall behind the exit.
        static ValueOutput MayPass(GraphWriter writer, ValueOutput head, ValueOutput body)
        {
            return writer.Either(writer.IsMore(writer.Get("settlesAt"), LatchkeyGraphs.Now(writer)), writer.Both(IsOpen(writer), writer.Either(IsAt(One), IsAt(Two))));

            // The head is on the doorway's side of the wall, and the body in its way.
            ValueOutput IsAt(string name)
            {
                var spot = Local(writer, writer.Get("doorway" + name), writer.Read(typeof(Rigidbody), "worldCenterOfMass", body));
                var isAcross = writer.IsMore(ClearAside, writer.Maths("Abs", writer.Read(typeof(Vector3), "x", spot)));
                var depth = writer.Read(typeof(Vector3), "z", spot);
                var isBefore = writer.IsMore(LatchkeyDoorways.FilmFromWall, writer.Read(typeof(Vector3), "z", Local(writer, writer.Get("doorway" + name), head)));
                return writer.Both(writer.Both(Lies(writer, name, LatchkeyGraphs.OnWall), isBefore), writer.Both(isAcross, writer.Both(writer.IsMore(depth, ClearFrom), writer.IsMore(ClearTo, depth))));
            }
        }
    }
}
