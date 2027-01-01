using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // What every game with a clock shares: a board that explains it, START and RESET, and one round the whole room plays.
    // The round is one space state value: a letter for how it stands (S still, R running, W won, L lost), the round's number
    // plus 100, and milliseconds: the shared clock at the start while running, else how long it took.
    public static class TimedGame
    {
        public const int RoundBase = 100;
        const string Still = "S", Running = "R", Won = "W", Lost = "L", AtRest = "S1000", NoBest = "0", Round = "playing";
        const float Width = 2.4f, Height = 1.5f, Centre = 1.65f, Room = Width - 0.22f;
        const float HourSeconds = 3600f, ClockSlack = 5f, JustStarted = 2f, LastSeconds = 5f;

        public readonly struct Board
        {
            public readonly Transform Place;
            public readonly TextMeshPro Time, Best, Line;
            public readonly ControlParts.PushButton Start, Reset;
            public Board(Transform place, TextMeshPro time, TextMeshPro best, TextMeshPro line, ControlParts.PushButton start, ControlParts.PushButton reset)
            { Place = place; Time = time; Best = best; Line = line; Start = start; Reset = reset; }
        }

        public static Board Place(Transform root, Vector3 spot, float turn, string title, string how, string shows, string first = "TIME LEFT", string second = "BEST TIME", float showsSize = 0.68f)
        {
            const float consoleWidth = 0.72f, spread = 0.16f, column = Room / 2f;
            var place = ExperimentParts.Child(root, "Board", spot, turn).transform;
            ExperimentParts.Part(place, "BayBoardStand", BoardMeshes.Standing(new Vector2(Width, Height), Centre, Room, 2.115f, 1.29f), FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(place, "Solid", new Vector3(0f, Centre, BoardMeshes.HousingDepth / 2f), new Vector3(Width, Height, BoardMeshes.HousingDepth));
            Print("Title", title, 1.1f, ExperimentParts.OffWhite, 0f, 2.23f, new Vector2(Room, 0.16f), TextAlignmentOptions.Left);
            Print("How", how, 0.8f, Color.white, 0f, 1.96f, new Vector2(Room, 0.24f), TextAlignmentOptions.TopLeft);
            Print("Time title", first, 0.62f, ExperimentParts.OffWhite, -column / 2f, 1.77f, new Vector2(column, 0.1f), TextAlignmentOptions.Left);
            Print("Best title", second, 0.62f, ExperimentParts.OffWhite, column / 2f, 1.77f, new Vector2(column, 0.1f), TextAlignmentOptions.Left);
            var time = Print("Time", "", 2.2f, Color.white, -column / 2f, 1.6f, new Vector2(column, 0.26f), TextAlignmentOptions.Left);
            var best = Print("Best", "-", 2.2f, Color.white, column / 2f, 1.6f, new Vector2(column, 0.26f), TextAlignmentOptions.Left);
            var line = Print("Line", "Press START", 0.95f, ExperimentParts.Amber, 0f, 1.39f, new Vector2(Room, 0.14f), TextAlignmentOptions.Left);
            Print("Shows", shows, showsSize, ExperimentParts.OffWhite, 0f, 1.12f, new Vector2(Room, 0.28f), TextAlignmentOptions.TopLeft);
            var console = ControlParts.Console(place, "StopwatchConsole", new Vector3(0f, 0f, -0.6f), consoleWidth, new[] { -spread, spread });
            return new Board(place, time, best, line,
                ControlParts.Button(console, "Start", "START", -spread, "amber", ControlMeshes.Icon.StartStop),
                ControlParts.Button(console, "Reset", "RESET", spread, "steelLight", ControlMeshes.Icon.Reset));

            TextMeshPro Print(string name, string words, float size, Color colour, float across, float height, Vector2 room, TextAlignmentOptions alignment) =>
                ExperimentParts.Words(place, name, words, size, colour, new Vector3(across, height, BoardMeshes.WordsDepth), room, alignment);
        }

        // `id` is the game's place in space state; page/src/games.ts names it too.
        public static void Tell(VariableDeclarations variables, string id, Board board, float limit, int rounds)
        {
            board.Time.text = limit.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            variables.Set("limit", limit);
            variables.Set("rounds", rounds);
            foreach (var flag in new[] { "running", "wasRunning", "won", "lost", "done" }) variables.Set(flag, false);
            foreach (var number in new[] { "round", "mark", "best", "left", "lastLeft" }) variables.Set(number, 0f);
            TellBoard(variables, id, board);
        }

        // What a game with rules of its own needs from the board too.
        internal static void TellBoard(VariableDeclarations variables, string id, Board board)
        {
            variables.Set("game", $"game.{id}.");
            foreach (var (name, button) in new[] { ("start", board.Start), ("reset", board.Reset) })
            {
                variables.Set(name + "Button", button.Target);
                variables.Set(name + "Cap", button.Cap);
            }
            variables.Set("startGlow", board.Start.Glow);
            variables.Set("timeText", board.Time);
            variables.Set("bestText", board.Best);
            variables.Set("lineText", board.Line);
            var sounds = board.Place;
            foreach (var sound in new[] { WorldSound.GoBeep, WorldSound.CountBeep, WorldSound.GameWin, WorldSound.GameLose })
                SoundGraphs.GiveTakes(variables, sound.Name, sound);
            variables.Set("gameSound", WorldSound.GameWin.SourceOn(sounds, "Game sound", new Vector3(0f, Centre, -0.1f)));
        }

        // The buttons, the round as everyone sees it and the best time. `whenChanged` runs on every copy each time the round
        // changes, for a late joiner too, once "running" and "round" are right. `whilePlaying` starts a frame's own steps.
        public static ControlOutput Rules(GraphWriter writer, string goal, params Unit[] whenChanged) => Rules(writer, goal, null, whenChanged);

        // `waits` is how many seconds late this copy calls the round lost, for a game whose limit moves while it is played.
        public static ControlOutput Rules(GraphWriter writer, string goal, ValueOutput waits, params Unit[] whenChanged)
        {
            Buttons(writer);
            Follow(writer, goal, whenChanged);
            FollowBest(writer);
            return Tick(writer, waits);
        }

        // For the copy that sees its own player finish. Runs once a round.
        public static void Win(GraphWriter writer, ControlOutput from)
        {
            var took = writer.Set("mark", Elapsed(writer));
            var better = writer.When(writer.Either(writer.IsMore(0.01f, writer.Get("best")), writer.IsMore(writer.Get("best"), writer.Get("mark"))));
            writer.Flow(writer.InOrder(from, writer.Set("done", true), took, Store(writer, "state", State(writer, Won, writer.Get("mark")))), better.enter);
            writer.Flow(better.ifTrue, Store(writer, "best", Milliseconds(writer, "", writer.Get("mark"))).inputTrigger);
        }

        // `sync` names the variable that holds the synced object.
        internal static ValueOutput Owns(GraphWriter writer, string sync) => writer.Call(typeof(BSSyncedObject), "_DoIOwn", System.Type.EmptyTypes, writer.Get(sync)).result;

        internal static InvokeMember TakeOwnership(GraphWriter writer, string sync) => writer.Call(typeof(BSSyncedObject), "_TakeOwnership", System.Type.EmptyTypes, writer.Get(sync));

        // Only for the copy whose body is free to move.
        internal static void PutBack(GraphWriter writer, ControlOutput from, ValueOutput body, ValueOutput spot) =>
            writer.InOrder(from, writer.Write(typeof(Rigidbody), "linearVelocity", body, Vector3.zero), writer.Write(typeof(Rigidbody), "angularVelocity", body, Vector3.zero),
                writer.Call(typeof(Rigidbody), "MovePosition", new[] { typeof(Vector3) }, body, spot), writer.Write(typeof(Transform), "position", writer.Read(typeof(Component), "transform", body), spot));

        public static ValueOutput Elapsed(GraphWriter writer)
        {
            // A device a moment behind the one that started reads a little less than nothing, never almost an hour.
            var since = writer.Plus(writer.Subtract(Now(writer), writer.Get("mark")), ClockSlack);
            return writer.Subtract(writer.Maths("Repeat", since, HourSeconds), ClockSlack);
        }

        public static ValueOutput Now(GraphWriter writer) =>
            writer.Times(writer.Call(typeof(SyncedClock), "Phase01", new[] { typeof(double) }, null, (double)HourSeconds).result, HourSeconds);

        static void Buttons(GraphWriter writer)
        {
            foreach (var button in new[] { "start", "reset" }) ControlParts.SinkWhenPressed(writer, button + "Button", button + "Cap");
            var onward = writer.Call(typeof(Random), "Range", new[] { typeof(int), typeof(int) }, null, 1, writer.Get("rounds")).result;
            var next = writer.Set("round", writer.Maths("Repeat", writer.Plus(writer.Get("round"), onward), writer.Get("rounds")));
            writer.InOrder(Pressed(writer, "startButton"), next, Store(writer, "state", State(writer, Running, Now(writer))));
            writer.InOrder(Pressed(writer, "resetButton"), Store(writer, "state", AtRest), Store(writer, "best", NoBest));
        }

        internal static ControlOutput Pressed(GraphWriter writer, string button)
        {
            var click = writer.Add(new OnClick());
            writer.Feed(writer.Get(button), click.banterPlayerEvents);
            return click.trigger;
        }

        static void Follow(GraphWriter writer, string goal, Unit[] whenChanged)
        {
            var (from, value) = Changed(writer, "state");
            ValueOutput Stands(string letter) => writer.Call(typeof(string), "StartsWith", new[] { typeof(string) }, value, letter).result;
            var words = writer.Choose(writer.Get("running"), goal, writer.Choose(writer.Get("won"), Joined(writer, "Done in ", writer.OneDecimal(writer.Get("mark"), " s")),
                writer.Choose(writer.Get("lost"), "Time's up. Press START to try again", "Press START")));
            var after = writer.InOrder(from, writer.Set("wasRunning", writer.Get("running")), writer.Set("running", Stands(Running)), writer.Set("won", Stands(Won)),
                writer.Set("lost", Stands(Lost)), writer.Set("round", writer.Subtract(Number(writer, Part(writer, value, 1, RoundBase.ToString().Length)), (float)RoundBase)),
                writer.Set("mark", writer.Times(Number(writer, writer.Call(typeof(string), "Substring", new[] { typeof(int) }, value, 1 + RoundBase.ToString().Length).result), 0.001f)),
                writer.Set("done", false), Resting.Begin(writer, Round), writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get("startGlow"), writer.Get("running")),
                Show(writer, "lineText", words), Show(writer, "timeText", writer.OneDecimal(writer.Choose(writer.Get("won"), writer.Subtract(writer.Get("limit"), writer.Get("mark")),
                    writer.Choose(writer.Get("lost"), 0f, writer.Get("limit"))), "")));
            Sounds(writer, writer.InOrder(after, whenChanged));
        }

        // Nothing for a player who arrives after it happened.
        static void Sounds(GraphWriter writer, ControlOutput from)
        {
            var started = writer.When(writer.Both(writer.Get("running"), writer.IsMore(JustStarted, Elapsed(writer))));
            var won = writer.When(writer.Both(writer.Get("won"), writer.Get("wasRunning")));
            var lost = writer.When(writer.Both(writer.Get("lost"), writer.Get("wasRunning")));
            writer.Flow(from, started.enter);
            Play(writer, started.ifTrue, WorldSound.GoBeep);
            writer.Flow(started.ifFalse, won.enter);
            Play(writer, won.ifTrue, WorldSound.GameWin);
            writer.Flow(won.ifFalse, lost.enter);
            Play(writer, lost.ifTrue, WorldSound.GameLose);
        }

        internal static ControlOutput Play(GraphWriter writer, ControlOutput from, WorldSound sound) => SoundGraphs.Play(writer, from, "gameSound", sound.Name, sound.Volume, 0f);

        static void FollowBest(GraphWriter writer)
        {
            var (from, value) = Changed(writer, "best");
            writer.InOrder(from, writer.Set("best", writer.Times(Number(writer, value), 0.001f)),
                Show(writer, "bestText", writer.Choose(writer.IsMore(writer.Get("best"), 0.01f), writer.OneDecimal(writer.Get("best"), ""), "-")));
        }

        // Every copy ends the round when its time is up, so it ends although whoever started it has left.
        static ControlOutput Tick(GraphWriter writer, ValueOutput waits)
        {
            var playing = Resting.FramesWhile(writer, Round, writer.Both(writer.Get("running"), writer.Not(writer.Get("done"))));
            var left = writer.Set("left", writer.Maths("Clamp", writer.Subtract(writer.Get("limit"), Elapsed(writer)), 0f, writer.Get("limit")));
            var over = writer.When(waits == null ? writer.Not(writer.IsMore(writer.Get("left"), 0f)) : writer.IsMore(writer.Subtract(Elapsed(writer), waits), writer.Get("limit")));
            writer.Flow(writer.InOrder(playing, left, Show(writer, "timeText", writer.OneDecimal(writer.Get("left"), ""))), over.enter);
            writer.InOrder(over.ifTrue, writer.Set("done", true), Store(writer, "state", State(writer, Lost, writer.Get("limit"))));

            var whole = writer.Maths("Ceil", writer.Get("left"));
            var beeps = writer.When(writer.Both(writer.IsMore(LastSeconds + 0.5f, whole), writer.Not(writer.IsSame(whole, writer.Get("lastLeft")))));
            var onward = writer.Set("lastLeft", whole);
            writer.Flow(over.ifFalse, beeps.enter);
            writer.Flow(Play(writer, beeps.ifTrue, WorldSound.CountBeep), onward.assign);
            writer.Flow(beeps.ifFalse, onward.assign);
            return onward.assigned;
        }

        internal static ValueOutput State(GraphWriter writer, string letter, ValueOutput seconds) =>
            Joined(writer, writer.Reading(letter, writer.Plus(writer.Get("round"), (float)RoundBase), ""), Milliseconds(writer, "", seconds));

        internal static ValueOutput Milliseconds(GraphWriter writer, string before, ValueOutput seconds) => writer.Reading(before, writer.Times(seconds, 1000f), "");

        internal static ValueOutput Joined(GraphWriter writer, object first, object second) =>
            writer.Call(typeof(string), "Concat", new[] { typeof(string), typeof(string) }, null, first, second).result;

        internal static ValueOutput Part(GraphWriter writer, ValueOutput words, int from, int length) =>
            writer.Call(typeof(string), "Substring", new[] { typeof(int), typeof(int) }, words, from, length).result;

        internal static ValueOutput Number(GraphWriter writer, ValueOutput words)
        {
            var number = writer.Add(new ParseStringInvariant());
            writer.Feed(words, number.stringInput);
            return number.floatOutput;
        }

        // For this player alone, until the round changes.
        public static SetMember Say(GraphWriter writer, object words) => Show(writer, "lineText", words);

        internal static SetMember Show(GraphWriter writer, string text, object words) => writer.Write(typeof(TMP_Text), "text", writer.Get(text), words);

        static ValueOutput Path(GraphWriter writer, object key) => Joined(writer, writer.Get("game"), key);

        internal static SetSpaceStateValue Store(GraphWriter writer, object key, object value) => StoreAt(writer, Path(writer, key), value);

        internal static SetSpaceStateValue StoreAt(GraphWriter writer, ValueOutput path, object value)
        {
            var store = writer.Add(new SetSpaceStateValue());
            writer.Feed(path, store.path);
            writer.Feed(value, store.value);
            return store;
        }

        // A room deletes a value before it writes the next, and tells of both: only the new value counts.
        internal static (ControlOutput From, ValueOutput Value) Changed(GraphWriter writer, string key) => ChangedAt(writer, Path(writer, key));

        // An empty path hears every value.
        internal static (ControlOutput From, ValueOutput Value) ChangedAt(GraphWriter writer, object path)
        {
            var changed = writer.Add(new OnSpaceStateValueChanged());
            writer.Feed(path, changed.path);
            var gone = writer.When(changed.deleted);
            writer.Flow(changed.trigger, gone.enter);
            return (gone.ifFalse, changed.value);
        }
    }
}
