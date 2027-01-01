using System.Collections.Generic;
using System.Linq;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 13: six dials whose hands follow the shared clock, but for one, which adds a turn only this player's device knows. Three
    // fakes make a win, each nearer the others than the last.
    public static class SpotTheFake
    {
        const string RootName = "SpotTheFake", FoundKey = "found";
        const int Dials = 6, Across = 3, Fakes = 3, Rounds = 8;
        const float Limit = 40f, SecondsPerTurn = 6f, BlankSeconds = 1.2f, WaitSeconds = 3f;
        const float Width = 3.1f, Height = 2.5f, Depth = 0.3f, DialRadius = 0.36f, FaceDepth = -0.012f;
        static readonly float[] TurnsAside = { 0.2f, 0.1f, 0.06f };
        static readonly Vector3 Spot = new Vector3(-24f, 0f, -2.2f), ConsoleSpot = new Vector3(0f, 0f, -2.5f), BoardSpot = new Vector3(3.9f, 0f, -0.9f);

        [MenuItem("Tools/Test Field/Experiments/Build Spot The Fake")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            const float apart = 0.2f;
            root.position = Spot;
            WorldSound.ImportAll();
            ExperimentParts.Part(root, "FakePanel", Panel(), FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(root, "Solid", new Vector3(0f, Height / 2f, Depth / 2f), new Vector3(Width, Height, Depth));
            var sign = ExperimentParts.Words(root, "Panel words", AtRest, 1.7f, ExperimentParts.Amber, new Vector3(0f, 2.29f, FaceDepth), new Vector2(Width - 0.3f, 0.24f), TextAlignmentOptions.Center);
            var hands = new List<Transform>();
            for (var dial = 0; dial < Dials; dial++)
            {
                hands.Add(ExperimentParts.Part(root, "DialHand", Hand(), FacilityBuilder.MetalMaterial(), false).transform);
                hands[dial].name = $"Hand {dial + 1}";
                hands[dial].localPosition = Middle(dial);
                ExperimentParts.Words(root, $"Number {dial + 1}", $"{dial + 1}", 1.8f, Color.white, Middle(dial) + new Vector3(-0.36f, 0.33f, FaceDepth), new Vector2(0.2f, 0.2f), TextAlignmentOptions.Center);
            }

            var spots = Enumerable.Range(0, Dials).Select(dial => (dial - (Dials - 1) / 2f) * apart).ToArray();
            var console = ControlParts.Console(root, "FakeConsole", ConsoleSpot, Dials * apart + 0.12f, spots);
            var buttons = spots.Select((across, dial) => ControlParts.Button(console, $"Dial {dial + 1}", "", across, "steelLight", ControlMeshes.Icon.Plain)).ToArray();
            for (var dial = 0; dial < Dials; dial++)
            {
                var number = ExperimentParts.Words(buttons[dial].Cap.transform, "Number", $"{dial + 1}", 0.75f, ExperimentParts.Slate, new Vector3(0f, 0.0268f, 0f), new Vector2(0.1f, 0.1f), TextAlignmentOptions.Center);
                number.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            var board = TimedGame.Place(root, BoardSpot, 32f, "SPOT THE FAKE", "One hand is out of step. Press its number.\nFind three fakes before the time is up.",
                "SHOWS: the shared clock. Real hands read it, so everyone sees them alike. The fake adds a turn picked on your own device: ask a friend where theirs points.");
            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Game", Vector3.zero), Graph());
            TimedGame.Tell(variables, "fake", board, Limit, Rounds);
            variables.Set("signText", sign);
            variables.Set("hands", hands);
            variables.Set("order", Order());
            variables.Set("turnsAside", TurnsAside.ToList());
            for (var dial = 0; dial < Dials; dial++)
            {
                variables.Set($"dial{dial}Button", buttons[dial].Target);
                variables.Set($"dial{dial}Cap", buttons[dial].Cap);
            }
            variables.Set("foundText", "");
            foreach (var number in new[] { "found", "aside", "turn", "blankUntil", "waitUntil" }) variables.Set(number, 0f);
            variables.Set("lastFound", -1f);
            foreach (var whole in new[] { "fake", "pressed" }) variables.Set(whole, 0);
            SoundGraphs.GiveTakes(variables, "chimes", WorldSound.GateChime);
            variables.Set("chime", WorldSound.GateChime.SourceOn(root, "Chime", new Vector3(0f, 1.4f, -0.1f)));
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Spot The Fake")]
        public static void Refresh() => Graph();

        const string AtRest = "SPOT THE FAKE";

        static Vector3 Middle(int dial) => new Vector3((dial % Across - 1) * 0.94f, dial < Across ? 1.68f : 0.8f, 0f);

        // Which dial is the fake at each step of each round, never the same one twice running.
        static List<int> Order()
        {
            var draw = new System.Random(13);
            var order = new List<int>();
            while (order.Count < Rounds * Fakes)
            {
                var dial = draw.Next(Dials);
                if (order.Count == 0 || order[order.Count - 1] != dial) order.Add(dial);
            }
            return order;
        }

        static MeshDraft Panel()
        {
            const int marks = 12;
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), light = ControlMeshes.Paint("steelLight");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(new Vector3(0f, Height / 2f, Depth / 2f), new Vector3(Width, Height, Depth), 0.012f, (_, __) => white);
            draft.ChamferedBox(new Vector3(0f, 0.06f, Depth / 2f), new Vector3(Width + 0.04f, 0.12f, Depth + 0.04f), 0.008f, (_, __) => dark);
            draft.ChamferedBox(new Vector3(0f, 1.32f, 0f), new Vector3(Width - 0.14f, 2.18f, 0.02f), 0.004f, (_, __) => dark);
            var forward = Quaternion.Euler(-90f, 0f, 0f);
            for (var dial = 0; dial < Dials; dial++)
            {
                draft.Placement = Matrix4x4.TRS(Middle(dial) + Vector3.forward * -0.008f, forward, Vector3.one);
                draft.Turned(new[] { new Vector2(DialRadius, 0f), new Vector2(DialRadius, 0.024f), new Vector2(DialRadius - 0.006f, 0.03f), new Vector2(DialRadius - 0.022f, 0.03f), new Vector2(DialRadius - 0.028f, 0f) }, 48, light);
                for (var mark = 0; mark < marks; mark++)
                {
                    var tall = mark % 3 == 0 ? 0.05f : 0.026f;
                    draft.Placement = Matrix4x4.TRS(Middle(dial), Quaternion.Euler(0f, 0f, 360f * mark / marks), Vector3.one);
                    draft.Box(new Vector3(0f, DialRadius - 0.045f - tall / 2f, -0.011f), new Vector3(0.012f, tall, 0.006f), (_, __) => light);
                }
            }
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        // Turns about its own hub, straight up at rest.
        static MeshDraft Hand()
        {
            var amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(new Vector3(0f, 0.105f, -0.032f), new Vector3(0.032f, 0.31f, 0.012f), 0.004f, (_, __) => amber);
            draft.Placement = Matrix4x4.Rotate(Quaternion.Euler(-90f, 0f, 0f));
            draft.Turned(new[] { new Vector2(0.04f, 0.006f), new Vector2(0.04f, 0.044f), new Vector2(0.034f, 0.05f), new Vector2(0f, 0.05f) }, 24, ControlMeshes.Paint("steelLight"));
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/SpotTheFake.asset");
            var playing = TimedGame.Rules(writer, "Which hand is out of step?", writer.Set("lastFound", -1f), writer.Set("waitUntil", 0f), Sign(writer, AtRest));
            var (changed, value) = TimedGame.Changed(writer, FoundKey);
            writer.Flow(changed, writer.Set("foundText", value).assign);
            TurnHands(writer, NextFake(writer, playing));
            Presses(writer);
            return writer.Save();
        }

        static SetMember Sign(GraphWriter writer, object words) => writer.Write(typeof(TMP_Text), "text", writer.Get("signText"), words);

        // The count belongs to one start of the clock, so what an earlier round left behind counts for nothing.
        static ValueOutput Count(GraphWriter writer, object found) =>
            TimedGame.Joined(writer, TimedGame.Milliseconds(writer, "", writer.Get("mark")), writer.Reading(":", found is ValueOutput output ? output : writer.Plus((float)found, 0f), ""));

        // Every copy steps on alike, a late joiner's too. The hands are blank for a moment, so nobody sees which one hops.
        static ControlOutput NextFake(GraphWriter writer, ControlOutput playing)
        {
            ValueOutput Stands(float found) => writer.Call(typeof(string), "Equals", new[] { typeof(string) }, writer.Get("foundText"), Count(writer, found)).result;
            var found = writer.Set("found", writer.Choose(Stands(1f), 1f, writer.Choose(Stands(2f), 2f, 0f)));
            var stepped = writer.When(writer.Not(writer.IsSame(writer.Get("found"), writer.Get("lastFound"))));
            writer.Flow(writer.InOrder(playing, found), stepped.enter);
            var step = writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Plus(writer.Times(writer.Get("round"), Fakes), writer.Get("found"))).result;
            var level = writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Get("found")).result;
            var side = writer.Choose(writer.IsMore(SoundGraphs.AnyBetween(writer, 0f, 1f), 0.5f), 1f, -1f);
            var aside = writer.Product(writer.Product(writer.Item(writer.Get("turnsAside"), level), side), SoundGraphs.AnyBetween(writer, 0.9f, 1.1f));
            var set = writer.InOrder(stepped.ifTrue, writer.Set("fake", writer.Item(writer.Get("order"), step)), writer.Set("aside", aside), writer.Set("waitUntil", 0f),
                writer.Set("blankUntil", writer.Plus(SoundGraphs.Now(writer), BlankSeconds)),
                Sign(writer, writer.Reading("FAKES FOUND: ", writer.Get("found"), $" of {Fakes}")));
            var chimes = writer.When(writer.Both(writer.IsMore(writer.Get("found"), 0.5f), writer.IsMore(writer.Get("lastFound"), -0.5f)));
            writer.Flow(set, chimes.enter);
            var onward = writer.Set("lastFound", writer.Get("found"));
            writer.Flow(writer.InOrder(SoundGraphs.Play(writer, chimes.ifTrue, "chime", "chimes", WorldSound.GateChime.Volume, 0f), TimedGame.Say(writer, "Found it! Now the next one")), onward.assign);
            writer.Flow(chimes.ifFalse, onward.assign);
            var turn = writer.Set("turn", writer.Maths("Repeat", writer.Over(TimedGame.Now(writer), SecondsPerTurn), 1f));
            foreach (var way in new[] { stepped.ifFalse, onward.assigned }) writer.Flow(way, turn.assign);
            return turn.assigned;
        }

        static void TurnHands(GraphWriter writer, ControlOutput from)
        {
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("hands"), each.collection);
            writer.Flow(from, each.enter);
            var turned = writer.Plus(writer.Get("turn"), writer.Choose(writer.IsSame(each.currentIndex, writer.Get("fake")), writer.Get("aside"), 0f));
            var facing = writer.Call(typeof(Quaternion), "AngleAxis", new[] { typeof(float), typeof(Vector3) }, null, writer.Times(turned, 360f), Vector3.back).result;
            writer.InOrder(each.body, writer.Write(typeof(Transform), "localRotation", each.currentItem, facing),
                writer.Write(typeof(Transform), "localScale", each.currentItem, writer.Choose(Shown(writer), Vector3.one, Vector3.zero)));
        }

        static ValueOutput Shown(GraphWriter writer) => writer.IsMore(SoundGraphs.Now(writer), writer.Get("blankUntil"));

        // A wrong guess costs its player a wait, so pressing them all in turn loses to looking.
        static void Presses(GraphWriter writer)
        {
            var listens = writer.When(writer.Both(writer.Both(writer.Get("running"), writer.Not(writer.Get("done"))), writer.Both(Shown(writer), writer.IsMore(SoundGraphs.Now(writer), writer.Get("waitUntil")))));
            for (var dial = 0; dial < Dials; dial++)
            {
                ControlParts.SinkWhenPressed(writer, $"dial{dial}Button", $"dial{dial}Cap");
                var click = writer.Add(new OnClick());
                writer.Feed(writer.Get($"dial{dial}Button"), click.banterPlayerEvents);
                writer.Flow(writer.InOrder(click.trigger, writer.Set("pressed", dial)), listens.enter);
            }
            var right = writer.When(writer.IsSame(writer.Get("pressed"), writer.Get("fake")));
            writer.Flow(listens.ifTrue, right.enter);
            var real = writer.Reading("", writer.Plus(writer.Get("pressed"), 1f), $" is real. Wait {WaitSeconds:0} seconds");
            writer.InOrder(right.ifFalse, writer.Set("waitUntil", writer.Plus(SoundGraphs.Now(writer), WaitSeconds)), TimedGame.Say(writer, real));
            var last = writer.When(writer.IsMore(writer.Get("found"), Fakes - 1.5f));
            writer.Flow(right.ifTrue, last.enter);
            TimedGame.Win(writer, last.ifTrue);
            writer.Flow(last.ifFalse, TimedGame.Store(writer, FoundKey, Count(writer, writer.Plus(writer.Get("found"), 1f))).inputTrigger);
        }
    }
}
