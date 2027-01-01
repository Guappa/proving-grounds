using System.Collections.Generic;
using System.Linq;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 04: a course along three walls, through three Settings Zones. Every fall lands on the floor, from where the way on is open,
    // and the rope is never the only way over the gap: the app keeps it off until a player switches it on.
    public static class MoonRun
    {
        const string RootName = "MoonRun";
        const float Limit = 90f, SouthLane = -6.8f, WestLane = -9.95f, NorthLane = 7f, NearMetres = 25f;
        const float Deck = 1.5f, DeckWidth = 2.6f, FirstDeckFrom = -6f, FirstDeckTo = -4f, LastDeckFrom = 2.6f, LastDeckTo = 6.2f, RampFrom = -10.2f, RampTo = 10.4f;
        const float PadAlong = -4f, PadLength = 1.4f, PadWidth = 1.8f, BeamHeight = 5.4f, TrussHeight = 6.95f;
        const float Pull = 2.2f, FastWalk = 6f, FastSeconds = 2.5f;
        static readonly Vector3 Spot = new Vector3(-24f, 0f, 57f);
        static readonly Bounds LowPull = new Bounds(new Vector3(-2.6f, 3.9f, SouthLane), new Vector3(13.6f, 7.8f, 4.6f));
        static readonly Bounds Rope = new Bounds(new Vector3(-0.9f, 3.9f, NorthLane), new Vector3(12.6f, 7.8f, 5.6f));
        static readonly Bounds Pad = new Bounds(new Vector3(WestLane, 1.2f, PadAlong), new Vector3(PadWidth, 2.4f, PadLength));

        // How far along, how high and how wide: only a jump under the low pull reaches the next one.
        static readonly (float Along, float Top, float Radius)[] Drums = { (2.2f, 0.8f, 1.05f), (-1.6f, 1.5f, 1.05f), (-5.4f, 2.1f, 1.45f) };

        const float DrumRecess = 0.05f;

        [MenuItem("Tools/Test Field/Experiments/Build Moon Run")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.position = Spot;
            WorldSound.ImportAll();
            ExperimentParts.Part(root, "MoonCourse", Course(), FacilityBuilder.MetalMaterial(), true);
            FloorPaint.Lay(root, "MoonArrows", Arrows());
            ShadeLowestDrum(root);
            Solids(root);
            Zone(root, "Low gravity", LowPull, BSZoneTracker.Applies.WhileInside, ("physics_gravity", Pull), ("enable_teleport", 0f));
            Zone(root, "Speed pad", Pad, BSZoneTracker.Applies.ForATime, ("physics_move_speed", FastWalk), ("physics_move_acceleration", 12f));
            Zone(root, "Grapple", Rope, BSZoneTracker.Applies.WhileInside, ("enable_spider_man", 1f), ("enable_teleport", 0f));
            Floor(root, "LOW GRAVITY", new Vector3(3.85f, 0.015f, SouthLane), 270f);
            Floor(root, "SPEED PAD", new Vector3(WestLane, 0.029f, PadAlong), 0f);
            Floor(root, "GRAPPLE", new Vector3(FirstDeckFrom + 1.25f, Deck + 0.006f, NorthLane), 90f);
            Floor(root, "Trigger fires, grip reels in. PC: Q or E", new Vector3(FirstDeckFrom + 0.7f, Deck + 0.006f, NorthLane), 90f, 1.3f);

            var board = TimedGame.Place(root, new Vector3(3.6f, 0f, 0f), ExperimentParts.FacingWestAreaEntrance, "MOON RUN", "Go through gates 1 to 4 before the time is up.\nNo rope at the gap? Walk round to the ramp behind it.",
                "SHOWS: Settings Zones. Each part of the course changes gravity, speed or the grapple, with no script. The grapple works once you turn it on in your own settings.");
            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Game", Vector3.zero), Graph());
            TimedGame.Tell(variables, "moon", board, Limit, 2);
            CourseGates.Place(root, variables, "MoonGate", 1f, 2.3f,
                new CourseGates.Gate("1  START", "Go through gate 1", new Vector3(5.4f, 0f, SouthLane), 270f),
                new CourseGates.Gate("2  TOP", "Jump up the drums to gate 2", new Vector3(Drums[2].Along, Drums[2].Top, SouthLane), 270f),
                new CourseGates.Gate("3  SPEED", "Over the speed pad to gate 3", new Vector3(WestLane, 0f, 3.6f), 0f),
                new CourseGates.Gate("4  FINISH", "Up the ramp and over the gap to gate 4", new Vector3(LastDeckFrom + 0.7f, Deck, NorthLane), 90f));
            foreach (var place in new[] { ("moonPlace", LowPull), ("padPlace", Pad) }) variables.Set(place.Item1, ExperimentParts.Child(root, place.Item1, place.Item2.center).transform);
            variables.Set("onPad", false);
            variables.Set("wasOnPad", false);
            variables.Set("moonAir", WorldSound.MoonAir.SourceOn(root, "Moon air", LowPull.center));
            variables.Set("moonLoud", 0f);
            SoundGraphs.GiveTakes(variables, "pads", WorldSound.SpeedPad);
            variables.Set("padSound", WorldSound.SpeedPad.SourceOn(root, "Speed pad sound", Pad.center));
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Moon Run")]
        public static void Refresh() => Graph();

        // The light map leaves pale flecks on the floor along this drum's foot.
        static void ShadeLowestDrum(Transform root)
        {
            var lowest = Drums[0];
            ShadowCards.StampRound(root, "MoonDrumShadow", lowest.Radius - DrumRecess, new[] { Matrix4x4.Translate(new Vector3(lowest.Along, 0f, SouthLane)) });
        }

        // On the room's own amber line, from the pad toward gate 3.
        static MeshDraft Arrows()
        {
            var draft = new MeshDraft();
            for (var arrow = 0; arrow < 5; arrow++) FloorPaint.Chevron(draft, new Vector3(WestLane, 0f, PadAlong + 1.6f + arrow * 1.05f), 0f);
            return draft;
        }

        static MeshDraft Course()
        {
            Rect white = ControlMeshes.Paint("wallPanel"), light = ControlMeshes.Paint("steelLight"), dark = ControlMeshes.Paint("steelDark"), amber = ControlMeshes.Paint("amber");
            const float bevel = 0.01f, line = 0.05f, proud = 0.003f, foot = 0.1f, sink = 0.004f;
            var draft = new MeshDraft();
            draft.StartMetal();
            foreach (var drum in Drums) Drum(drum.Along, drum.Top, drum.Radius);
            draft.ChamferedBox(new Vector3(WestLane, 0.012f, PadAlong), new Vector3(PadWidth, 0.024f, PadLength), 0.006f, (_, __) => dark);
            foreach (var side in new[] { -1f, 1f })
                draft.ChamferedBox(new Vector3(WestLane + side * (PadWidth / 2f - 0.06f), 0.025f, PadAlong), new Vector3(line, 0.006f, PadLength - 0.1f), 0.001f, (_, __) => amber);

            Platform(FirstDeckFrom, FirstDeckTo);
            Platform(LastDeckFrom, LastDeckTo);
            Ramp(RampFrom, FirstDeckFrom);
            Ramp(RampTo, LastDeckTo);
            Edge(FirstDeckTo - line);
            Edge(LastDeckFrom + line);

            draft.ChamferedBox(new Vector3(0f, BeamHeight, NorthLane), new Vector3(0.5f, 0.24f, 2.2f), bevel, (_, __) => amber);
            foreach (var side in new[] { -1f, 1f })
                draft.ChamferedBox(new Vector3(0f, (BeamHeight + TrussHeight) / 2f, NorthLane + side * 0.8f), new Vector3(0.06f, TrussHeight - BeamHeight, 0.06f), 0.004f, (_, __) => dark);
            return draft;

            void Drum(float along, float top, float radius)
            {
                draft.Placement = Matrix4x4.Translate(new Vector3(along, 0f, SouthLane));
                const float lip = 0.03f;
                draft.Turned(new[] { new Vector2(radius - DrumRecess, 0f), new Vector2(radius - DrumRecess, foot + sink) }, 48, dark);
                draft.Turned(new[] { new Vector2(radius - DrumRecess, foot), new Vector2(radius, foot), new Vector2(radius, top - lip) }, 48, white);
                draft.Turned(new[] { new Vector2(radius, top - lip), new Vector2(radius - lip, top) }, 48, amber);
                draft.Turned(new[] { new Vector2(radius - lip, top), new Vector2(0f, top) }, 48, light);
                draft.Placement = Matrix4x4.identity;
            }

            void Platform(float from, float to)
            {
                var middle = new Vector3((from + to) / 2f, 0f, NorthLane);
                draft.Box(middle + Vector3.up * foot / 2f, new Vector3(to - from - 0.08f, foot + 2f * sink, DeckWidth - 0.1f), (_, __) => dark);
                draft.ChamferedBox(middle + Vector3.up * (foot + Deck) / 2f, new Vector3(to - from, Deck - foot, DeckWidth), bevel, (_, __) => white);
                draft.ChamferedBox(middle + Vector3.up * Deck, new Vector3(to - from - 0.06f, 2f * proud, DeckWidth - 0.06f), 0.001f, (_, __) => light);
            }

            void Ramp(float low, float high)
            {
                var length = Mathf.Abs(high - low);
                draft.Placement = Matrix4x4.TRS(new Vector3(high, 0f, NorthLane), Quaternion.Euler(0f, high > low ? 90f : -90f, 0f), Vector3.one);
                draft.Folded(new[] { new Vector2(-length, 0f), new Vector2(-length, 0.02f), new Vector2(sink, Deck), new Vector2(sink, 0f) }, DeckWidth - 0.02f, 0.006f, light);
                draft.Placement = Matrix4x4.identity;
            }

            void Edge(float along) =>
                draft.ChamferedBox(new Vector3(along, Deck + proud, NorthLane), new Vector3(line, 2f * proud, DeckWidth - 0.1f), 0.001f, (_, __) => amber);
        }

        static void Solids(Transform root)
        {
            // Four crossed boxes make a flat top with eight corners on the drum's edge, as a mesh would catch feet.
            const float half = 22.5f * Mathf.Deg2Rad;
            foreach (var drum in Drums)
                for (var turn = 0; turn < 4; turn++)
                    ExperimentParts.Walkable(root, "Drum", new Vector3(drum.Along, drum.Top / 2f, SouthLane),
                        new Vector3(2f * drum.Radius * Mathf.Cos(half), drum.Top, 2f * drum.Radius * Mathf.Sin(half)), Quaternion.Euler(0f, turn * 45f, 0f));
            foreach (var (from, to) in new[] { (FirstDeckFrom, FirstDeckTo), (LastDeckFrom, LastDeckTo) })
                ExperimentParts.Walkable(root, "Deck", new Vector3((from + to) / 2f, Deck / 2f, NorthLane), new Vector3(to - from, Deck, DeckWidth), Quaternion.identity);
            ExperimentParts.WalkableSlope(root, "Ramp up", new Vector3(RampFrom, 0.02f, NorthLane), new Vector3(FirstDeckFrom, Deck, NorthLane), DeckWidth);
            ExperimentParts.WalkableSlope(root, "Ramp behind", new Vector3(RampTo, 0.02f, NorthLane), new Vector3(LastDeckTo, Deck, NorthLane), DeckWidth);
            ExperimentParts.Walkable(root, "Grapple beam", new Vector3(0f, BeamHeight, NorthLane), new Vector3(0.5f, 0.24f, 2.2f), Quaternion.identity);
        }

        internal static void Zone(Transform root, string name, Bounds place, BSZoneTracker.Applies applies, params (string Key, float Value)[] changes)
        {
            var zone = new SerializedObject(ExperimentParts.Child(root, name + " zone", place.center).AddComponent<BSSettingsZone>());
            zone.FindProperty("size").vector3Value = place.size;
            zone.FindProperty("applies").intValue = (int)applies;
            zone.FindProperty("seconds").floatValue = FastSeconds;
            var list = zone.FindProperty("changes");
            list.arraySize = changes.Length;
            for (var index = 0; index < changes.Length; index++)
            {
                list.GetArrayElementAtIndex(index).FindPropertyRelative("key").stringValue = changes[index].Key;
                list.GetArrayElementAtIndex(index).FindPropertyRelative("value").floatValue = changes[index].Value;
            }
            zone.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Floor(Transform root, string words, Vector3 spot, float turn, float size = 2.6f) =>
            ExperimentParts.Words(root, words, words, size, ExperimentParts.Amber, spot, new Vector2(2.4f, 0.5f), TextAlignmentOptions.Center).transform.localRotation = Quaternion.Euler(90f, turn, 0f);

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/MoonRun.asset");
            CourseGates.Judge(writer, TimedGame.Rules(writer, "Go through gate 1", CourseGates.StartAgain(writer)));
            Hear(writer);
            return writer.Save();
        }

        // The zones raise no events of their own, so the graph looks for its own player's head in the same boxes.
        static void Hear(GraphWriter writer)
        {
            var air = SoundGraphs.Ease(writer, "moonLoud", writer.Choose(IsIn(writer, "moonPlace", LowPull.extents), WorldSound.MoonAir.Volume, 0f), 0.4f);
            var stepsOn = writer.When(writer.Both(writer.Get("onPad"), writer.Not(writer.Get("wasOnPad"))));
            writer.Flow(writer.InOrder(Resting.Frames(writer, NearMetres, writer.IsMore(writer.Get("moonLoud"), 0f)), air, SoundGraphs.Volume(writer, "moonAir", writer.Get("moonLoud")),
                writer.Set("wasOnPad", writer.Get("onPad")), writer.Set("onPad", IsIn(writer, "padPlace", Pad.extents))), stepsOn.enter);
            SoundGraphs.Play(writer, stepsOn.ifTrue, "padSound", "pads", WorldSound.SpeedPad.Volume);
        }

        static ValueOutput IsIn(GraphWriter writer, string place, Vector3 half)
        {
            var spot = writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, writer.Get(place), CourseGates.Head(writer)).result;
            ValueOutput Within(string axis, float reach) => writer.IsMore(reach, writer.Maths("Abs", writer.Read(typeof(Vector3), axis, spot)));
            return writer.Both(Within("x", half.x), writer.Both(Within("y", half.y), Within("z", half.z)));
        }
    }
}
