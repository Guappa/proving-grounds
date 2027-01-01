using System.Collections.Generic;
using System.Linq;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 11: a grid of rooms whose walls all look alike. START puts some on a layer that stops the player's body and the rest on
    // one it passes, so the only way to find the way is to try. At rest every wall lets people through, so nobody is shut in.
    public static class GhostMaze
    {
        const string RootName = "GhostMaze";
        const int Across = 7, Deep = 5, Rounds = 12, ShortestWay = 12, LongestWay = 20;
        const int EntryCell = Across / 2, GoalCell = (Deep - 1) * Across + Across / 2;
        const float Cell = 2f, Thick = 0.12f, WallTop = 2.36f, LidHeight = 2.6f, Limit = 90f;
        const int SolidLayer = 13, GhostLayer = 5, InvisibleLayer = 21;
        const char Open = '1', Shut = '0';
        // Its corner beside the way in; deeper cells lie further south, and cells count from the east.
        static readonly Vector3 Corner = new Vector3(-17f, 0f, -34.5f);
        static readonly Vector3 BoardSpot = new Vector3(3f, 0f, -0.35f);

        readonly struct Wall
        {
            public readonly int From, To;
            public readonly Vector3 Middle;
            public readonly bool AlongDepth;
            public Wall(int from, int to, Vector3 middle, bool alongDepth) { From = from; To = to; Middle = middle; AlongDepth = alongDepth; }
        }

        [MenuItem("Tools/Test Field/Experiments/Build Ghost Maze")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.SetPositionAndRotation(Corner, Quaternion.Euler(0f, 180f, 0f));
            WorldSound.ImportAll();
            var inner = InnerWalls();
            var outer = OuterWalls();
            // The goal's way out is shut only while a round runs.
            var changing = inner.Concat(outer.Where(wall => wall.From == GoalCell)).ToArray();
            ExperimentParts.Part(root, "GhostMazeWalls", Look(inner.Concat(outer)), FacilityBuilder.MetalMaterial(), true);
            foreach (var wall in outer.Where(wall => wall.From != GoalCell)) Solid(root, "Outer wall", wall, SolidLayer);
            var solids = changing.Select((wall, index) => Solid(root, $"Wall {index + 1}", wall, GhostLayer)).ToList();
            Lid(root);
            Goal(root);

            // Not over the way in, and read by whoever walks up to it from the room's door.
            var board = TimedGame.Place(root, BoardSpot, 0f, "GHOST MAZE", "Some walls stop you, some only look solid.\nGet from the way in to the amber goal in time.",
                "SHOWS: layers. A solid wall is on UserLayer9, which stops your body. A ghost wall is on UI, which lets it pass. START moves them between the two.");
            var holder = ExperimentParts.Child(root, "Maze", Vector3.zero);
            var variables = ExperimentParts.Run(holder, Graph());
            TimedGame.Tell(variables, "maze", board, Limit, Rounds);
            variables.Set("walls", solids);
            variables.Set("mazes", Enumerable.Range(0, Rounds).Select(round => Maze(round, changing)).ToList());
            variables.Set("maze", "");
            variables.Set("entered", false);
            foreach (var number in new[] { "cell", "lastCell" }) variables.Set(number, -1f);
            variables.Set("spot", Vector3.zero);
            SoundGraphs.GiveTakes(variables, "passes", WorldSound.GhostPass);
            variables.Set("passSound", WorldSound.GhostPass.SourceOn(root, "Pass sound", Vector3.up));
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Ghost Maze")]
        public static void Refresh() => Graph();

        static Vector3 Middle(int cell) => new Vector3((cell % Across + 0.5f) * Cell, 0f, (cell / Across + 0.5f) * Cell);

        static List<Wall> InnerWalls()
        {
            var walls = new List<Wall>();
            for (var cell = 0; cell < Across * Deep; cell++)
            {
                if (cell % Across < Across - 1) walls.Add(new Wall(cell, cell + 1, Middle(cell) + Vector3.right * (Cell / 2f), true));
                if (cell / Across < Deep - 1) walls.Add(new Wall(cell, cell + Across, Middle(cell) + Vector3.forward * (Cell / 2f), false));
            }
            return walls;
        }

        static List<Wall> OuterWalls()
        {
            var walls = new List<Wall>();
            for (var cell = 0; cell < Across * Deep; cell++)
            {
                if (cell % Across == 0) walls.Add(new Wall(cell, -1, Middle(cell) + Vector3.left * (Cell / 2f), true));
                if (cell % Across == Across - 1) walls.Add(new Wall(cell, -1, Middle(cell) + Vector3.right * (Cell / 2f), true));
                if (cell / Across == 0 && cell != EntryCell) walls.Add(new Wall(cell, -1, Middle(cell) + Vector3.back * (Cell / 2f), false));
                if (cell / Across == Deep - 1) walls.Add(new Wall(cell, -1, Middle(cell) + Vector3.forward * (Cell / 2f), false));
            }
            return walls;
        }

        // One letter a wall. Walls open one by one until every cell can be reached one way only, tried again until the way to the
        // goal is neither short nor endless.
        static string Maze(int round, IReadOnlyList<Wall> walls)
        {
            var random = new System.Random(round);
            while (true)
            {
                var group = Enumerable.Range(0, Across * Deep).ToArray();
                var open = new HashSet<int>();
                foreach (var index in Enumerable.Range(0, walls.Count).OrderBy(_ => random.Next()).ToArray())
                {
                    var wall = walls[index];
                    if (wall.To < 0 || group[wall.From] == group[wall.To]) continue;
                    var (kept, joined) = (group[wall.From], group[wall.To]);
                    for (var cell = 0; cell < group.Length; cell++) if (group[cell] == joined) group[cell] = kept;
                    open.Add(index);
                }
                var steps = StepsToGoal(walls, open);
                if (steps >= ShortestWay && steps <= LongestWay) return string.Concat(walls.Select((_, index) => open.Contains(index) ? Open : Shut));
            }
        }

        static int StepsToGoal(IReadOnlyList<Wall> walls, HashSet<int> open)
        {
            var steps = new Dictionary<int, int> { [EntryCell] = 0 };
            var next = new Queue<int>(steps.Keys);
            while (next.Count > 0)
            {
                var cell = next.Dequeue();
                foreach (var wall in open.Select(index => walls[index]).Where(wall => wall.From == cell || wall.To == cell))
                {
                    var beyond = wall.From == cell ? wall.To : wall.From;
                    if (steps.ContainsKey(beyond)) continue;
                    steps[beyond] = steps[cell] + 1;
                    next.Enqueue(beyond);
                }
            }
            return steps[GoalCell];
        }

        // Closed to the waist and barred above, so nobody feels shut in and everyone sees the goal.
        static MeshDraft Look(IEnumerable<Wall> walls)
        {
            const float panelTop = 1.1f, panelThick = 0.05f, rail = 0.05f, railThick = 0.07f, bar = 0.026f, postTop = WallTop + 0.03f, sunk = 0.01f;
            const int bars = 5;
            Rect white = ControlMeshes.Paint("wallPanel"), dark = ControlMeshes.Paint("steelDark"), light = ControlMeshes.Paint("steelLight");
            var draft = new MeshDraft();
            draft.StartMetal();
            var length = Cell - Thick + 2f * sunk;
            foreach (var wall in walls)
            {
                draft.Placement = Matrix4x4.TRS(wall.Middle, Quaternion.Euler(0f, wall.AlongDepth ? 90f : 0f, 0f), Vector3.one);
                draft.Box(new Vector3(0f, panelTop / 2f, 0f), new Vector3(length, panelTop, panelThick), (_, __) => white);
                draft.Box(new Vector3(0f, panelTop + rail / 2f - 0.004f, 0f), new Vector3(length, rail, railThick), (_, __) => dark);
                draft.Box(new Vector3(0f, WallTop - rail / 2f, 0f), new Vector3(length, rail, railThick), (_, __) => dark);
                for (var index = 1; index <= bars; index++)
                    draft.Box(new Vector3(-length / 2f + index * length / (bars + 1), (panelTop + WallTop) / 2f, 0f), new Vector3(bar, WallTop - panelTop - rail, bar), (_, __) => light);
            }
            draft.Placement = Matrix4x4.identity;
            for (var x = 0; x <= Across; x++)
                for (var z = 0; z <= Deep; z++)
                    draft.ChamferedBox(new Vector3(x * Cell, postTop / 2f, z * Cell), new Vector3(Thick, postTop, Thick), 0.008f, (_, __) => dark);
            return draft;
        }

        static GameObject Solid(Transform root, string name, Wall wall, int layer)
        {
            var solid = ExperimentParts.Child(root, name, wall.Middle + Vector3.up * (WallTop / 2f), wall.AlongDepth ? 90f : 0f);
            solid.layer = layer;
            solid.AddComponent<BoxCollider>().size = new Vector3(Cell, WallTop, Thick);
            return solid;
        }

        // Stops a teleport over the top.
        static void Lid(Transform root) =>
            ExperimentParts.Solid(root, "Lid", new Vector3(Across * Cell / 2f, LidHeight + 0.05f, Deep * Cell / 2f), new Vector3(Across * Cell, 0.1f, Deep * Cell), InvisibleLayer);

        static void Goal(Transform root)
        {
            const float size = 1.3f, lift = 0.012f;
            var goal = ExperimentParts.Child(root, "Goal", Middle(GoalCell)).transform;
            var amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(Vector3.up * (lift / 2f), new Vector3(size, lift, size), 0.004f, (_, __) => amber);
            // A sign over its far wall, so it is found from any cell.
            const float signWide = 1.2f, signTall = 0.36f, signThick = 0.05f, signFoot = WallTop + 0.1f, stem = 0.04f, far = Cell / 2f;
            foreach (var side in new[] { -1f, 1f })
                draft.Box(new Vector3(side * signWide * 0.36f, (WallTop + signFoot) / 2f, far), new Vector3(stem, signFoot - WallTop + 0.02f, stem), (_, __) => ControlMeshes.Paint("steelDark"));
            draft.ChamferedBox(new Vector3(0f, signFoot + signTall / 2f, far), new Vector3(signWide, signTall, signThick), 0.006f, (_, __) => amber);
            ExperimentParts.Words(goal, "Sign", "GOAL", 2.6f, ExperimentParts.Slate, new Vector3(0f, signFoot + signTall / 2f, far - signThick / 2f - 0.003f), new Vector2(signWide, signTall), TMPro.TextAlignmentOptions.Center);
            var words = ExperimentParts.Words(goal, "Words", "GOAL", 3.4f, ExperimentParts.Slate, new Vector3(0f, lift + 0.002f, 0f), new Vector2(size, 0.5f), TMPro.TextAlignmentOptions.Center);
            words.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ExperimentParts.Part(goal, "GhostMazeGoal", draft, FacilityBuilder.MetalMaterial(), true);
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/GhostMaze.asset");
            var (first, last) = MoveWalls(writer);
            var playing = TimedGame.Rules(writer, "Walk into the walls to find the way", writer.Set("entered", false), first, last);
            Walk(writer, playing);
            return writer.Save();
        }

        static (Unit First, Unit Last) MoveWalls(GraphWriter writer)
        {
            var maze = writer.Set("maze", writer.Item(writer.Get("mazes"), writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Get("round")).result));
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("walls"), each.collection);
            var letter = writer.Call(typeof(string), "Substring", new[] { typeof(int), typeof(int) }, writer.Get("maze"), each.currentIndex, 1).result;
            var shut = writer.Both(writer.Get("running"), writer.Call(typeof(string), "Equals", new[] { typeof(string), typeof(string) }, null, letter, Shut.ToString()).result);
            writer.Flow(each.body, writer.Write(typeof(GameObject), "layer", each.currentItem, writer.Choose(shut, SolidLayer, GhostLayer)).assign);
            return (maze, each);
        }

        // Each player's own copy feels which cell they stand in. Only a way that began at the way in counts.
        static void Walk(GraphWriter writer, ControlOutput playing)
        {
            var head = writer.Add(new GetLocalUserState()).userPosition;
            var spot = writer.Set("spot", writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, writer.Read(typeof(GameObject), "transform", writer.Add(new This()).self), head).result);
            var column = writer.Maths("Floor", writer.Times(writer.Read(typeof(Vector3), "x", writer.Get("spot")), 1f / Cell));
            var row = writer.Maths("Floor", writer.Times(writer.Read(typeof(Vector3), "z", writer.Get("spot")), 1f / Cell));
            ValueOutput Within(ValueOutput number, int count) => writer.Both(writer.IsMore(number, -0.5f), writer.IsMore(count - 0.5f, number));
            var inside = writer.Both(Within(column, Across), Within(row, Deep));
            var cell = writer.Set("cell", writer.Choose(inside, writer.Plus(column, writer.Times(row, Across)), -1f));
            var entered = writer.Set("entered", writer.Either(writer.Get("entered"), writer.IsSame(writer.Get("cell"), (float)EntryCell)));

            var passed = writer.When(writer.Both(writer.Both(writer.IsMore(writer.Get("cell"), -0.5f), writer.IsMore(writer.Get("lastCell"), -0.5f)),
                writer.Not(writer.IsSame(writer.Get("cell"), writer.Get("lastCell")))));
            writer.Flow(writer.InOrder(playing, spot, cell, entered), passed.enter);
            var remember = writer.Set("lastCell", writer.Get("cell"));
            writer.Flow(SoundGraphs.Play(writer, writer.InOrder(passed.ifTrue, writer.Write(typeof(Transform), "position", SoundGraphs.TransformOf(writer, "passSound"), head)),
                "passSound", "passes", WorldSound.GhostPass.Volume), remember.assign);
            writer.Flow(passed.ifFalse, remember.assign);

            var home = writer.When(writer.Both(writer.Get("entered"), writer.IsSame(writer.Get("cell"), (float)GoalCell)));
            writer.Flow(remember.assigned, home.enter);
            TimedGame.Win(writer, home.ifTrue);
        }
    }
}
