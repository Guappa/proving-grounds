using System.Linq;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // The water streaming past, strokes, the splash into the pool, going under, coming up and a teleport, for the player on this device. Reads the water from Swimming.
    public static class PlayerSounds
    {
        const string Source = "selfSource", Stream = "streamSource", Splashes = "splashes", Strokes = "strokes", Teleports = "teleports", Plunges = "plunges", Risings = "risings";
        const string Was = "selfWas", Pace = "selfPace", NextStroke = "nextStroke", Swam = "swam", DryUntil = "selfDryUntil", IsUnder = "selfUnder", Pulls = "Pulls", Heard = "Heard";
        const float SwimsFrom = 0.3f, FullPace = 2f, PacePerSecond = 3f, HeardTeleport = 3f, SecondsBetweenSplashes = 1.5f, SecondsBetweenPlaces = 0.1f;
        // By time and not by distance, or a fast swimmer sounds frantic. The first stroke comes soon after setting off.
        const float SlowStrokeSeconds = 2.9f, FastStrokeSeconds = 1.6f, StrokeSpread = 0.1f, FirstStroke = 0.7f, SoftestStroke = 0.4f, SlowestStream = 0.86f, FastestStream = 1.1f;
        const float GoesUnder = 0.15f, ComesUp = 0f, DrivesFrom = 0.2f, StepsIn = 1f, FallsHard = 5f, SoftestSplash = 0.35f;
        // A pull is heard once its strength shows, so a slow one is soft.
        const float PullFrom = 0.1f, ShowsAfter = 0.1f, SoftestPull = 0.3f;
        static readonly string[] Hands = { "left", "right" };

        public static void Fit(Transform root, GameObject swimming)
        {
            var variables = SoundGraphs.Attach(root.gameObject, Graph());
            variables.Set(Source, WorldSound.SwimPull.SourceOn(root, "Own sounds", Vector3.zero));
            variables.Set(Stream, WorldSound.SwimFlow.SourceOn(root, "Own stream", Vector3.zero));
            SoundGraphs.GiveTakes(variables, Splashes, WorldSound.PlayerSplash);
            SoundGraphs.GiveTakes(variables, Strokes, WorldSound.SwimPull, WorldSound.SwimBubbles);
            SoundGraphs.GiveTakes(variables, Teleports, WorldSound.Teleport);
            SoundGraphs.GiveTakes(variables, Plunges, WorldSound.GoUnder);
            SoundGraphs.GiveTakes(variables, Risings, WorldSound.ComeUp);
            variables.Set(PlaceSounds.Swimming, swimming);
            variables.Set(Was, Vector3.zero);
            foreach (var number in new[] { Pace, NextStroke, DryUntil }.Concat(Hands.Select(hand => hand + Pulls))) variables.Set(number, 0f);
            foreach (var state in new[] { Swam, IsUnder }.Concat(Hands.Select(hand => hand + Heard))) variables.Set(state, false);
        }

        static ScriptGraphAsset Graph()
        {
            var writer = SoundGraphs.Writer("PlayerSounds");
            var head = writer.Add(new GetLocalUserState()).userPosition;
            var swims = OfSwimming(writer, "swims");
            var drives = writer.IsMore(writer.Length(OfSwimming(writer, Swimming.Drive)), DrivesFrom);
            var pace = writer.Choose(swims, writer.Length(OfSwimming(writer, Swimming.Speed)), 0f);
            var goes = writer.Both(writer.Both(swims, drives), writer.IsMore(writer.Get(Pace), SwimsFrom));
            var nearer = writer.Plus(writer.Get(NextStroke), writer.Over(writer.Read(typeof(Time), "deltaTime"), SoundGraphs.Mix(writer, SlowStrokeSeconds, FastStrokeSeconds, PaceShare(writer))));
            var frame = writer.InOrder(Swimming.FramesByWater(writer, writer.Either(swims, writer.Either(writer.Get(IsUnder), writer.IsMore(writer.Get(Pace), 0f)))), SoundGraphs.Ease(writer, Pace, pace, PacePerSecond),
                writer.Set(NextStroke, writer.Choose(goes, nearer, FirstStroke)),
                SoundGraphs.Volume(writer, Stream, writer.Times(PaceShare(writer), WorldSound.SwimFlow.Volume)),
                SoundGraphs.Pitch(writer, Stream, SoundGraphs.Mix(writer, SlowestStream, FastestStream, PaceShare(writer))));

            var parts = writer.Add(new Sequence { outputCount = 4 + Hands.Length });
            writer.Flow(frame, parts.enter);
            FallIn(writer, parts.multiOutputs[0], swims);
            writer.InOrder(parts.multiOutputs[1], writer.Set(Swam, swims));
            Swim(writer, parts.multiOutputs[2]);
            Dive(writer, parts.multiOutputs[3], swims);
            for (var index = 0; index < Hands.Length; index++) Pull(writer, parts.multiOutputs[4 + index], Hands[index]);

            writer.InOrder(Resting.Every(writer, SecondsBetweenPlaces), writer.Set(Was, head));
            var arrives = writer.Add(new OnPlayerTeleported());
            var far = writer.Call(typeof(Vector3), "Distance", new[] { typeof(Vector3), typeof(Vector3) }, null, arrives.position, writer.Get(Was)).result;
            var heard = writer.When(writer.Both(writer.Not(arrives.isSpawn), writer.IsMore(far, HeardTeleport)));
            writer.Flow(arrives.trigger, heard.enter);
            SoundGraphs.Play(writer, heard.ifTrue, Source, Teleports, WorldSound.Teleport.Volume);
            return writer.Save();
        }

        static ValueOutput PaceShare(GraphWriter writer) => SoundGraphs.Share(writer, 0f, FullPace, writer.Get(Pace));

        static ValueOutput OfSwimming(GraphWriter writer, string name) => writer.Get(name, writer.Get(PlaceSounds.Swimming));

        static void FallIn(GraphWriter writer, ControlOutput from, ValueOutput swims)
        {
            var now = SoundGraphs.Now(writer);
            var falls = writer.Times(writer.Read(typeof(Vector3), "y", OfSwimming(writer, Swimming.Speed)), -1f);
            var force = SoundGraphs.Mix(writer, SoftestSplash, 1f, SoundGraphs.Share(writer, StepsIn, FallsHard, falls));
            var enters = writer.When(writer.Both(writer.Both(swims, writer.Not(writer.Get(Swam))), writer.IsMore(now, writer.Get(DryUntil))));
            writer.Flow(from, enters.enter);
            SoundGraphs.Play(writer, writer.InOrder(enters.ifTrue, writer.Set(DryUntil, writer.Plus(now, SecondsBetweenSplashes))), Source, Splashes, writer.Product(force, WorldSound.PlayerSplash.Volume));
        }

        static void Swim(GraphWriter writer, ControlOutput from)
        {
            var due = writer.When(writer.IsMore(writer.Get(NextStroke), 1f));
            writer.Flow(from, due.enter);
            SoundGraphs.Play(writer, writer.InOrder(due.ifTrue, writer.Set(NextStroke, SoundGraphs.AnyBetween(writer, -StrokeSpread, StrokeSpread))), Source, Strokes,
                writer.Times(SoundGraphs.Mix(writer, SoftestStroke, 1f, PaceShare(writer)), WorldSound.SwimPull.Volume));
        }

        static void Dive(GraphWriter writer, ControlOutput from, ValueOutput swims)
        {
            var under = OfSwimming(writer, Swimming.Under);
            var isUnder = writer.Get(IsUnder);
            var sinks = writer.When(writer.Both(swims, writer.Both(writer.Not(isUnder), writer.IsMore(under, GoesUnder))));
            writer.Flow(from, sinks.enter);
            SoundGraphs.Play(writer, writer.InOrder(sinks.ifTrue, writer.Set(IsUnder, true)), Source, Plunges, WorldSound.GoUnder.Volume);
            var leaves = writer.When(writer.Both(isUnder, writer.Not(swims)));
            writer.Flow(sinks.ifFalse, leaves.enter);
            writer.InOrder(leaves.ifTrue, writer.Set(IsUnder, false));
            var rises = writer.When(writer.Both(isUnder, writer.IsMore(ComesUp, under)));
            writer.Flow(leaves.ifFalse, rises.enter);
            SoundGraphs.Play(writer, writer.InOrder(rises.ifTrue, writer.Set(IsUnder, false)), Source, Risings, WorldSound.ComeUp.Volume);
        }

        static void Pull(GraphWriter writer, ControlOutput from, string hand)
        {
            var effort = OfSwimming(writer, hand + Swimming.Effort);
            var pulled = writer.Get(hand + Pulls);
            var longer = writer.Plus(pulled, writer.Read(typeof(Time), "deltaTime"));
            var due = writer.When(writer.Both(writer.Not(writer.Get(hand + Heard)), writer.IsMore(pulled, ShowsAfter)));
            writer.Flow(writer.InOrder(from, writer.Set(hand + Pulls, writer.Choose(writer.IsMore(effort, PullFrom), longer, 0f)),
                writer.Set(hand + Heard, writer.Both(writer.Get(hand + Heard), writer.IsMore(pulled, 0f)))), due.enter);
            SoundGraphs.Play(writer, writer.InOrder(due.ifTrue, writer.Set(hand + Heard, true)), Source, Strokes, writer.Product(SoundGraphs.Mix(writer, SoftestPull, 1f, effort), WorldSound.SwimPull.Volume));
        }
    }
}
