using System;
using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // What moves, lights up or is pressed in area 16 (docs/puzzle-room.md): the cube, the plate that opens the door, OUT and RESET, and the lamp to reach.
    // PuzzleRoomGraphs writes its graph, PuzzleRoomShell builds the hall round it. In the hall's own frame: X right, Z in from the way in.
    public static class PuzzleRoom
    {
        internal const string RootName = "PuzzleRoom";
        const string Cube = "Emblem cube";
        const float CubeSide = 0.5f, CubeKilograms = 12f;
        const float PlateRadius = 0.75f, PlateTop = 0.62f;
        internal const float DoorRise = 2.96f, DoorThick = 0.12f, LampHigh = 2.75f;
        const float DoorMiddle = (PuzzleRoomShell.DoorFrom + PuzzleRoomShell.DoorTo) / 2f;
        // Far enough from the doorway that the door is down before a sprinter off the plate gets there.
        internal static readonly Vector3 PlateSpot = new Vector3(2.2f, 0f, 22f);
        static readonly Vector3 LampSpot = new Vector3(0f, 0f, 46f), DoorSpot = new Vector3(DoorMiddle, 0.01f, PuzzleRoomShell.DoorAlong);
        static readonly Vector3 CubeSpot = new Vector3(-2.6f, PuzzleRoomShell.FirstLedge + CubeSide / 2f, 27.3f), WayIn = new Vector3(0f, 0f, 1.5f);
        static readonly Vector3 ResetSpot = new Vector3(-2.6f, 0f, 3.6f);
        static readonly (string Name, Vector3 Spot)[] Outs = { ("One", new Vector3(9.9f, 0f, 6f)), ("Two", new Vector3(9.9f, 0f, 18.4f)), ("Three", new Vector3(9.9f, 0f, 33.6f)) };

        [MenuItem("Tools/Test Field/Experiments/Build Puzzle Room")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            var area = FacilityLayout.Find(PuzzleRoomShell.Number);
            root.SetPositionAndRotation(area.Origin, area.Turn);
            WorldSound.ImportAll();
            Rules(root);
            foreach (var (name, spot, size, words) in new[]
                     {
                         ("Number one", new Vector3(4f, 3.75f, 16.85f), new Vector2(0.9f, 0.9f), "1"),
                         ("Number three", new Vector3(0f, 5.4f, 48f), new Vector2(0.9f, 0.9f), "3"),
                     })
                ExperimentParts.Words(Plaque(root, name, spot, size), "Number", words, 7f, ExperimentParts.Amber, Vector3.forward * BoardMeshes.WordsDepth, size, TextAlignmentOptions.Center);
            MoonRun.Zone(root, "No teleport", new Bounds(new Vector3(0f, 3.2f, area.depth / 2f), new Vector3(area.width, 12.4f, area.depth)), BSZoneTracker.Applies.WhileInside, ("enable_teleport", 0f));

            var game = ExperimentParts.Child(root, "Game", new Vector3(0f, 0f, area.depth / 2f));
            var variables = ExperimentParts.Run(game, PuzzleRoomGraphs.Write());
            variables.Set("room", root);
            PressedParts(root, variables);
            DoorParts(root, variables);
            CubeParts(root, variables);
            LampParts(root, variables);
            foreach (var flag in new[] { "weighed", "blocked", "onPlate", "inWay", "plateTold", "wayTold", "open", "wasOpen", "shutting", "cubeHolds", "reached" }) variables.Set(flag, false);
            foreach (var number in new[] { "measureDue", "opened", "plateAt", "wayAt", "plateSentAt", "waySentAt", "homingUntil", "resetAt", "cubeSince" }) variables.Set(number, 0f);
            foreach (var place in new[] { "head", "cubeWas" }) variables.Set(place, Vector3.zero);
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Puzzle Room")]
        public static void Refresh() => PuzzleRoomGraphs.Write();

        // On the wall that shuts the view from the arrival hall.
        static void Rules(Transform root)
        {
            var size = new Vector2(6.4f, 2.3f);
            const float middle = 2.55f, room = 5.8f;
            var sign = Plaque(root, "Rules", new Vector3(0f, middle, PuzzleRoomShell.ScreenWall.yMin), size);
            Line("Title", "DOORWAYS", 6f, ExperimentParts.Amber, 0.72f, 0.6f);
            Line("Goal", "Get to the lamp at the far end.", 2.9f, Color.white, 0.2f, 0.32f);
            Line("Walls", "White takes a doorway. Dark steel does not.", 2.5f, Color.white, -0.2f, 0.3f);
            Line("Gun", "The doorway gun is on the left. RESET is behind this wall.", 2.1f, ExperimentParts.OffWhite, -0.55f, 0.26f);
            Line("Stuck", "Stuck? Press OUT at any amber sign.", 2.1f, ExperimentParts.OffWhite, -0.84f, 0.26f);

            void Line(string name, string words, float letters, Color colour, float up, float tall) =>
                ExperimentParts.Words(sign, name, words, letters, colour, new Vector3(0f, up, BoardMeshes.WordsDepth), new Vector2(room, tall), TextAlignmentOptions.Left);
        }

        // A housing with a dark face, its back in the wall behind it; `spot` is its middle on that wall, read by someone walking in.
        static Transform Plaque(Transform root, string name, Vector3 spot, Vector2 size)
        {
            const float border = 0.05f;
            var plaque = ExperimentParts.Child(root, name, spot + Vector3.back * (BoardMeshes.HousingDepth - ControlMeshes.JointDepth)).transform;
            var dark = ControlMeshes.Paint("steelDark");
            var draft = new MeshDraft();
            draft.StartMetal();
            BoardMeshes.Housing(draft, Vector3.zero, size, BoardMeshes.HousingDepth);
            BoardMeshes.Face(draft, Vector3.zero, size - 2f * border * Vector2.one, _ => dark);
            ExperimentParts.Part(plaque, "PuzzlePlaque" + name.Replace(" ", ""), draft, FacilityBuilder.MetalMaterial(), true);
            return plaque;
        }

        static void PressedParts(Transform root, VariableDeclarations variables)
        {
            const float resetWidth = 0.44f;
            var console = ControlParts.Console(root, "PuzzleReset", ResetSpot, resetWidth, new[] { 0f });
            console.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Tell("reset", ControlParts.Button(console, "Reset", "RESET", 0f, "steelLight", ControlMeshes.Icon.Reset));
            foreach (var (name, spot) in Outs) Tell("out" + name, Out(root, name, spot));
            variables.Set("entry", ExperimentParts.Child(root, "Entry", WayIn).transform);

            void Tell(string name, ControlParts.PushButton button)
            {
                variables.Set(name + "Button", button.Target);
                variables.Set(name + "Cap", button.Cap);
            }
        }

        // A console against the right wall with its amber sign over it, so it is seen from across the room.
        static ControlParts.PushButton Out(Transform root, string name, Vector3 spot)
        {
            const float width = 0.4f, pole = 0.05f, signMiddle = 1.72f, back = 0.2f;
            var signSize = new Vector3(0.62f, 0.34f, 0.05f);
            var console = ControlParts.Console(root, "PuzzleOut", spot, width, new[] { 0f });
            console.name = "Out " + name;
            console.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Rect dark = ControlMeshes.Paint("steelDark"), amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            var poleTop = signMiddle + signSize.y * 0.3f;
            draft.ChamferedBox(new Vector3(0f, poleTop / 2f, back), new Vector3(pole, poleTop, pole), 0.005f, (_, __) => dark);
            draft.ChamferedBox(new Vector3(0f, signMiddle, back - (pole + signSize.z) / 2f + ControlMeshes.JointDepth), signSize, 0.008f, (_, __) => amber);
            ExperimentParts.Part(console, "PuzzleOutSign", draft, FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Words(console, "Out words", "OUT", 2.6f, ExperimentParts.Slate, new Vector3(0f, signMiddle, back - pole / 2f - signSize.z + ControlMeshes.JointDepth - 0.004f), new Vector2(signSize.x, signSize.y), TextAlignmentOptions.Center);
            return ControlParts.Button(console, "Out", "OUT", 0f, "amber", ControlMeshes.Icon.Plain);
        }

        static void DoorParts(Transform root, VariableDeclarations variables)
        {
            var door = ExperimentParts.Child(root, "Door", DoorSpot);
            var size = new Vector3(PuzzleRoomShell.DoorTo - PuzzleRoomShell.DoorFrom - 0.04f, PuzzleRoomShell.DoorHigh - 0.02f, DoorThick);
            ExperimentParts.Part(door.transform, "PuzzleDoor", Leaf(size), FacilityBuilder.MetalMaterial(), false);
            ContactShadows.AddTo(door);
            var solid = door.AddComponent<BoxCollider>();
            (solid.center, solid.size) = (Vector3.up * (size.y / 2f), size);
            door.layer = ColliderRoles.LayerOf(ColliderRole.Wall);
            door.AddComponent<Rigidbody>().isKinematic = true;

            var plate = ExperimentParts.Child(root, "Plate", PlateSpot).transform;
            ExperimentParts.Part(plate, "PuzzlePlate", Plate(), FacilityBuilder.MetalMaterial(), true);
            var waits = Ring(plate, "Waits", ExperimentParts.Amber);
            var holds = Ring(plate, "Holds", Lit);
            holds.SetActive(false);

            var state = Plaque(root, "Number two", new Vector3(DoorMiddle, 3.72f, PuzzleRoomShell.DoorAlong - 0.15f), new Vector2(2.5f, 0.9f));
            ExperimentParts.Words(state, "Number", "2", 7f, ExperimentParts.Amber, new Vector3(-0.8f, 0f, BoardMeshes.WordsDepth), new Vector2(0.7f, 0.9f), TextAlignmentOptions.Center);
            variables.Set("doorText", ExperimentParts.Words(state, "Door words", PuzzleRoomGraphs.Shut, 2f, Color.white, new Vector3(0.38f, 0f, BoardMeshes.WordsDepth), new Vector2(1.6f, 0.7f), TextAlignmentOptions.Left));
            variables.Set("door", door.transform);
            variables.Set("doorHome", door.transform.localPosition);
            variables.Set("plate", plate);
            variables.Set("way", ExperimentParts.Child(root, "Doorway", new Vector3(DoorMiddle, PuzzleRoomShell.DoorHigh / 2f, PuzzleRoomShell.DoorAlong)).transform);
            variables.Set("waits", waits);
            variables.Set("holds", holds);
            var spot = DoorSpot + Vector3.up * 1.5f;
            SoundGraphs.GiveTakes(variables, "opens", WorldSound.VaultOpen);
            SoundGraphs.GiveTakes(variables, "stops", WorldSound.DoorStop);
            variables.Set("openSound", WorldSound.VaultOpen.SourceOn(root, "Door sound", spot));
            variables.Set("stopSound", WorldSound.DoorStop.SourceOn(root, "Door stop sound", spot));
        }

        static readonly Color Lit = new Color(0.3f, 0.95f, 0.45f);

        static Material Glow(Color colour) => ExperimentParts.MaterialOnce(colour == Lit ? "PuzzleGreen" : "PuzzleAmber", "BS/Mobile/Unlit", made =>
        {
            made.SetColor("_BaseColor", colour);
            made.SetFloat("_VertexColor", 0f);
            MobileShaders.SetupKeywordsAndRenderState(made);
        });

        // Its foot at zero. The bars across it stand out on both sides, so nobody takes it for a wall.
        static MeshDraft Leaf(Vector3 size)
        {
            const float bar = 0.16f, proud = 0.012f;
            Rect steel = ControlMeshes.Paint("steelLight"), dark = ControlMeshes.Paint("steelDark"), amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(Vector3.up * (size.y / 2f), size, 0.008f, (_, __) => steel);
            foreach (var (height, paint) in new[] { (0.12f, amber), (1f, dark), (1.9f, dark), (size.y - 0.14f, dark) })
                draft.ChamferedBox(Vector3.up * height, new Vector3(size.x - 0.12f, bar, size.z + 2f * proud), 0.006f, (_, __) => paint);
            return draft;
        }

        const float PlateRise = 0.014f;

        static MeshDraft Plate()
        {
            const int sides = 48;
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Turned(new[] { new Vector2(PlateRadius, -ControlMeshes.JointDepth), new Vector2(PlateRadius, PlateRise - 0.004f), new Vector2(PlateRadius - 0.004f, PlateRise), new Vector2(PlateTop + 0.05f, PlateRise) }, sides, ControlMeshes.Paint("steelLight"));
            draft.Turned(new[] { new Vector2(PlateTop, PlateRise), new Vector2(0f, PlateRise) }, sides, ControlMeshes.Paint("steelDark"));
            return draft;
        }

        // The band of light between the plate's rim and its middle.
        static GameObject Ring(Transform plate, string name, Color colour)
        {
            var draft = new MeshDraft();
            draft.Turned(new[] { new Vector2(PlateTop + 0.05f, PlateRise), new Vector2(PlateTop, PlateRise) }, 48, new Rect(0f, 0f, 1f, 1f));
            var ring = ExperimentParts.Part(plate, "PuzzlePlateRing", draft, Glow(colour), false);
            ring.name = name;
            return ring;
        }

        static void CubeParts(Transform root, VariableDeclarations variables)
        {
            var cube = VaultHeist.Loose(root, Cube, CubeKilograms, BSGrabType.Soft, 0.01f, true, made => made.AddComponent<BoxCollider>().size = Vector3.one * CubeSide);
            cube.transform.localPosition = CubeSpot;
            // PuzzleRoomGraphs sends it home, as it may lie on the plate for as long as anyone likes.
            FacilityBuilder.Set(cube.GetComponent<BSSyncedObject>(), synced => synced.FindProperty("resetAfterSeconds").floatValue = 0f);
            VaultHeist.Finish(cube, "EmblemCube", CubeBody(), CubeKilograms, new Vector3(0f, -LabelDrop, -CubeSide / 2f - 0.001f), Quaternion.identity, 0.34f);
            var amber = CubeLine(cube.transform, "Line waits", ExperimentParts.Amber);
            var green = CubeLine(cube.transform, "Line holds", Lit);
            green.SetActive(false);
            variables.Set("cube", cube);
            variables.Set("cubeBody", cube.GetComponent<Rigidbody>());
            variables.Set("cubeSync", cube.GetComponent<BSSyncedObject>());
            variables.Set("cubeHome", cube.transform.position);
            variables.Set("cubeTurn", cube.transform.rotation);
            variables.Set("cubeWaits", amber);
            variables.Set("cubeGreen", green);
        }

        const float CubePlate = 0.36f, PlateProud = 0.004f, LineOuter = 0.196f, LineInner = 0.184f, LabelDrop = 0.214f;

        static readonly Quaternion[] CubeSides = { Quaternion.identity, Quaternion.Euler(0f, 90f, 0f), Quaternion.Euler(0f, 180f, 0f), Quaternion.Euler(0f, 270f, 0f), Quaternion.Euler(90f, 0f, 0f), Quaternion.Euler(-90f, 0f, 0f) };

        static MeshDraft CubeBody()
        {
            const float emblemSide = 0.33f, emblemLift = 0.003f;
            Rect white = ControlMeshes.Paint("wallPanel"), dark = ControlMeshes.Paint("steelDark");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(Vector3.zero, Vector3.one * CubeSide, 0.022f, (_, __) => white);
            foreach (var side in CubeSides)
            {
                draft.Placement = Matrix4x4.Rotate(side);
                draft.ChamferedBox(Vector3.back * (CubeSide / 2f + (PlateProud - ControlMeshes.JointDepth) / 2f), new Vector3(CubePlate, CubePlate, PlateProud + ControlMeshes.JointDepth), 0.002f, (_, __) => dark);
                GuappaEmblem.Draw(draft, Vector3.back * (CubeSide / 2f + PlateProud + emblemLift), emblemSide, white);
            }
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        // A thin frame of light round the plate on every side.
        static GameObject CubeLine(Transform cube, string name, Color colour)
        {
            const float lift = 0.003f, middle = (LineOuter + LineInner) / 2f, wide = LineOuter - LineInner;
            var whole = new Rect(0f, 0f, 1f, 1f);
            var draft = new MeshDraft();
            foreach (var side in CubeSides)
            {
                draft.Placement = Matrix4x4.Rotate(side);
                foreach (var hand in new[] { -1f, 1f })
                {
                    draft.Face(new Vector3(0f, hand * middle, -CubeSide / 2f - lift), Vector3.back, Vector3.up, 2f * LineOuter, wide, whole);
                    draft.Face(new Vector3(hand * middle, 0f, -CubeSide / 2f - lift), Vector3.back, Vector3.up, wide, 2f * LineInner, whole);
                }
            }
            draft.Placement = Matrix4x4.identity;
            var line = ExperimentParts.Part(cube, "EmblemCubeLine", draft, Glow(colour), false);
            line.name = name;
            return line;
        }

        static void LampParts(Transform root, VariableDeclarations variables)
        {
            const float foot = 0.3f, pole = 0.05f, headHigh = 0.42f, headWide = 0.17f;
            const int sides = 32;
            var lamp = ExperimentParts.Child(root, "Goal lamp", LampSpot).transform;
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), amber = ControlMeshes.Paint("amber");
            const float glassFoot = LampHigh - headHigh - 0.06f, glassTop = LampHigh - 0.06f;
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Turned(new[] { new Vector2(foot, 0f), new Vector2(foot, 0.05f), new Vector2(foot - 0.02f, 0.07f), new Vector2(pole, 0.07f) }, sides, dark);
            draft.Turned(new[] { new Vector2(pole, 0.07f), new Vector2(pole, glassFoot - 0.05f) }, sides, white);
            draft.Turned(new[] { new Vector2(pole, glassFoot - 0.05f), new Vector2(headWide + 0.02f, glassFoot - 0.05f), new Vector2(headWide + 0.02f, glassFoot), new Vector2(0f, glassFoot) }, sides, amber);
            draft.Turned(new[] { new Vector2(0f, glassTop), new Vector2(headWide + 0.02f, glassTop), new Vector2(headWide + 0.02f, LampHigh - 0.01f), new Vector2(headWide + 0.01f, LampHigh), new Vector2(0f, LampHigh) }, sides, dark);
            ExperimentParts.Part(lamp, "PuzzleLamp", draft, FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(lamp, "Solid", Vector3.up * (LampHigh / 2f), new Vector3(2f * pole, LampHigh, 2f * pole));

            var unlit = Head("Waits", ExperimentParts.Amber);
            var lit = Head("Reached", Lit);
            lit.SetActive(false);
            variables.Set("lamp", lamp);
            variables.Set("lampWaits", unlit);
            variables.Set("lampReached", lit);
            SoundGraphs.GiveTakes(variables, "wins", WorldSound.GameWin);
            variables.Set("winSound", WorldSound.GameWin.SourceOn(lamp, "Lamp sound", Vector3.up * 2f));

            GameObject Head(string name, Color colour)
            {
                var glass = new MeshDraft();
                glass.Turned(new[] { new Vector2(headWide, glassFoot - ControlMeshes.JointDepth), new Vector2(headWide, glassTop + ControlMeshes.JointDepth) }, sides, new Rect(0f, 0f, 1f, 1f));
                var head = ExperimentParts.Part(lamp, "PuzzleLampGlass", glass, Glow(colour), false);
                head.name = name;
                return head;
            }
        }
    }
}
