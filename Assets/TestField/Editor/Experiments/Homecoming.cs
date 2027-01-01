using System.Collections.Generic;
using System.Linq;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // How a carried thing is sent home. One that is moved or changes owner in another player's hand drags that player along.
    // So every copy hears the call and lets go, and the copy that has the thing puts it home a moment later. Another copy takes
    // it only when it is still away after that, as when its owner has left the world.
    static class Homecoming
    {
        internal const string TakesUntil = "takesUntil";
        internal const float LettingGoSeconds = 0.4f;
        const float OwnerSeconds = 1.5f, CallIsNews = 5f;

        // A call lasts `seconds` from the moment the hands are off.
        internal static ValueOutput Until(GraphWriter writer, float seconds) => writer.Plus(SoundGraphs.Now(writer), LettingGoSeconds + seconds);

        internal static ValueOutput IsCalled(GraphWriter writer, string until) => writer.IsMore(writer.Get(until), SoundGraphs.Now(writer));

        internal static ValueOutput HandsAreOff(GraphWriter writer, string until, float seconds) => writer.IsMore(writer.Plus(SoundGraphs.Now(writer), seconds), writer.Get(until));

        internal static ValueOutput OwnerIsLate(GraphWriter writer, string until, float seconds) => HandsAreOff(writer, until, seconds - OwnerSeconds);

        internal static ReleaseGrab LetGo(GraphWriter writer, ValueOutput thing)
        {
            var release = writer.Add(new ReleaseGrab());
            writer.Feed(thing, release.target);
            return release;
        }

        // The body as well as its transform, or the frame that smooths the body's way puts the transform back.
        // Never `MovePosition`: over such a step a fixed body throws whoever stands beside it.
        internal static Unit[] Place(GraphWriter writer, ValueOutput transform, ValueOutput body, ValueOutput spot, object turn) => new Unit[]
        {
            writer.Call(typeof(Transform), "SetPositionAndRotation", new[] { typeof(Vector3), typeof(Quaternion) }, transform, spot, turn),
            writer.Write(typeof(Rigidbody), "position", body, spot),
            writer.Write(typeof(Rigidbody), "rotation", body, turn),
        };

        // For things that are loose all the time and only have to come home when called. `KeepLoose` runs them.
        internal static void TellLoose(VariableDeclarations variables, List<GameObject> things, List<Vector3> homes)
        {
            variables.Set("things", things);
            variables.Set("bodies", things.Select(thing => thing.GetComponent<Rigidbody>()).ToList());
            variables.Set("syncs", things.Select(thing => thing.GetComponent<BSSyncedObject>()).ToList());
            variables.Set("homes", homes);
            variables.Set("answered", things.Select(_ => 0f).ToList());
            variables.Set("call", 0f);
            variables.Set("homingUntil", 0f);
        }

        internal static Unit[] CallLoose(GraphWriter writer, float seconds) => new Unit[] { writer.Set("call", writer.Plus(writer.Get("call"), 1f)), writer.Set("homingUntil", Until(writer, seconds)) };

        // Needs START and RESET on the board: whoever pressed takes what its owner left behind.
        internal static void KeepLoose(GraphWriter writer, ControlOutput from, float seconds, float astray, Quaternion turn)
        {
            var pressedHere = PressedHere(writer, seconds);
            var calls = writer.When(IsCalled(writer, "homingUntil"));
            writer.Flow(from, calls.enter);
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("things"), each.collection);
            writer.Flow(calls.ifTrue, each.enter);
            ValueOutput Of(string list) => writer.Item(writer.Get(list), each.currentIndex);
            InvokeMember Take() => writer.Call(typeof(BSSyncedObject), "_TakeOwnership", System.Type.EmptyTypes, Of("syncs"));

            // A call counts until the thing has been seen at home, so a slow change of owner delays it and a quick hand keeps what it takes.
            var called = writer.When(writer.IsMore(writer.Get("call"), Of("answered")));
            writer.Flow(each.body, called.enter);
            var self = writer.Read(typeof(GameObject), "transform", each.currentItem);
            var isAway = writer.When(writer.IsMore(writer.Length(writer.Less(writer.Read(typeof(Transform), "position", self), Of("homes"))), astray));
            writer.Flow(called.ifTrue, isAway.enter);
            writer.Flow(isAway.ifFalse, writer.SetItem(writer.Get("answered"), each.currentIndex, writer.Get("call")).enter);
            var handsAreOff = writer.When(HandsAreOff(writer, "homingUntil", seconds));
            writer.Flow(writer.InOrder(isAway.ifTrue, LetGo(writer, each.currentItem)), handsAreOff.enter);
            var isMine = writer.When(writer.Call(typeof(BSSyncedObject), "_DoIOwn", System.Type.EmptyTypes, Of("syncs")).result);
            writer.Flow(handsAreOff.ifTrue, isMine.enter);
            var takes = writer.When(writer.Both(pressedHere, OwnerIsLate(writer, "homingUntil", seconds)));
            writer.Flow(isMine.ifFalse, takes.enter);
            writer.InOrder(takes.ifTrue, Take());
            var isFree = writer.When(writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", Of("bodies"))));
            writer.Flow(writer.InOrder(isMine.ifTrue, Place(writer, self, Of("bodies"), Of("homes"), turn)), isFree.enter);
            writer.InOrder(isFree.ifTrue, writer.Write(typeof(Rigidbody), "linearVelocity", Of("bodies"), Vector3.zero), writer.Write(typeof(Rigidbody), "angularVelocity", Of("bodies"), Vector3.zero));
            // A thing can be this copy's and still lie fixed, until it is claimed.
            writer.InOrder(isFree.ifFalse, Take());
        }

        // Runs on every copy when somebody presses RESET, also when the round stood still already and nothing else changes.
        internal static ControlOutput OnReset(GraphWriter writer)
        {
            writer.InOrder(TimedGame.Pressed(writer, "resetButton"), Call(writer, "reset"));
            return OnCall(writer, "reset");
        }

        // `key` keeps when somebody last called; page/src/games.ts names it too.
        internal static SetSpaceStateValue Call(GraphWriter writer, string key) => TimedGame.Store(writer, key, TimedGame.Milliseconds(writer, "", TimedGame.Now(writer)));

        internal static ControlOutput OnCall(GraphWriter writer, string key)
        {
            var (from, value) = TimedGame.Changed(writer, key);
            var isNews = writer.When(writer.IsMore(CallIsNews, writer.Maths("Abs", writer.Subtract(TimedGame.Now(writer), writer.Times(TimedGame.Number(writer, value), 0.001f)))));
            writer.Flow(from, isNews.enter);
            return isNews.ifTrue;
        }

        // Whoever pressed START or RESET is the one who takes what its owner left behind, so a late joiner never does.
        internal static ValueOutput PressedHere(GraphWriter writer, float seconds)
        {
            foreach (var button in new[] { "startButton", "resetButton" }) writer.InOrder(TimedGame.Pressed(writer, button), writer.Set(TakesUntil, Until(writer, seconds)));
            return IsCalled(writer, TakesUntil);
        }
    }
}
