using System;
using System.Collections.Generic;
using System.Linq;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // A few things to get done in any order in a TimedGame, by anyone in the room: each is a space state value, "0" or "1",
    // that lights or shows something on every copy, a late joiner's too.
    public static class SharedMarks
    {
        const string Key = "mark", None = "0", Done = "1";

        // `shown` are switched on as their marks are made.
        public static void Tell(VariableDeclarations variables, Transform root, IEnumerable<GameObject> shown, WorldSound sound)
        {
            var marks = shown.ToList();
            foreach (var mark in marks) mark.SetActive(false);
            variables.Set("marks", marks);
            variables.Set("marked", marks.Select(_ => false).ToList());
            variables.Set("markCount", 0f);
            variables.Set("markedHere", false);
            SoundGraphs.GiveTakes(variables, "markTakes", sound);
            variables.Set("markSound", sound.SourceOn(root, "Mark sound", Vector3.zero));
        }

        // The step to hand to TimedGame.Rules.
        public static Unit StartAgain(GraphWriter writer) => writer.Set("markedHere", false);

        // `words` go on the board's line before the number made; `spot` is where mark number so-and-so sounds.
        public static void Follow(GraphWriter writer, int marks, string words, WorldSound sound, Func<int, ValueOutput> spot)
        {
            foreach (var button in new[] { "startButton", "resetButton" })
            {
                var click = writer.Add(new OnClick());
                writer.Feed(writer.Get(button), click.banterPlayerEvents);
                writer.InOrder(click.trigger, Enumerable.Range(0, marks).Select(mark => (Unit)TimedGame.Store(writer, Key + mark, None)).ToArray());
            }
            for (var mark = 0; mark < marks; mark++)
            {
                var (from, value) = TimedGame.Changed(writer, Key + mark);
                var made = writer.Item(writer.Get("marked"), mark);
                var count = Enumerable.Range(0, marks).Select(each => writer.Choose(writer.Item(writer.Get("marked"), each), 1f, 0f)).Aggregate((sum, one) => writer.Plus(sum, one));
                var now = writer.When(writer.Both(made, writer.Get("running")));
                writer.Flow(writer.InOrder(from, writer.SetItem(writer.Get("marked"), mark, writer.Call(typeof(string), "StartsWith", new[] { typeof(string) }, value, Done).result),
                    writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Item(writer.Get("marks"), mark), made), writer.Set("markCount", count)), now.enter);
                SoundGraphs.Play(writer, writer.InOrder(now.ifTrue, TimedGame.Say(writer, writer.Reading(words, writer.Get("markCount"), $" of {marks}")),
                    writer.Write(typeof(Transform), "position", SoundGraphs.TransformOf(writer, "markSound"), spot(mark))), "markSound", "markTakes", sound.Volume);
            }
        }

        public static ValueOutput IsMade(GraphWriter writer, ValueOutput mark) => writer.Item(writer.Get("marked"), mark);

        // For the one copy that sees it happen.
        public static ControlOutput Make(GraphWriter writer, ControlOutput from, ValueOutput mark)
        {
            var store = TimedGame.Store(writer, writer.Reading(Key, mark, ""), Done);
            return writer.InOrder(from, writer.SetItem(writer.Get("marked"), mark, true), writer.Set("markedHere", true), store);
        }

        // Whoever made a mark says that all are made.
        public static void Judge(GraphWriter writer, ControlOutput playing, int marks)
        {
            var won = writer.When(writer.Both(writer.Both(writer.Get("markedHere"), writer.IsMore(writer.Get("markCount"), marks - 0.5f)), writer.Both(writer.Get("running"), writer.Not(writer.Get("done")))));
            writer.Flow(playing, won.enter);
            TimedGame.Win(writer, won.ifTrue);
        }
    }
}
