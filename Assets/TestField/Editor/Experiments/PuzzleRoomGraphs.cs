using System;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // Every copy weighs the plate itself, as the cube is shared. A player's body can't be counted on in another copy, so each copy tells the room
    // when its own player stands on the plate or in the doorway: the shared clock, told again every few seconds, and 0 on leaving.
    static class PuzzleRoomGraphs
    {
        internal const string Shut = "SHUT\n<size=62%>Put weight on the plate</size>";
        const string Open = "OPEN\n<size=62%>While the plate is held</size>";
        const string PlateKey = "try.puzzle.plate", WayKey = "try.puzzle.way", ResetKey = "try.puzzle.reset", Nobody = "0";
        const float NearMetres = 30f, SecondsBetweenMeasures = 0.1f;
        const float HeavyEnough = 7.5f, PlateReach = 0.75f, CubeReach = 1f;
        const float TellEvery = 2f, TellAgainAfter = 0.3f, StaleAfter = 5f, HourSeconds = 3600f, ClockSlack = 5f;
        const float DoorSeconds = 1.4f, HomingSeconds = 8f, Astray = 0.25f, Moved = 0.05f, FallenBelow = -8f;
        const float WayHalfWide = 1.75f, WayHalfDeep = 0.9f, WayHalfHigh = 1.8f, LampReach = 1.6f, StartAgainBefore = 5f;
        const int Grabbable = 1 << AltspaceVRKit.SceneColliders.ColliderRoles.GrabbableLayer;
        static readonly Vector3 OverPlate = new Vector3(0f, 0.25f, 0f), PlateHalf = new Vector3(0.52f, 0.22f, 0.52f), WayHalf = new Vector3(1.45f, 1.45f, 0.4f);

        internal static ScriptGraphAsset Write()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/PuzzleRoom.asset");
            Buttons(writer);
            Hear(writer, PlateKey, "plateAt");
            Hear(writer, WayKey, "wayAt");

            var moves = writer.Not(writer.IsSame(writer.Get("opened"), writer.Choose(writer.Get("open"), 1f, 0f)));
            var now = SoundGraphs.Now(writer);
            var frame = Resting.Frames(writer, NearMetres, writer.Either(moves, writer.IsMore(writer.Get("homingUntil"), now)));
            var due = writer.When(writer.IsMore(now, writer.Get("measureDue")));
            writer.Flow(frame, due.enter);
            var step = writer.InOrder(due.ifTrue, writer.Set("measureDue", writer.Plus(now, SecondsBetweenMeasures)), writer.Set("head", CourseGates.Head(writer)));
            step = Weigh(writer, step, "weighed", "plate", OverPlate, PlateHalf, HeavyEnough);
            step = Weigh(writer, step, "blocked", "way", Vector3.zero, WayHalf, 0f);
            step = Tell(writer, step, PlateKey, "plate", "onPlate", OnPlate(writer));
            step = Tell(writer, step, WayKey, "way", "inWay", InWay(writer));
            step = Settle(writer, step);
            step = CubeLight(writer, step);
            step = BringHome(writer, step);
            step = Reach(writer, step);
            MoveDoor(writer, Resting.Joined(writer, step, due.ifFalse));
            return writer.Save();
        }

        static void Buttons(GraphWriter writer)
        {
            foreach (var button in new[] { "reset", "outOne", "outTwo", "outThree" }) ControlParts.SinkWhenPressed(writer, button + "Button", button + "Cap");
            // A cube that goes home or changes owner in a hand drags its holder along. So every copy hears RESET and lets go, however far off its player
            // is, and the one that has the cube puts it back.
            Hear(writer, ResetKey, "resetAt", at =>
            {
                var isNow = writer.When(IsFresh(writer, "resetAt"));
                writer.Flow(at, isNow.enter);
                writer.InOrder(isNow.ifTrue, LetGo(writer), CallHome(writer));
            });
            writer.InOrder(TimedGame.Pressed(writer, "resetButton"), TimedGame.StoreAt(writer, Words(writer, ResetKey), TimedGame.Milliseconds(writer, "", TimedGame.Now(writer))), TimedGame.StoreAt(writer, Words(writer, LatchkeyGraphs.Keys + "one"), LatchkeyGraphs.Nowhere),
                TimedGame.StoreAt(writer, Words(writer, LatchkeyGraphs.Keys + "two"), LatchkeyGraphs.Nowhere), TimedGame.StoreAt(writer, Words(writer, LatchkeyGraphs.Keys + "next"), LatchkeyGraphs.First),
                LetGo(writer), CallHome(writer));

            foreach (var button in new[] { "outOne", "outTwo", "outThree" })
            {
                var back = writer.Add(new TeleportTo());
                writer.Feed(writer.Read(typeof(Transform), "position", writer.Get("entry")), back.targetPosition);
                writer.Feed(FacilityLayout.Find(PuzzleRoomShell.Number).Turn.eulerAngles.y, back.targetRotation);
                writer.Feed(true, back.stopVelocity);
                writer.InOrder(TimedGame.Pressed(writer, button + "Button"), back);
            }
        }

        static Unit CallHome(GraphWriter writer) => writer.Set("homingUntil", Homecoming.Until(writer, HomingSeconds));

        static ReleaseGrab LetGo(GraphWriter writer) => Homecoming.LetGo(writer, writer.Get("cube"));

        static ValueOutput Words(GraphWriter writer, string words) => writer.Add(new Literal(typeof(string), words)).output;

        static void Hear(GraphWriter writer, string key, string at, Action<ControlOutput> then = null)
        {
            var (from, value) = TimedGame.ChangedAt(writer, Words(writer, key));
            var heard = writer.InOrder(from, writer.Set(at, writer.Times(TimedGame.Number(writer, value), 0.001f)));
            then?.Invoke(heard);
        }

        static ValueOutput PlaceOf(GraphWriter writer, string transform) => writer.Read(typeof(Transform), "position", writer.Get(transform));

        // Whether anything players can carry, of at least this weight, touches a box round a place.
        static ControlOutput Weigh(GraphWriter writer, ControlOutput from, string found, string place, Vector3 middle, Vector3 half, float kilograms)
        {
            var search = writer.Call(typeof(Physics), "OverlapBox", new[] { typeof(Vector3), typeof(Vector3), typeof(Quaternion), typeof(int), typeof(QueryTriggerInteraction) },
                null, writer.Sum(PlaceOf(writer, place), middle), half, Quaternion.identity, Grabbable, QueryTriggerInteraction.Ignore);
            var each = writer.Add(new ForEach());
            writer.Feed(search.result, each.collection);
            writer.Flow(writer.InOrder(from, writer.Set(found, false), search), each.enter);
            var body = writer.Read(typeof(Collider), "attachedRigidbody", each.currentItem);
            var loose = writer.Add(new NullCheck());
            writer.Feed(body, loose.input);
            writer.Flow(each.body, loose.enter);
            var heavy = writer.When(writer.IsMore(writer.Read(typeof(Rigidbody), "mass", body), kilograms));
            writer.Flow(loose.ifNotNull, heavy.enter);
            writer.InOrder(heavy.ifTrue, writer.Set(found, true));
            return each.exit;
        }

        static ValueOutput Seen(GraphWriter writer, string transform, string axis) =>
            writer.Read(typeof(Vector3), axis, writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, writer.Get(transform), writer.Get("head")).result);

        static ValueOutput Within(GraphWriter writer, ValueOutput value, float reach) => writer.IsMore(reach, writer.Maths("Abs", value));

        static ValueOutput Beside(GraphWriter writer, string transform, float reach) =>
            writer.IsMore(reach, writer.Length(SoundGraphs.Flat(writer, writer.Less(writer.Get("head"), PlaceOf(writer, transform)))));

        static ValueOutput OnPlate(GraphWriter writer)
        {
            const float lowestHead = 0.3f, highestHead = 2.3f;
            return writer.Both(Beside(writer, "plate", PlateReach), writer.Both(writer.IsMore(Seen(writer, "plate", "y"), lowestHead), writer.IsMore(highestHead, Seen(writer, "plate", "y"))));
        }

        static ValueOutput InWay(GraphWriter writer) =>
            writer.Both(Within(writer, Seen(writer, "way", "x"), WayHalfWide), writer.Both(Within(writer, Seen(writer, "way", "z"), WayHalfDeep), Within(writer, Seen(writer, "way", "y"), WayHalfHigh)));

        // Told every few seconds while the player is there, and soon again when somebody else's leaving has cleared it.
        static ControlOutput Tell(GraphWriter writer, ControlOutput from, string key, string name, string flag, ValueOutput isThere)
        {
            string told = name + "Told", sentAt = name + "SentAt", at = name + "At";
            var now = SoundGraphs.Now(writer);
            var there = writer.When(writer.Get(flag));
            writer.Flow(writer.InOrder(from, writer.Set(flag, isThere)), there.enter);
            var since = writer.Subtract(now, writer.Get(sentAt));
            var tells = writer.When(writer.Either(writer.Not(writer.Get(told)), writer.Either(writer.IsMore(since, TellEvery), writer.Both(writer.IsMore(since, TellAgainAfter), writer.IsMore(0.0005f, writer.Get(at))))));
            writer.Flow(there.ifTrue, tells.enter);
            var said = writer.InOrder(tells.ifTrue, writer.Set(told, true), writer.Set(sentAt, now), TimedGame.StoreAt(writer, Words(writer, key), TimedGame.Milliseconds(writer, "", TimedGame.Now(writer))));
            var leaves = writer.When(writer.Get(told));
            writer.Flow(there.ifFalse, leaves.enter);
            var left = writer.InOrder(leaves.ifTrue, writer.Set(told, false), TimedGame.StoreAt(writer, Words(writer, key), Nobody));
            return Resting.Joined(writer, said, tells.ifFalse, left, leaves.ifFalse);
        }

        // A player who left the world without stepping off stops counting after a few seconds.
        static ValueOutput IsFresh(GraphWriter writer, string at)
        {
            var since = writer.Subtract(writer.Maths("Repeat", writer.Plus(writer.Subtract(TimedGame.Now(writer), writer.Get(at)), ClockSlack), HourSeconds), ClockSlack);
            return writer.Both(writer.IsMore(writer.Get(at), 0.0005f), writer.IsMore(StaleAfter, since));
        }

        // The door comes down on nobody: once it is up, whoever or whatever is in the way keeps it there.
        static ControlOutput Settle(GraphWriter writer, ControlOutput from)
        {
            var held = writer.Either(writer.Get("weighed"), writer.Either(writer.Get("onPlate"), IsFresh(writer, "plateAt")));
            var inWay = writer.Either(writer.Get("blocked"), writer.Either(writer.Get("inWay"), IsFresh(writer, "wayAt")));
            var open = writer.Set("open", writer.Either(held, writer.Both(writer.IsMore(writer.Get("opened"), 0.02f), inWay)));
            var turnsOver = writer.When(writer.Not(writer.IsSame(writer.Get("open"), writer.Get("wasOpen"))));
            writer.Flow(writer.InOrder(from, open), turnsOver.enter);
            var opens = writer.When(writer.Get("open"));
            writer.Flow(writer.InOrder(turnsOver.ifTrue, writer.Set("wasOpen", writer.Get("open")), writer.Set("shutting", writer.Not(writer.Get("open"))),
                writer.Write(typeof(TMP_Text), "text", writer.Get("doorText"), writer.Choose(writer.Get("open"), Open, Shut)),
                Show(writer, "holds", writer.Get("open")), Show(writer, "waits", writer.Not(writer.Get("open")))), opens.enter);
            var said = SoundGraphs.Play(writer, opens.ifTrue, "openSound", "opens", WorldSound.VaultOpen.Volume);
            return Resting.Joined(writer, said, opens.ifFalse, turnsOver.ifFalse);
        }

        static InvokeMember Show(GraphWriter writer, string thing, object isShown) => writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get(thing), isShown);

        static void MoveDoor(GraphWriter writer, ControlOutput from)
        {
            var lands = writer.When(writer.Both(writer.Get("shutting"), writer.IsMore(0.001f, writer.Get("opened"))));
            writer.Flow(writer.InOrder(from, SoundGraphs.Ease(writer, "opened", writer.Choose(writer.Get("open"), 1f, 0f), 1f / DoorSeconds)), lands.enter);
            var landed = SoundGraphs.Play(writer, writer.InOrder(lands.ifTrue, writer.Set("shutting", false)), "stopSound", "stops", WorldSound.DoorStop.Volume);
            var rise = writer.Scaled(Vector3.up * PuzzleRoom.DoorRise, writer.Maths("SmoothStep", 0f, 1f, writer.Get("opened")));
            writer.InOrder(Resting.Joined(writer, landed, lands.ifFalse), writer.Write(typeof(Transform), "localPosition", writer.Get("door"), writer.Sum(writer.Get("doorHome"), rise)));
        }

        static ValueOutput CubeSpot(GraphWriter writer) => writer.Read(typeof(Rigidbody), "position", writer.Get("cubeBody"));

        // Green while it is the cube that holds the door.
        static ControlOutput CubeLight(GraphWriter writer, ControlOutput from)
        {
            var holds = writer.Both(writer.Get("weighed"), writer.IsMore(CubeReach, writer.Length(writer.Less(CubeSpot(writer), PlaceOf(writer, "plate")))));
            var changes = writer.When(writer.Not(writer.IsSame(writer.Get("cubeHolds"), holds)));
            writer.Flow(from, changes.enter);
            var changed = writer.InOrder(changes.ifTrue, writer.Set("cubeHolds", holds), Show(writer, "cubeGreen", writer.Get("cubeHolds")), Show(writer, "cubeWaits", writer.Not(writer.Get("cubeHolds"))));
            return Resting.Joined(writer, changed, changes.ifFalse);
        }

        // After RESET, a fall out of the world, or five minutes lying anywhere but on the plate. Every copy looks, and the owner's puts it back.
        static ControlOutput BringHome(GraphWriter writer, ControlOutput from)
        {
            var now = SoundGraphs.Now(writer);
            var moved = writer.When(writer.IsMore(writer.Length(writer.Less(CubeSpot(writer), writer.Get("cubeWas"))), Moved));
            writer.Flow(from, moved.enter);
            var noted = writer.InOrder(moved.ifTrue, writer.Set("cubeWas", CubeSpot(writer)), writer.Set("cubeSince", now));

            var astray = writer.When(writer.IsMore(writer.Length(writer.Less(CubeSpot(writer), writer.Get("cubeHome"))), Astray));
            writer.Flow(Resting.Joined(writer, noted, moved.ifFalse), astray.enter);
            var isHome = writer.InOrder(astray.ifFalse, writer.Set("homingUntil", 0f));
            var isCalled = writer.Both(Homecoming.IsCalled(writer, "homingUntil"), Homecoming.HandsAreOff(writer, "homingUntil", HomingSeconds));
            var hasFallen = writer.IsMore(FallenBelow, writer.Read(typeof(Vector3), "y", CubeSpot(writer)));
            // A hand that carries a body keeps it awake, however still it is held.
            var lies = writer.Both(writer.Both(writer.IsMore(writer.Subtract(now, writer.Get("cubeSince")), ExperimentParts.LeftBehindSeconds), writer.Not(writer.Get("weighed"))),
                writer.Call(typeof(Rigidbody), "IsSleeping", Type.EmptyTypes, writer.Get("cubeBody")).result);
            var goes = writer.When(writer.Both(TimedGame.Owns(writer, "cubeSync"), writer.Either(isCalled, writer.Either(hasFallen, lies))));
            writer.Flow(astray.ifTrue, goes.enter);

            var isFree = writer.When(writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", writer.Get("cubeBody"))));
            writer.Flow(goes.ifTrue, isFree.enter);
            var stopped = writer.InOrder(isFree.ifTrue, writer.Write(typeof(Rigidbody), "linearVelocity", writer.Get("cubeBody"), Vector3.zero), writer.Write(typeof(Rigidbody), "angularVelocity", writer.Get("cubeBody"), Vector3.zero));
            var put = writer.InOrder(Resting.Joined(writer, stopped, isFree.ifFalse),
                Homecoming.Place(writer, SoundGraphs.TransformOf(writer, "cubeBody"), writer.Get("cubeBody"), writer.Get("cubeHome"), writer.Get("cubeTurn")));
            // Its owner may have left the world: then anybody's copy takes it.
            var isLate = writer.When(writer.Both(isCalled, Homecoming.OwnerIsLate(writer, "homingUntil", HomingSeconds)));
            writer.Flow(goes.ifFalse, isLate.enter);
            var taken = writer.InOrder(isLate.ifTrue, TimedGame.TakeOwnership(writer, "cubeSync"));
            return Resting.Joined(writer, put, taken, isLate.ifFalse, isHome);
        }

        // The lamp turns green for the player who gets there, and amber again when they are back at the way in.
        static ControlOutput Reach(GraphWriter writer, ControlOutput from)
        {
            var arrives = writer.When(writer.Both(writer.Not(writer.Get("reached")), writer.Both(Beside(writer, "lamp", LampReach), Within(writer, Seen(writer, "lamp", "y"), PuzzleRoom.LampHigh))));
            writer.Flow(from, arrives.enter);
            var won = SoundGraphs.Play(writer, writer.InOrder(arrives.ifTrue, writer.Set("reached", true), Show(writer, "lampReached", true), Show(writer, "lampWaits", false)), "winSound", "wins", WorldSound.GameWin.Volume, 0f);
            var startsAgain = writer.When(writer.Both(writer.Get("reached"), writer.IsMore(StartAgainBefore, Seen(writer, "room", "z"))));
            writer.Flow(arrives.ifFalse, startsAgain.enter);
            var again = writer.InOrder(startsAgain.ifTrue, writer.Set("reached", false), Show(writer, "lampReached", false), Show(writer, "lampWaits", true));
            return Resting.Joined(writer, won, again, startsAgain.ifFalse);
        }
    }
}
