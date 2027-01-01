using System.Linq;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // Gates passed in order, for a TimedGame. Each player's own copy judges its own player and lights that player's next gate.
    public static class CourseGates
    {
        const float Post = 0.09f, Header = 0.42f, Depth = 0.5f, FeetBelow = 0.4f, GlowWidth = 0.05f;

        public readonly struct Gate
        {
            public readonly string Name, Hint;
            public readonly Vector3 Spot;
            public readonly float Turn;
            // `turn` faces the words at whoever comes; `hint` tells the way to this gate.
            public Gate(string name, string hint, Vector3 spot, float turn) { Name = name; Hint = hint; Spot = spot; Turn = turn; }
        }

        internal static Material Glowing() => ExperimentParts.MaterialOnce("GateGlow", "Universal Render Pipeline/Unlit", made => made.SetColor("_BaseColor", ExperimentParts.Amber));

        // `mesh` names the arch, as two courses may want two widths.
        public static void Place(Transform root, VariableDeclarations variables, string mesh, float halfWidth, float height, params Gate[] gates)
        {
            var glowing = Glowing();
            var made = gates.Select((gate, index) =>
            {
                var arch = ExperimentParts.Child(root, $"Gate {index + 1}", gate.Spot, gate.Turn).transform;
                ExperimentParts.Part(arch, mesh, Arch(halfWidth, height), FacilityBuilder.MetalMaterial(), true);
                PostsAndName(arch, gate.Name, halfWidth, height);
                var glow = ExperimentParts.Part(arch, mesh + "Glow", Glow(halfWidth, height), glowing, false);
                glow.name = "Glow";
                glow.SetActive(false);
                return (arch, glow);
            }).ToArray();
            variables.Set("gates", made.Select(item => item.arch).ToList());
            variables.Set("glows", made.Select(item => item.glow).ToList());
            variables.Set("hints", gates.Select(gate => gate.Hint).ToList());
            variables.Set("gateHalfWidth", halfWidth);
            variables.Set("gateHeight", height + 1f);
            variables.Set("next", 0f);
            variables.Set("atGate", Vector3.zero);
            SoundGraphs.GiveTakes(variables, "chimes", WorldSound.GateChime);
            variables.Set("chime", WorldSound.GateChime.SourceOn(root, "Gate chime", Vector3.up));
        }

        internal static void PostsAndName(Transform arch, string words, float halfWidth, float height)
        {
            foreach (var side in new[] { -1f, 1f })
                ExperimentParts.Solid(arch, "Post", new Vector3(side * (halfWidth + Post / 2f), height / 2f, 0f), new Vector3(Post, height, Post));
            foreach (var (name, turn, depth) in new[] { ("Name", 0f, -1f), ("Name behind", 180f, 1f) })
                ExperimentParts.Words(arch, name, words, 2.4f, ExperimentParts.OffWhite, new Vector3(0f, height + Header / 2f, depth * (Post / 2f + 0.002f)),
                    new Vector2(2f * halfWidth, Header - 0.08f), TextAlignmentOptions.Center).transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        }

        // The steps that light the first gate, or none, each time the round changes. Hand them to TimedGame.Rules.
        public static Unit[] StartAgain(GraphWriter writer) => new Unit[]
        {
            Light(writer, false), writer.Set("next", 0f), Light(writer, writer.Get("running")),
        };

        // Counts only a player who rides one of the `count` in `rides`, whose own graph says so, so nobody wins on foot.
        public static ControlOutput WhileRiding(GraphWriter writer, ControlOutput playing, int count)
        {
            var rides = writer.When(Enumerable.Range(0, count).Select(index => writer.GetFrom(writer.Item(writer.Get("rides"), index), "riding")).Aggregate((one, other) => writer.Either(one, other)));
            writer.Flow(playing, rides.enter);
            return rides.ifTrue;
        }

        // Runs after `playing`, and wins the round for the player who is through the last gate.
        public static ControlOutput Judge(GraphWriter writer, ControlOutput playing)
        {
            var gate = Next(writer, "gates");
            var spot = writer.Set("atGate", writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, gate, Head(writer)).result);
            ValueOutput Along(string axis) => writer.Read(typeof(Vector3), axis, writer.Get("atGate"));
            var through = writer.When(writer.Both(writer.Both(writer.IsMore(writer.Get("gateHalfWidth"), writer.Maths("Abs", Along("x"))), writer.IsMore(Depth, writer.Maths("Abs", Along("z")))),
                writer.Both(writer.IsMore(Along("y"), FeetBelow), writer.IsMore(writer.Get("gateHeight"), Along("y")))));
            writer.Flow(writer.InOrder(playing, spot), through.enter);

            var count = writer.Add(new CountItems());
            writer.Feed(writer.Get("gates"), count.collection);
            var heard = SoundGraphs.Play(writer, writer.InOrder(through.ifTrue, writer.Write(typeof(Transform), "position", SoundGraphs.TransformOf(writer, "chime"), Head(writer)), Light(writer, false),
                writer.Set("next", writer.Plus(writer.Get("next"), 1f))), "chime", "chimes", WorldSound.GateChime.Volume, 0f);
            var home = writer.When(writer.IsMore(writer.Plus(writer.Get("next"), 0.5f), count.count));
            writer.Flow(heard, home.enter);
            TimedGame.Win(writer, writer.InOrder(home.ifTrue, writer.Set("next", 0f)));
            writer.InOrder(home.ifFalse, Light(writer, true), TimedGame.Say(writer, Next(writer, "hints")));
            return through.ifFalse;
        }

        public static ValueOutput Head(GraphWriter writer) => writer.Add(new GetLocalUserState()).userPosition;

        static ValueOutput Next(GraphWriter writer, string list) =>
            writer.Item(writer.Get(list), writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Get("next")).result);

        static InvokeMember Light(GraphWriter writer, object on) => writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, Next(writer, "glows"), on);

        internal static MeshDraft Arch(float halfWidth, float height)
        {
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel");
            const float bevel = 0.008f, frame = 0.02f;
            var draft = new MeshDraft();
            draft.StartMetal();
            foreach (var side in new[] { -1f, 1f })
            {
                draft.ChamferedBox(new Vector3(side * (halfWidth + Post / 2f), height / 2f, 0f), new Vector3(Post, height + 2f * bevel, Post), bevel, (_, __) => dark);
                draft.ChamferedBox(new Vector3(side * (halfWidth + Post / 2f), 0.012f, 0f), new Vector3(Post + 0.12f, 0.024f, Post + 0.2f), 0.004f, (_, __) => dark);
            }
            draft.ChamferedBox(new Vector3(0f, height + Header / 2f, 0f), new Vector3(2f * (halfWidth + Post) + 2f * frame, Header + 2f * frame, Post - 0.02f), bevel, (_, __) => white);
            draft.ChamferedBox(new Vector3(0f, height + Header / 2f, 0f), new Vector3(2f * (halfWidth + Post) - 0.02f, Header - 0.02f, Post), 0.004f, (_, __) => dark);
            return draft;
        }

        // Inside the arch, so it is seen from both sides.
        static MeshDraft Glow(float halfWidth, float height)
        {
            var draft = new MeshDraft();
            foreach (var side in new[] { -1f, 1f })
                draft.Box(new Vector3(side * (halfWidth - 0.008f), height / 2f, 0f), new Vector3(0.02f, height - 0.06f, GlowWidth), (_, __) => new Rect(0f, 0f, 1f, 1f));
            draft.Box(new Vector3(0f, height - 0.036f, 0f), new Vector3(2f * halfWidth - 0.04f, 0.02f, GlowWidth), (_, __) => new Rect(0f, 0f, 1f, 1f));
            return draft;
        }
    }
}
