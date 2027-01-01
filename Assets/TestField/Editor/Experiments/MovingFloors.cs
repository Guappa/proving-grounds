using System.Collections.Generic;
using System.Linq;
using BS;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 05: two equal lanes of moving decks. Lane A's decks have the SDK's Ride Zone and lane B's have none, so a player who
    // watches both sees what the zone does. The decks' places come from the shared clock alone.
    public static partial class MovingFloors
    {
        const string RootName = "MovingFloors";
        const float LaneSide = 4f, Low = 0.3f, StopWidth = 3f, DeckWidth = 2.5f, DeckLength = 3f, RailHeight = 1f;
        const float RampFrom = 6f, StartFrom = 9.6f, StartTo = 11f, FirstStopFrom = 21f, FirstStopTo = 23f;
        const float HighStopFrom = 26f, HighStopTo = 37f, FinishFrom = 40f, FinishTo = 41.4f, RampTo = 45f, High = 2.5f, SlabThick = 0.2f;
        const float TramHome = 12.7f, TramTravel = 6.6f, LiftUpAt = 24.5f, LiftDownAt = 38.5f, LiftLength = 2.7f;
        const float TableAt = 32f, TableRadius = 2.8f, TableGap = 0.15f, MastAside = 1.4f, MastTall = 3.8f, GuardAside = 1.6f, GuardHeight = 0.5f;
        const float Proud = 0.003f, Bevel = 0.01f, Line = 0.05f, ZoneTall = 2.6f;
        // Puts an amber edge a hair past the walked plate's own, so none of the plate shows outside it.
        const float EdgeInset = 0.053f;
        const float EndWall = 48f, FinishAside = 1.6f, FinishHeight = 3.4f, FinishLetters = 4.3f;
        const float RiderAside = 0.78f, RiderAhead = 0.95f, RiderHip = 0.92f, OutlineGrowth = 1.1f;
        const int RiderSides = 16;

        static readonly Vector3 Spot = new Vector3(12f, 0f, 8f);

        struct Lane
        {
            public string Letter, Name;
            public float Side;
            public bool HasRideZone;
            public Vector3 At(float height, float along) => new Vector3(Side * LaneSide, height, along);
        }

        static readonly Lane[] Lanes =
        {
            new Lane { Letter = "A", Name = "A  RIDE ZONE", Side = -1f, HasRideZone = true },
            new Lane { Letter = "B", Name = "B  NO RIDE ZONE", Side = 1f },
        };

        static Rect White => ControlMeshes.Paint("wallPanel");
        static Rect Light => ControlMeshes.Paint("steelLight");
        static Rect Dark => ControlMeshes.Paint("steelDark");
        static Rect Amber => ControlMeshes.Paint("amber");

        [MenuItem("Tools/Test Field/Experiments/Build Moving Floors")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.SetPositionAndRotation(Spot, Quaternion.Euler(0f, ExperimentParts.FacingEastAreaEntrance, 0f));
            WorldSound.ImportAll();
            ExperimentParts.Part(root, "MovingFloorsStops", Stops(), FacilityBuilder.MetalMaterial(), true);
            var course = ExperimentParts.Child(root, "Game", Vector3.zero);
            var deckGraph = DeckGraph();
            var decks = new List<GameObject>();
            foreach (var lane in Lanes)
            {
                StopSolids(root, lane);
                Arch(root, lane.Name, lane.At(Low, StartFrom + 0.3f));
                FinishName(root, lane, Arch(root, lane.Letter + "  FINISH", lane.At(Low, FinishFrom + 0.7f)));
                FloorWords(root, lane);
                decks.Add(Tram(root, lane, deckGraph));
                decks.Add(Lift(root, lane, "Lift up ", LiftUpAt, 7f, deckGraph));
                decks.Add(Turntable(root, lane));
                decks.Add(Lift(root, lane, "Lift down ", LiftDownAt, 0f, deckGraph));
            }
            Notes(root);
            var board = TimedGame.Place(root, new Vector3(0f, 0f, 10f), 0f, "MOVING FLOORS", "Pick a lane and ride to the far end without touching the floor.\nSTART counts down to the next time the trams leave.",
                "SHOWS: Attached Object as a Ride Zone. In lane A others see you stand on the deck. In lane B, without it, they see you trail behind.", "YOUR TIME", "BEST TIMES");
            Game(root, course, board, decks);
        });

        static MeshDraft Stops()
        {
            var draft = new MeshDraft();
            draft.StartMetal();
            foreach (var lane in Lanes)
            {
                RampedStop(draft, lane, RampFrom, StartFrom, StartTo);
                RampedStop(draft, lane, RampTo, FinishTo, FinishFrom);
                Platform(draft, lane, FirstStopFrom, FirstStopTo);
                foreach (var along in new[] { StartTo - EdgeInset, FirstStopFrom + EdgeInset, FirstStopTo - EdgeInset, FinishFrom + EdgeInset }) Edge(draft, lane, along);
                foreach (var side in new[] { -0.9f, 0.9f })
                    draft.ChamferedBox(lane.At(0.025f, (StartTo + FirstStopFrom) / 2f) + Vector3.right * side, new Vector3(0.08f, 0.05f, FirstStopFrom - StartTo - 0.1f), 0.004f, (_, __) => Dark);
                HighStop(draft, lane, HighStopFrom);
                HighStop(draft, lane, HighStopTo);
                Column(draft, lane);
                foreach (var along in new[] { LiftUpAt, LiftDownAt })
                    foreach (var side in new[] { -1f, 1f })
                        draft.ChamferedBox(lane.At(MastTall / 2f, along) + Vector3.right * side * MastAside, new Vector3(0.1f, MastTall, 0.16f), 0.006f, (_, __) => Dark);
                foreach (var (from, to) in Guards)
                    foreach (var side in new[] { -1f, 1f })
                        SideRail(draft, lane.At(0f, 0f) + Vector3.right * side * GuardAside, from, to, GuardHeight, Light);
            }
            return draft;
        }

        // Low rails that keep people in the aisle out of the way of the trams and lifts.
        static readonly (float From, float To)[] Guards = { (StartTo + 0.1f, FirstStopFrom - 0.1f), (FirstStopTo + 0.1f, HighStopFrom - 0.1f), (HighStopTo + 0.1f, FinishFrom - 0.1f) };

        // Ramp and floor in one piece, so no seam crosses the way up. `end` is the edge toward the decks.
        static void RampedStop(MeshDraft draft, Lane lane, float foot, float top, float end)
        {
            var length = Mathf.Abs(end - foot);
            draft.Placement = Matrix4x4.TRS(lane.At(0f, end), Quaternion.Euler(0f, end > foot ? 0f : 180f, 0f), Vector3.one);
            draft.Folded(new[] { new Vector2(-length, 0f), new Vector2(-length, 0.02f), new Vector2(-Mathf.Abs(end - top), Low), new Vector2(0f, Low), new Vector2(0f, 0f) }, StopWidth, 0.006f, Dark);
            draft.Placement = Matrix4x4.identity;
        }

        // A raised slab whose inner end is hollowed out round the turntable, on four posts, with a wall toward its lift.
        static void HighStop(MeshDraft draft, Lane lane, float outer)
        {
            const int slices = 16;
            const float half = StopWidth / 2f, wall = 0.05f, post = 0.12f;
            var inward = outer < TableAt ? 1f : -1f;
            float Inner(float across, float back) => TableAt - inward * (Mathf.Sqrt(Mathf.Pow(TableRadius + TableGap, 2f) - across * across) + back);
            Vector3 Point(float across, float height, float along) => lane.At(height, along) + Vector3.right * across;
            const float under = High - SlabThick;
            for (var slice = 0; slice < slices; slice++)
            {
                float left = Mathf.Lerp(-half, half, slice / (float)slices), right = Mathf.Lerp(-half, half, (slice + 1f) / slices);
                void Flat(float height, Vector3 toward, float fromBack, float toBack, Rect paint) => draft.Patch(new[]
                {
                    Point(left, height, fromBack < 0f ? outer + inward * -fromBack : Inner(left, fromBack)), Point(left, height, toBack < 0f ? outer + inward * -toBack : Inner(left, toBack)),
                    Point(right, height, toBack < 0f ? outer + inward * -toBack : Inner(right, toBack)), Point(right, height, fromBack < 0f ? outer + inward * -fromBack : Inner(right, fromBack)),
                }, toward, paint);
                const float edge = 0.0001f;
                Flat(High, Vector3.up, -edge, -Line, Amber);
                Flat(High, Vector3.up, -Line, Line, Dark);
                Flat(High, Vector3.up, Line, 0f, Amber);
                Flat(under, Vector3.down, -edge, 0f, White);
                draft.Patch(new[] { Point(left, under, Inner(left, 0f)), Point(left, High, Inner(left, 0f)), Point(right, High, Inner(right, 0f)), Point(right, under, Inner(right, 0f)) }, Vector3.forward * inward, White);
            }
            draft.Patch(new[] { Point(-half, under, outer), Point(-half, High, outer), Point(half, High, outer), Point(half, under, outer) }, Vector3.back * inward, White);
            foreach (var side in new[] { -half, half })
            {
                draft.Patch(new[] { Point(side, under, outer), Point(side, High, outer), Point(side, High, Inner(side, 0f)), Point(side, under, Inner(side, 0f)) }, Vector3.right * side, White);
                var inside = side - Mathf.Sign(side) * (post / 2f + 0.03f);
                foreach (var along in new[] { outer + inward * (post / 2f + 0.03f), Inner(side, 0.12f) })
                    draft.ChamferedBox(Point(inside, under / 2f, along), new Vector3(post, under + 0.008f, post), 0.006f, (_, __) => Dark);
                float railFrom = outer + inward * 0.05f, railTo = Inner(half, 0.05f);
                SideRail(draft, Point(side - Mathf.Sign(side) * 0.04f, High, 0f), Mathf.Min(railFrom, railTo), Mathf.Max(railFrom, railTo), RailHeight, Amber);
            }
            draft.ChamferedBox(Point(0f, under / 2f, outer + inward * 0.09f), new Vector3(StopWidth - 0.3f, under + 0.004f, wall), 0.006f, (_, __) => White);
        }

        static void Column(MeshDraft draft, Lane lane)
        {
            const float top = High - SlabThick - 0.02f;
            draft.Placement = Matrix4x4.Translate(lane.At(0f, TableAt));
            draft.Turned(new[]
            {
                new Vector2(0.75f, 0f), new Vector2(0.75f, 0.05f), new Vector2(0.72f, 0.07f), new Vector2(0.3f, 0.07f), new Vector2(0.3f, top - 0.1f), new Vector2(0.6f, top - 0.04f), new Vector2(0.6f, top), new Vector2(0.0001f, top),
            }, 32, Dark);
            draft.Placement = Matrix4x4.identity;
        }

        static void Platform(MeshDraft draft, Lane lane, float from, float to)
        {
            var middle = lane.At(0f, (from + to) / 2f);
            draft.ChamferedBox(middle + Vector3.up * Low / 2f, new Vector3(StopWidth, Low, to - from), Bevel, (_, __) => White);
            draft.ChamferedBox(middle + Vector3.up * Low, new Vector3(StopWidth - 0.06f, 2f * Proud, to - from - 0.06f), 0.001f, (_, __) => Dark);
        }

        static void Edge(MeshDraft draft, Lane lane, float along) =>
            draft.ChamferedBox(lane.At(Low + Proud, along), new Vector3(StopWidth - 0.1f, 4f * Proud, Line), 0.001f, (_, __) => Amber);

        static void StopSolids(Transform root, Lane lane)
        {
            var letter = " " + lane.Letter;
            ExperimentParts.WalkableSlope(root, "Ramp up" + letter, lane.At(0f, RampFrom), lane.At(Low, StartFrom), StopWidth);
            ExperimentParts.WalkableSlope(root, "Ramp down" + letter, lane.At(0f, RampTo), lane.At(Low, FinishTo), StopWidth);
            foreach (var (name, from, to) in new[] { ("Start", StartFrom, StartTo), ("Stop 1", FirstStopFrom, FirstStopTo), ("Finish", FinishFrom, FinishTo) })
                ExperimentParts.Walkable(root, name + letter, lane.At(Low / 2f, (from + to) / 2f), new Vector3(StopWidth, Low, to - from), Quaternion.identity);
            foreach (var outer in new[] { HighStopFrom, HighStopTo })
            {
                var inward = outer < TableAt ? 1f : -1f;
                var name = (outer < TableAt ? "Stop 2" : "Stop 3") + letter;
                Slab(name, 0f, StopWidth, TableRadius + 0.08f);
                // The hollow end leaves its corners reaching further than its middle.
                foreach (var side in new[] { -1f, 1f }) Slab(name + " corner", side * 1.25f, 0.5f, TableRadius - 0.12f);
                foreach (var side in new[] { -1f, 1f })
                    Fence("Rail" + letter, side * (StopWidth / 2f - 0.04f), Mathf.Min(outer, TableAt - inward * 2.54f), Mathf.Max(outer, TableAt - inward * 2.54f), High, RailHeight);
                ExperimentParts.Solid(root, "Wall" + letter, lane.At((High - SlabThick) / 2f, outer + inward * 0.09f), new Vector3(StopWidth, High - SlabThick, 0.1f));

                void Slab(string part, float across, float width, float fromMiddle)
                {
                    var inner = TableAt - inward * fromMiddle;
                    ExperimentParts.Walkable(root, part, lane.At(High - SlabThick / 2f, (outer + inner) / 2f) + Vector3.right * across, new Vector3(width, SlabThick, Mathf.Abs(inner - outer)), Quaternion.identity);
                }
            }
            foreach (var (from, to) in Guards)
                foreach (var side in new[] { -1f, 1f }) Fence("Guard" + letter, side * GuardAside, from, to, 0f, GuardHeight);
            foreach (var along in new[] { LiftUpAt, LiftDownAt })
                foreach (var side in new[] { -1f, 1f }) ExperimentParts.Solid(root, "Mast" + letter, lane.At(MastTall / 2f, along) + Vector3.right * side * MastAside, new Vector3(0.1f, MastTall, 0.16f));
            ExperimentParts.Solid(root, "Column" + letter, lane.At((High - SlabThick) / 2f, TableAt), new Vector3(0.6f, High - SlabThick - 0.04f, 0.6f));

            void Fence(string name, float across, float from, float to, float foot, float height) =>
                ExperimentParts.Solid(root, name, lane.At(foot + height / 2f, (from + to) / 2f) + Vector3.right * across, new Vector3(0.06f, height, to - from));
        }

        static void FloorWords(Transform root, Lane lane)
        {
            foreach (var (words, height, along) in new[] { ("TRAM", Low, StartTo - 0.45f), ("LIFT", Low, FirstStopTo - 0.45f), ("TURNTABLE", High, HighStopFrom + 1.6f), ("LIFT", High, HighStopTo - 0.45f) })
                ExperimentParts.Words(root, $"{words} {lane.Letter}", words, 2.2f, ExperimentParts.Amber, lane.At(height + 0.007f, along), new Vector2(2.4f, 0.4f), TextAlignmentOptions.Center).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        static Transform Arch(Transform root, string words, Vector3 spot)
        {
            const float halfWidth = 1.3f, height = 2.3f;
            var arch = ExperimentParts.Child(root, words, spot).transform;
            ExperimentParts.Part(arch, "MovingFloorsArch", CourseGates.Arch(halfWidth, height), FacilityBuilder.MetalMaterial(), true);
            CourseGates.PostsAndName(arch, words, halfWidth, height);
            return arch;
        }

        // On the end wall, over the open aisle: the turntables hide the arch's own front from everyone on the floor.
        static void FinishName(Transform root, Lane lane, Transform arch)
        {
            var words = arch.Find("Name").GetComponent<TextMeshPro>();
            words.transform.position = root.TransformPoint(new Vector3(lane.Side * FinishAside, FinishHeight, EndWall - 0.005f));
            words.fontSize = FinishLetters;
            words.color = ExperimentParts.Slate;
            words.rectTransform.sizeDelta = new Vector2(3f, 0.7f);
        }

        static GameObject Tram(Transform root, Lane lane, ScriptGraphAsset graph)
        {
            var tram = Moving(root, "Tram " + lane.Letter, lane.At(0f, TramHome));
            var aside = -lane.Side * RiderAside;
            ExperimentParts.Part(tram, "MovingTram" + lane.Letter, TramShape(aside), FacilityBuilder.MetalMaterial(), false);
            DeckSolids(tram, DeckLength);
            Travels(tram, graph, Vector3.forward * TramTravel, 0f, 1f);
            Touch(tram, DeckLength);

            var hip = new Vector3(aside, Low + RiderHip, RiderAhead);
            ExperimentParts.Part(ExperimentParts.Child(tram, "Stand-in", hip).transform, "MovingFloorsRider", PhaserRange.Torso(RiderSides), FacilityBuilder.MetalMaterial(), false);
            OutlineShadows.AddTo(tram.gameObject);
            var outline = ExperimentParts.Part(ExperimentParts.Child(tram, "Seen by others", hip).transform, "MovingFloorsRider", PhaserRange.Torso(RiderSides), OutlineMaterial(), false).transform;
            // Grown from the chest, so it stands out evenly round the rider.
            outline.localScale = Vector3.one * OutlineGrowth;
            outline.localPosition = Vector3.up * 0.36f * (1f - OutlineGrowth);
            if (lane.HasRideZone) RideZone(tram, Low, new Vector3(DeckWidth, ZoneTall, DeckLength), 0f);
            else Trails(outline.gameObject, tram.gameObject);
            return tram.gameObject;
        }

        static GameObject Lift(Transform root, Lane lane, string name, float along, float leaves, ScriptGraphAsset graph)
        {
            var lift = Moving(root, name + lane.Letter, lane.At(0f, along));
            ExperimentParts.Part(lift, "MovingLift", LiftShape(), FacilityBuilder.MetalMaterial(), false);
            DeckSolids(lift, LiftLength);
            Travels(lift, graph, Vector3.up * (High - Low), leaves, along == LiftUpAt ? 1f : 0f);
            Touch(lift, LiftLength);
            OutlineShadows.AddTo(lift.gameObject);
            if (lane.HasRideZone) RideZone(lift, Low, new Vector3(DeckWidth, ZoneTall, LiftLength), 0f);
            return lift.gameObject;
        }

        static GameObject Turntable(Transform root, Lane lane)
        {
            const float across = 4.6f, square = 3.9f;
            var table = Moving(root, "Turntable " + lane.Letter, lane.At(0f, TableAt));
            var look = ExperimentParts.Part(table, "MovingTurntable", TableShape(), FacilityBuilder.MetalMaterial(), false);
            // Round and turning in place, so the shadow it throws in the bake stays right.
            GameObjectUtility.SetStaticEditorFlags(look, StaticEditorFlags.ContributeGI);
            TableSolids(table);
            var variables = ExperimentParts.Run(table.gameObject, TableGraph());
            variables.Set("clock", 0f);
            variables.Set("home", table.rotation);
            variables.Set("share", 1f);
            variables.Set("end", 1f);
            Zone(table, "On deck", new Vector3(across, 1.2f, across), High + 0.65f);
            // Two squares, one turned an eighth, cover the round floor.
            if (lane.HasRideZone) foreach (var turn in new[] { 0f, 45f }) RideZone(table, High, new Vector3(square, ZoneTall, square), turn);
            return table.gameObject;
        }

        // `end` is where along its way a rider gets off.
        static void Travels(Transform deck, ScriptGraphAsset graph, Vector3 way, float leaves, float end)
        {
            var variables = ExperimentParts.Run(deck.gameObject, graph);
            variables.Set("from", deck.position);
            variables.Set("to", deck.position + deck.parent.TransformVector(way));
            variables.Set("leaves", leaves);
            variables.Set("clock", 0f);
            variables.Set("share", 0f);
            variables.Set("end", end);
        }

        static void Trails(GameObject outline, GameObject tram)
        {
            var variables = ExperimentParts.Run(outline, TrailGraph());
            variables.Set("tram", tram);
            variables.Set("home", outline.transform.localPosition);
        }

        static void Touch(Transform deck, float length) => Zone(deck, "On deck", new Vector3(DeckWidth - 0.3f, 1.2f, length - 0.4f), Low + 0.65f);

        static BoxCollider Zone(Transform parent, string name, Vector3 size, float middle, float along = 0f, float across = 0f)
        {
            var box = ExperimentParts.Child(parent, name, new Vector3(across, middle, along)).AddComponent<BoxCollider>();
            (box.size, box.isTrigger) = (size, true);
            return box;
        }

        // Its body lets the deck carry whoever stands on it by friction.
        static Transform Moving(Transform root, string name, Vector3 spot)
        {
            var moving = ExperimentParts.Child(root, name, spot);
            var body = moving.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            return moving.transform;
        }

        static void DeckSolids(Transform deck, float length)
        {
            const float thick = 0.2f;
            ExperimentParts.Walkable(deck, "Deck", Vector3.up * (Low - thick / 2f), new Vector3(DeckWidth, thick, length), Quaternion.identity);
            foreach (var side in new[] { -1f, 1f })
                ExperimentParts.Solid(deck, "Rail", new Vector3(side * (DeckWidth / 2f - 0.04f), Low + RailHeight / 2f, 0f), new Vector3(0.06f, RailHeight, length));
        }

        static void RideZone(Transform deck, float top, Vector3 size, float turn)
        {
            var held = deck.GetComponentInChildren<BSAttachedObject>();
            var parent = held != null ? held.transform : ExperimentParts.Child(deck, "Ride zone", Vector3.zero).transform;
            Zone(parent, "Riders", size, top + ZoneTall / 2f).transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            if (held != null) return;
            var attached = new SerializedObject(parent.gameObject.AddComponent<BSAttachedObject>());
            attached.FindProperty("avatarAttachmentType").intValue = (int)AvatarAttachmentType.RideZone;
            attached.ApplyModifiedPropertiesWithoutUndo();
        }

        static MeshDraft TramShape(float riderAside)
        {
            var draft = new MeshDraft();
            draft.StartMetal();
            Deck(draft, Low, DeckLength);
            // Runs a centimetre over its rails.
            draft.ChamferedBox(Vector3.up * 0.13f, new Vector3(2.1f, 0.14f, DeckLength - 0.3f), 0.006f, (_, __) => Dark);
            draft.Placement = Matrix4x4.Translate(new Vector3(riderAside, Low, RiderAhead));
            draft.Turned(new[]
            {
                new Vector2(0.24f, 0f), new Vector2(0.24f, 0.03f), new Vector2(0.23f, 0.04f), new Vector2(0.06f, 0.054f), new Vector2(0.045f, 0.08f), new Vector2(0.034f, 0.09f), new Vector2(0.034f, RiderHip - 0.09f),
            }, 24, Dark);
            draft.Sphere(Vector3.up * (RiderHip - 0.03f), 0.075f, 20, 12, Light);
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        static MeshDraft LiftShape()
        {
            var draft = new MeshDraft();
            draft.StartMetal();
            Deck(draft, Low, LiftLength);
            draft.ChamferedBox(Vector3.up * 0.12f, new Vector3(1.9f, 0.14f, LiftLength - 0.6f), 0.006f, (_, __) => Dark);
            // Guides that run along the masts.
            foreach (var side in new[] { -1f, 1f })
                draft.ChamferedBox(new Vector3(side * (DeckWidth / 2f + 0.03f), Low + 0.12f, 0f), new Vector3(0.1f, 0.5f, 0.3f), 0.006f, (_, __) => Amber);
            return draft;
        }

        static MeshDraft TableShape()
        {
            const int sides = 64, marks = 8;
            const float rim = 0.06f, chamfer = 0.012f, under = High - SlabThick;
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Turned(new[] { new Vector2(0.0001f, under), new Vector2(TableRadius, under), new Vector2(TableRadius, High - chamfer) }, sides, White);
            draft.Turned(new[] { new Vector2(TableRadius, High - chamfer), new Vector2(TableRadius - chamfer, High), new Vector2(TableRadius - rim, High) }, sides, Amber);
            draft.Turned(new[] { new Vector2(TableRadius - rim, High), new Vector2(0.0001f, High) }, sides, Dark);
            for (var mark = 0; mark < marks; mark++)
            {
                draft.Placement = Matrix4x4.Rotate(Quaternion.Euler(0f, 360f * mark / marks, 0f));
                draft.ChamferedBox(new Vector3(0f, High, TableRadius - 0.75f), new Vector3(0.05f, 2f * Proud, 0.9f), 0.001f, (_, __) => Amber);
            }
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        // Long boxes crossed about the middle, their corners on the rim: flat ground all the way, where a mesh catches feet.
        internal static void TableSolids(Transform table)
        {
            const int boxes = 8;
            var half = Mathf.PI / 2f / boxes;
            var size = new Vector3(2f * TableRadius * Mathf.Sin(half), SlabThick, 2f * TableRadius * Mathf.Cos(half));
            for (var index = 0; index < boxes; index++)
                ExperimentParts.Walkable(table, "Floor", Vector3.up * (High - SlabThick / 2f), size, Quaternion.Euler(0f, 180f * index / boxes, 0f));
        }

        // The floor of a tram or lift with a rail along either side.
        static void Deck(MeshDraft draft, float top, float length)
        {
            const float thick = 0.12f;
            draft.ChamferedBox(Vector3.up * (top - thick / 2f), new Vector3(DeckWidth, thick, length), Bevel, (_, __) => White);
            draft.ChamferedBox(Vector3.up * top, new Vector3(DeckWidth - 0.06f, 2f * Proud, length - 0.06f), 0.001f, (_, __) => Dark);
            foreach (var end in new[] { -1f, 1f })
                draft.ChamferedBox(new Vector3(0f, top + Proud, end * (length / 2f - EdgeInset)), new Vector3(DeckWidth - 0.1f, 4f * Proud, Line), 0.001f, (_, __) => Amber);
            foreach (var side in new[] { -1f, 1f }) SideRail(draft, new Vector3(side * (DeckWidth / 2f - 0.04f), top, 0f), 0.04f - length / 2f, length / 2f - 0.04f, RailHeight, Amber);
        }

        // Runs along the lane from the given foot, with a post at least every metre and a half.
        static void SideRail(MeshDraft draft, Vector3 foot, float from, float to, float height, Rect paint)
        {
            const float pipe = 0.022f, overhang = 0.04f, apart = 1.5f;
            var spans = Mathf.CeilToInt((to - from - 2f * overhang) / apart);
            for (var post = 0; post <= spans; post++)
                draft.UprightCylinder(foot + new Vector3(0f, -0.01f, Mathf.Lerp(from + overhang, to - overhang, post / (float)spans)), pipe, height, 12, Light);
            foreach (var (share, thickness, colour) in new[] { (1f, 0.03f, paint), (0.5f, 0.018f, Light) })
                draft.Rod(foot + new Vector3(0f, height * share, from), foot + new Vector3(0f, height * share, to), thickness, 12, colour);
        }

        static void Notes(Transform root)
        {
            const float along = 15.5f, apart = 0.4f;
            ExperimentParts.Note(root, "Lane A note", new Vector3(-apart, 0f, along), 90f, "LANE A: RIDE ZONE",
                "Each deck has an Attached Object with Avatar Attachment Type set to Ride Zone, and a trigger over the deck, tall enough for a jumping player.\nOther players see you standing on the deck.",
                "THE BLUE RIDER", "Where others see the rider. Here it stays on them.");
            ExperimentParts.Note(root, "Lane B note", new Vector3(apart, 0f, along), 270f, "LANE B: NO RIDE ZONE",
                "The same decks without a Ride Zone.\nOther players see you where the network last had you, so you trail behind the deck.",
                "THE BLUE RIDER", "Where others see the rider. Shown with a made-up delay of 0.2 s. The real one depends on the connection.");
        }

        static Material OutlineMaterial() => ExperimentParts.MaterialOnce("SeenByOthers", "TestField/SeenByOthers", _ => { });
    }
}
