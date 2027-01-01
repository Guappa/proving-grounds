using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 12: a vault with three locks, each opened by a key held in its own way, and a gold bar to carry off. A thing near its
    // place is let go of, settles there and can't be picked up again until a new round.
    public static class VaultHeist
    {
        const string RootName = "VaultHeist";
        const float Limit = 90f;
        const float NearMetres = 22f;
        const float Width = 5.6f, Height = 2.3f, Depth = 1.12f, Middle = 1.15f, HoleAcross = 0.5f, Hole = 0.8f, HoleDepth = 0.55f;
        internal const float DoorRadius = 0.62f, DoorThick = 0.12f, DoorGap = 0.03f, DoorRoll = 1.35f, DoorSeconds = 2.5f;
        internal const float TrayTop = 0.85f, BoxFloor = BoxTop + 0.03f;
        const float BoxTop = 0.75f, KeyReach = 0.22f, GoldReach = 0.3f, Astray = 0.25f, FreeFrom = 0.8f, HomingSeconds = 8f;
        internal const float RodRadius = 0.022f, BallRadius = 0.08f;
        const float RodLength = 0.3f, PlugSize = 0.12f, PlugTall = 0.18f, PlugAhead = 0.11f;
        internal const float HandleRadius = 0.017f, HandleLength = 0.16f;
        const int Gold = 3;
        static readonly Vector3 Spot = new Vector3(-48.1f, 0f, -38.9f), GoldSize = new Vector3(0.24f, 0.08f, 0.11f), BoxSpot = new Vector3(-6.6f, 0f, -13.2f), BoardSpot = new Vector3(4.9f, 0f, -5.2f);
        static readonly Vector3[] Pedestals = { new Vector3(9.2f, 0f, -9.6f), new Vector3(3.6f, 0f, -13.6f), new Vector3(-8.6f, 0f, -2.2f) };
        static readonly (string Name, string Grip, string Line, float Across, float Out)[] Locks =
        {
            ("ROD", "Cylinder", "anywhere along it", -2.15f, 0.08f), ("BALL", "Ball", "from any side", -1.4f, 0.07f), ("PLUG", "Point", "one pose, by its handle", -0.65f, 0.17f),
        };

        [MenuItem("Tools/Test Field/Experiments/Build Vault Heist")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.SetPositionAndRotation(Spot, Quaternion.Euler(0f, 180f, 0f));
            WorldSound.ImportAll();
            ExperimentParts.Part(root, "VaultBody", Body(), FacilityBuilder.MetalMaterial(), true);
            Solids(root);
            var words = ExperimentParts.Words(root, "Vault words", Locked, 2.2f, ExperimentParts.Amber, new Vector3(0f, 2.06f, -0.012f), new Vector2(5f, 0.3f), TextAlignmentOptions.Center);
            var door = ExperimentParts.Child(root, "Vault door", new Vector3(HoleAcross, Middle, -DoorGap));
            ExperimentParts.Part(door.transform, "VaultDoor", Door(), FacilityBuilder.MetalMaterial(), false);
            var shut = DoorSolid(root, "Door shut", HoleAcross);
            var parked = DoorSolid(root, "Door open", HoleAcross + DoorRoll);
            parked.enabled = false;

            var places = new List<Transform>();
            var lamps = new List<GameObject>();
            foreach (var item in Locks)
            {
                places.Add(ExperimentParts.Child(root, item.Name + " lock", new Vector3(item.Across, Middle, -item.Out)).transform);
                lamps.Add(Lamp(root, item.Name + " lamp", new Vector3(item.Across, Middle + 0.24f, -0.012f)));
                ExperimentParts.Words(root, item.Name + " words", $"{item.Name}\n<size=62%>{item.Grip} grip:\n{item.Line}</size>", 1f, Color.white, new Vector3(item.Across, Middle - 0.38f, -0.012f), new Vector2(0.68f, 0.34f), TextAlignmentOptions.Top);
            }
            places[0].localRotation = Quaternion.Euler(90f, 0f, 0f);
            var box = GetawayBox(root);
            places.Add(ExperimentParts.Child(box, "Gold place", new Vector3(0f, BoxFloor + GoldSize.y / 2f, 0f)).transform);
            lamps.Add(Lamp(box, "Gold lamp", new Vector3(0f, BoxTop - 0.09f, -0.232f)));

            var trays = Pedestals.Select((spot, index) => Tray(root, $"Pedestal {index + 1}", spot)).ToList();
            trays.Add(ExperimentParts.Child(root, "Gold shelf", new Vector3(HoleAcross, Middle - Hole / 2f, 0.38f)).transform);
            var rests = new[] { RodRadius, BallRadius, PlugTall / 2f, GoldSize.y / 2f };
            var turns = new[] { Quaternion.Euler(90f, 90f, 0f), Quaternion.identity, Quaternion.identity, Quaternion.identity };
            var things = new[] { Rod(root, "Vault rod", "steelLight", 1f, true), Ball(root, "Vault ball"), Plug(root), Bar(root) };
            for (var index = 0; index < things.Length; index++)
                things[index].transform.SetPositionAndRotation(trays[index].position + Vector3.up * rests[index], root.rotation * turns[index]);

            var board = TimedGame.Place(root, BoardSpot, 40f, "VAULT HEIST", "Push the rod, the ball and the plug into their locks.\nThen carry the gold to the getaway box.",
                "SHOWS: grabbing. Each key uses another grip of the SDK's Grab Handle. In its lock a graph makes your hand let go, then holds the key still.");
            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Game", Vector3.zero), Graph());
            TimedGame.Tell(variables, "vault", board, Limit, Pedestals.Length);
            variables.Set("things", things.ToList());
            variables.Set("bodies", things.Select(thing => thing.GetComponent<Rigidbody>()).ToList());
            variables.Set("syncs", things.Select(thing => thing.GetComponent<BSSyncedObject>()).ToList());
            variables.Set("grips", things.Select(thing => thing.GetComponents<Collider>().First()).ToList());
            variables.Set("solids", things.Select(thing => thing.GetComponents<Collider>().Last()).ToList());
            variables.Set("places", places);
            variables.Set("lamps", lamps);
            variables.Set("reaches", new List<float> { KeyReach, KeyReach, KeyReach, GoldReach });
            variables.Set("trays", trays);
            variables.Set("rests", rests.ToList());
            variables.Set("turns", turns.Select(turn => root.rotation * turn).ToList());
            variables.Set("locked", new List<bool> { false, false, false, false });
            variables.Set("answered", new List<float> { 0f, 0f, 0f, 0f });
            variables.Set("door", door.transform);
            variables.Set("shut", shut);
            variables.Set("parked", parked);
            variables.Set("wordsText", words);
            foreach (var flag in new[] { "near", "mine", "open", "wasOpen", "shutting", "goldIn" }) variables.Set(flag, false);
            foreach (var number in new[] { "opened", "homingUntil", "tray", "call" }) variables.Set(number, 0f);
            variables.Set("home", Vector3.zero);
            SoundGraphs.GiveTakes(variables, "dials", WorldSound.VaultDial);
            SoundGraphs.GiveTakes(variables, "opens", WorldSound.VaultOpen);
            SoundGraphs.GiveTakes(variables, "stops", WorldSound.DoorStop);
            variables.Set("dialSound", WorldSound.VaultDial.SourceOn(root, "Dial sound", new Vector3(0f, Middle, -0.1f)));
            variables.Set("openSound", WorldSound.VaultOpen.SourceOn(root, "Open sound", new Vector3(HoleAcross, Middle, -0.1f)));
            variables.Set("stopSound", WorldSound.DoorStop.SourceOn(root, "Stop sound", new Vector3(HoleAcross, Middle, -0.1f)));
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Vault Heist")]
        public static void Refresh() => Graph();

        const string Locked = "LOCKED: three keys", Opened = "OPEN: take the gold";

        static MeshDraft Body()
        {
            const float left = HoleAcross - Hole / 2f, right = HoleAcross + Hole / 2f, low = Middle - Hole / 2f, high = Middle + Hole / 2f, half = Width / 2f, trim = 0.07f, proud = 0.02f;
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), amber = ControlMeshes.Paint("amber"), light = ControlMeshes.Paint("steelLight");
            var draft = new MeshDraft();
            draft.StartMetal();
            Block(-half, left, 0f, Height, 0f, Depth, white);
            Block(right, half, 0f, Height, 0f, Depth, white);
            Block(left, right, 0f, low - 0.004f, 0f, Depth, white);
            Block(left, right, high, Height, 0f, Depth, white);
            Block(left, right, low, high, HoleDepth, Depth, dark);
            // The lining of the strongroom, over the four blocks' inner sides.
            Block(left, left + 0.012f, low, high - 0.012f, -0.004f, HoleDepth, dark);
            Block(right - 0.012f, right, low, high - 0.012f, -0.004f, HoleDepth, dark);
            Block(left, right, low - 0.004f, low, -0.004f, HoleDepth, dark);
            Block(left, right, high - 0.012f, high, -0.004f, HoleDepth, dark);
            draft.ChamferedBox(new Vector3(0f, 0.09f, Depth / 2f - proud), new Vector3(Width + 2f * proud, 0.18f, Depth), 0.008f, (_, __) => dark);
            draft.ChamferedBox(new Vector3(0f, Height - 0.03f, Depth / 2f - proud), new Vector3(Width + 2f * proud, trim, Depth), 0.008f, (_, __) => dark);
            draft.ChamferedBox(new Vector3(0f, 2.06f, 0f), new Vector3(Width - 0.3f, 0.32f, 0.02f), 0.004f, (_, __) => dark);
            draft.ChamferedBox(new Vector3((Locks[0].Across + Locks[2].Across) / 2f, 1.1f, 0f), new Vector3(2.3f, 1.02f, 0.02f), 0.004f, (_, __) => dark);
            // The rail the door rolls on.
            draft.ChamferedBox(new Vector3(HoleAcross + DoorRoll / 2f, Middle - DoorRadius - 0.035f, -0.08f), new Vector3(DoorRoll + 2f * DoorRadius, 0.07f, 0.2f), 0.008f, (_, __) => amber);
            var turned = Quaternion.Euler(-90f, 0f, 0f);
            foreach (var item in Locks)
            {
                draft.Placement = Matrix4x4.TRS(new Vector3(item.Across, Middle, -0.008f), turned, Vector3.one);
                draft.Turned(new[] { new Vector2(0.13f, 0f), new Vector2(0.13f, 0.03f), new Vector2(0.118f, 0.042f), new Vector2(0.095f, 0.042f), new Vector2(0.085f, 0.006f), new Vector2(0f, 0.006f) }, 32, light);
            }
            draft.Placement = Matrix4x4.identity;
            return draft;

            void Block(float fromX, float toX, float fromY, float toY, float fromZ, float toZ, Rect paint) =>
                draft.Box(new Vector3((fromX + toX) / 2f, (fromY + toY) / 2f, (fromZ + toZ) / 2f), new Vector3(toX - fromX, toY - fromY, toZ - fromZ), (_, __) => paint);
        }

        // Centred on its own axle, its front toward -Z.
        static MeshDraft Door()
        {
            const int bolts = 8, spokes = 3;
            Rect dark = ControlMeshes.Paint("steelDark"), light = ControlMeshes.Paint("steelLight"), amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            var forward = Quaternion.Euler(-90f, 0f, 0f);
            draft.Placement = Matrix4x4.Rotate(forward);
            draft.Turned(new[] { new Vector2(0f, 0f), new Vector2(DoorRadius, 0f), new Vector2(DoorRadius, DoorThick - 0.02f), new Vector2(DoorRadius - 0.02f, DoorThick), new Vector2(0.44f, DoorThick) }, 48, light);
            draft.Turned(new[] { new Vector2(0.44f, DoorThick), new Vector2(0.42f, DoorThick - 0.03f), new Vector2(0f, DoorThick - 0.03f) }, 48, dark);
            draft.Turned(new[] { new Vector2(0.09f, DoorThick - 0.03f), new Vector2(0.09f, DoorThick + 0.05f), new Vector2(0.075f, DoorThick + 0.065f), new Vector2(0f, DoorThick + 0.065f) }, 24, light);
            for (var bolt = 0; bolt < bolts; bolt++)
            {
                draft.Placement = Matrix4x4.Rotate(forward) * Matrix4x4.Translate(Quaternion.Euler(0f, 360f * bolt / bolts, 0f) * new Vector3(0f, 0f, 0.53f));
                draft.Turned(new[] { new Vector2(0.035f, DoorThick - 0.004f), new Vector2(0.035f, DoorThick + 0.014f), new Vector2(0.028f, DoorThick + 0.02f), new Vector2(0f, DoorThick + 0.02f) }, 16, dark);
            }
            for (var spoke = 0; spoke < spokes; spoke++)
            {
                draft.Placement = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 360f * spoke / spokes));
                draft.ChamferedBox(new Vector3(0f, 0.2f, -DoorThick - 0.02f), new Vector3(0.036f, 0.3f, 0.036f), 0.008f, (_, __) => amber);
            }
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        static void Solids(Transform root)
        {
            const float left = HoleAcross - Hole / 2f, right = HoleAcross + Hole / 2f, low = Middle - Hole / 2f, high = Middle + Hole / 2f, half = Width / 2f;
            Between("Left", -half, left, 0f, Height, 0f);
            Between("Right", right, half, 0f, Height, 0f);
            Between("Under", left, right, 0f, low, 0f);
            Between("Over", left, right, high, Height, 0f);
            Between("Back", left, right, low, high, HoleDepth);

            void Between(string name, float fromX, float toX, float fromY, float toY, float fromZ) =>
                ExperimentParts.Solid(root, name, new Vector3((fromX + toX) / 2f, (fromY + toY) / 2f, (fromZ + Depth) / 2f), new Vector3(toX - fromX, toY - fromY, Depth - fromZ));
        }

        static BoxCollider DoorSolid(Transform root, string name, float across)
        {
            ExperimentParts.Solid(root, name, new Vector3(across, Middle, -DoorGap - DoorThick / 2f), new Vector3(2f * DoorRadius * 0.9f, 2f * DoorRadius * 0.9f, DoorThick));
            return root.Find(name).GetComponent<BoxCollider>();
        }

        static GameObject Lamp(Transform parent, string name, Vector3 spot)
        {
            var lamp = ExperimentParts.Shape(parent, name, PrimitiveType.Cube, spot, new Vector3(0.2f, 0.03f, 0.012f), ExperimentParts.MaterialOnce("VaultLamp", "Universal Render Pipeline/Unlit", made => made.SetColor("_BaseColor", new Color(0.25f, 0.95f, 0.85f)))).gameObject;
            lamp.SetActive(false);
            return lamp;
        }

        internal static Transform Tray(Transform root, string name, Vector3 spot)
        {
            const float size = 0.42f, rim = 0.03f, lip = 0.031f;
            var stand = ExperimentParts.Child(root, name, spot).transform;
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(Vector3.up * 0.03f, new Vector3(size + 0.06f, 0.06f, size + 0.06f), 0.01f, (_, __) => dark);
            draft.ChamferedBox(Vector3.up * (TrayTop / 2f), new Vector3(size - 0.08f, TrayTop - 0.04f, size - 0.08f), 0.012f, (_, __) => white);
            draft.ChamferedBox(Vector3.up * (TrayTop - 0.02f), new Vector3(size, 0.04f, size), 0.006f, (_, __) => dark);
            foreach (var side in new[] { -1f, 1f })
            {
                draft.Box(new Vector3(side * (size - rim) / 2f, TrayTop + lip / 2f, 0f), new Vector3(rim, lip, size), (_, __) => amber);
                draft.Box(new Vector3(0f, TrayTop + lip / 2f, side * (size - rim) / 2f), new Vector3(size - 2f * rim, lip, rim), (_, __) => amber);
                ExperimentParts.Solid(stand, "Rim", new Vector3(side * (size - rim) / 2f, TrayTop + lip / 2f, 0f), new Vector3(rim, lip, size));
                ExperimentParts.Solid(stand, "Rim", new Vector3(0f, TrayTop + lip / 2f, side * (size - rim) / 2f), new Vector3(size - 2f * rim, lip, rim));
            }
            ExperimentParts.Part(stand, "VaultPedestal", draft, FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(stand, "Solid", Vector3.up * (TrayTop / 2f), new Vector3(size, TrayTop, size));
            return ExperimentParts.Child(stand, "Tray", Vector3.up * TrayTop).transform;
        }

        static Transform GetawayBox(Transform root)
        {
            const float wide = 0.62f, deep = 0.44f, wall = 0.03f, rise = 0.13f;
            // Read by someone coming from the vault.
            var box = ExperimentParts.Child(root, "Getaway box", BoxSpot, 180f).transform;
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(Vector3.up * 0.04f, new Vector3(wide, 0.08f, deep), 0.01f, (_, __) => dark);
            draft.ChamferedBox(Vector3.up * (BoxTop / 2f + 0.02f), new Vector3(wide - 0.06f, BoxTop - 0.04f, deep - 0.06f), 0.012f, (_, __) => white);
            draft.ChamferedBox(Vector3.up * (BoxTop + 0.01f), new Vector3(wide, 0.04f, deep), 0.006f, (_, __) => dark);
            draft.ChamferedBox(new Vector3(0f, BoxTop - 0.21f, -deep / 2f), new Vector3(wide - 0.04f, 0.34f, 0.02f), 0.004f, (_, __) => dark);
            foreach (var side in new[] { -1f, 1f })
            {
                Side(new Vector3(side * (wide - wall) / 2f, BoxFloor + rise / 2f, 0f), new Vector3(wall, rise, deep));
                Side(new Vector3(0f, BoxFloor + rise / 2f, side * (deep - wall) / 2f), new Vector3(wide - 2f * wall, rise, wall));
            }
            ExperimentParts.Part(box, "GetawayBox", draft, FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(box, "Solid", Vector3.up * (BoxFloor / 2f), new Vector3(wide, BoxFloor, deep));
            ExperimentParts.Words(box, "Box words", "GETAWAY BOX\n<size=70%>Gold goes in here</size>", 0.7f, Color.white, new Vector3(0f, BoxTop - 0.24f, -deep / 2f - 0.013f), new Vector2(0.56f, 0.2f), TextAlignmentOptions.Center);
            return box;

            void Side(Vector3 centre, Vector3 size)
            {
                draft.Box(centre, size, (_, __) => amber);
                ExperimentParts.Solid(box, "Side", centre, size);
            }
        }

        internal static GameObject Rod(Transform root, string name, string paint, float kilograms, bool handOver)
        {
            var rod = Loose(root, name, kilograms, BSGrabType.Cylinder, RodRadius, handOver, made =>
            {
                var shape = made.AddComponent<CapsuleCollider>();
                (shape.radius, shape.height) = (RodRadius, RodLength);
            });
            Rect dark = ControlMeshes.Paint("steelDark"), body = ControlMeshes.Paint(paint);
            var draft = new MeshDraft();
            draft.StartMetal();
            const float end = RodLength / 2f, band = 0.035f, ring = RodRadius + 0.004f;
            draft.Turned(new[] { new Vector2(0f, -end), new Vector2(RodRadius, -end), new Vector2(RodRadius, end), new Vector2(0f, end) }, 24, body);
            foreach (var side in new[] { -1f, 1f })
                draft.Turned(new[] { new Vector2(RodRadius, side * (end - band) - 0.01f), new Vector2(ring, side * (end - band) - 0.008f), new Vector2(ring, side * (end - band) + 0.008f), new Vector2(RodRadius, side * (end - band) + 0.01f) }, 24, dark);
            return Finish(rod, "VaultRod" + paint, draft, kilograms, new Vector3(0f, 0f, -RodRadius - 0.001f), Quaternion.Euler(0f, 0f, 90f));
        }

        internal static GameObject Ball(Transform root, string name)
        {
            const float kilograms = 1.5f;
            var ball = Loose(root, name, kilograms, BSGrabType.Ball, BallRadius, true, made => made.AddComponent<SphereCollider>().radius = BallRadius);
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Sphere(Vector3.zero, BallRadius, 32, 20, ControlMeshes.Paint("steelLight"));
            const float ring = BallRadius + 0.002f;
            draft.Turned(new[] { new Vector2(BallRadius - 0.002f, -0.012f), new Vector2(ring, -0.01f), new Vector2(ring, 0.01f), new Vector2(BallRadius - 0.002f, 0.012f) }, 32, ControlMeshes.Paint("amber"));
            return Finish(ball, "VaultBall", draft, kilograms, new Vector3(0f, 0.034f, -0.0745f), Quaternion.Euler(24f, 0f, 0f));
        }

        // Its origin is the middle of the handle; the block it drives ahead of the hand points along +Z.
        static GameObject Plug(Transform root)
        {
            const float kilograms = 1f, reach = 0.075f, bar = 0.022f;
            var plug = Loose(root, "Vault plug", kilograms, BSGrabType.Point, HandleRadius, true, made =>
            {
                var handle = made.AddComponent<CapsuleCollider>();
                (handle.radius, handle.height) = (HandleRadius, HandleLength);
                var block = made.AddComponent<BoxCollider>();
                (block.center, block.size) = (new Vector3(0f, 0f, PlugAhead), new Vector3(PlugSize, PlugTall, PlugSize));
            });
            Rect dark = ControlMeshes.Paint("steelDark"), amber = ControlMeshes.Paint("amber"), light = ControlMeshes.Paint("steelLight");
            var draft = new MeshDraft();
            draft.StartMetal();
            const float end = HandleLength / 2f, face = PlugAhead - PlugSize / 2f;
            draft.Turned(new[] { new Vector2(0f, 0.003f - end), new Vector2(HandleRadius, 0.003f - end), new Vector2(HandleRadius, end - 0.003f), new Vector2(0f, end - 0.003f) }, 20, dark);
            foreach (var side in new[] { -1f, 1f })
                draft.ChamferedBox(new Vector3(0f, side * (end - bar / 2f), (face + 0.01f) / 2f), new Vector3(2f * HandleRadius + 0.004f, bar, reach), 0.005f, (_, __) => dark);
            draft.ChamferedBox(new Vector3(0f, 0f, PlugAhead - 0.01f), new Vector3(PlugSize, PlugTall, PlugSize - 0.02f), 0.01f, (_, __) => amber);
            draft.ChamferedBox(new Vector3(0f, 0f, PlugAhead + 0.045f), new Vector3(0.08f, 0.08f, 0.03f), 0.006f, (_, __) => light);
            Finish(plug, "VaultPlug", draft, kilograms, new Vector3(0f, PlugTall / 2f + 0.001f, PlugAhead - 0.01f), Quaternion.Euler(90f, 0f, 0f));
            FitHandle(plug);
            return plug;
        }

        // For a thing whose origin is the middle of an upright handle like the plug's, with what it works on ahead along +Z.
        internal static void FitHandle(GameObject thing)
        {
            var grab = thing.GetComponent<BSGrababble>();
            FacilityBuilder.Set(grab, held =>
            {
                held.FindProperty("customPointPose.enabled").boolValue = true;
                held.FindProperty("customPointPose.separateLeft").boolValue = false;
            });
            GripFit.Search(grab, new GripFit.Handle(Vector3.zero, Vector3.up, HandleRadius, HandleRadius, HandleLength), Vector3.forward, 0f);
        }

        static GameObject Bar(Transform root)
        {
            const float kilograms = 5f;
            var bar = Loose(root, "Gold bar", kilograms, BSGrabType.Soft, 0.01f, true, made => made.AddComponent<BoxCollider>().size = GoldSize);
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(Vector3.zero, GoldSize, 0.014f, (_, __) => ControlMeshes.Paint("amber"));
            return Finish(bar, "GoldBar", draft, kilograms, new Vector3(0f, GoldSize.y / 2f + 0.001f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.7f, "SOFT GRIP\n");
        }

        internal static GameObject Loose(Transform root, string name, float kilograms, BSGrabType grip, float radius, bool handOver, System.Action<GameObject> shape)
        {
            var made = ExperimentParts.Child(root, name, Vector3.zero);
            made.layer = ColliderRoles.GrabbableLayer;
            shape(made);
            var body = made.AddComponent<Rigidbody>();
            body.mass = kilograms;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            FacilityBuilder.Set(made.AddComponent<BSGrababble>(), held =>
            {
                held.FindProperty("grabType").intValue = (int)grip;
                held.FindProperty("grabRadius").floatValue = radius;
            });
            FacilityBuilder.Set(made.AddComponent<BSSyncedObject>(), synced =>
            {
                synced.FindProperty("kinematicIfNotOwned").boolValue = true;
                synced.FindProperty("takeFromHand").boolValue = handOver;
                synced.FindProperty("resetAfterSeconds").floatValue = ExperimentParts.LeftBehindSeconds;
            });
            return made;
        }

        internal static GameObject Finish(GameObject thing, string mesh, MeshDraft draft, float kilograms, Vector3 label, Quaternion turn, float size = 0.32f, string before = "")
        {
            ExperimentParts.Part(thing.transform, mesh, draft, FacilityBuilder.MetalMaterial(), false);
            var words = ExperimentParts.Weight(thing.transform, $"{before}{kilograms.ToString(System.Globalization.CultureInfo.InvariantCulture)} KG", size * 0.55f, label, new Vector2(0.2f, 0.08f));
            words.transform.localRotation = turn;
            ContactShadows.AddTo(thing);
            return thing;
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/VaultHeist.asset");
            var over = writer.Either(writer.Get("won"), writer.Get("lost"));
            TimedGame.Rules(writer, "Three keys, three locks, then the gold", writer.Set("call", writer.Plus(writer.Get("call"), 1f)),
                writer.Set("homingUntil", writer.Choose(over, 0f, Homecoming.Until(writer, HomingSeconds))));
            var kept = KeepThings(writer);
            var won = writer.When(writer.Both(writer.Get("goldIn"), writer.Both(writer.Get("running"), writer.Not(writer.Get("done")))));
            var rolls = RollDoor(writer, kept);
            writer.Flow(rolls, won.enter);
            TimedGame.Win(writer, writer.InOrder(won.ifTrue, writer.Set("goldIn", false)));
            writer.Flow(won.ifFalse, writer.Set("goldIn", false).assign);
            return writer.Save();
        }

        // Every copy works out alike what lies in its place; the owner's copy alone moves a piece.
        static ControlOutput KeepThings(GraphWriter writer)
        {
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("things"), each.collection);
            writer.Flow(Resting.Frames(writer, NearMetres, writer.Either(writer.Get("running"), writer.IsMore(writer.Get("homingUntil"), SoundGraphs.Now(writer)))), each.enter);
            ValueOutput Of(string list) => writer.Item(writer.Get(list), each.currentIndex);
            ValueOutput PlaceOf(ValueOutput transform) => writer.Read(typeof(Transform), "position", transform);
            ValueOutput Self() => writer.Read(typeof(GameObject), "transform", each.currentItem);
            ValueOutput Apart(ValueOutput from, ValueOutput to) => writer.Call(typeof(Vector3), "Distance", new[] { typeof(Vector3), typeof(Vector3) }, null, from, to).result;
            ValueOutput IsKey() => writer.IsMore((float)Gold - 0.5f, each.currentIndex);
            SetMember Hold(object how) => writer.Write(typeof(Rigidbody), "constraints", Of("bodies"), how);
            Unit[] Put(ValueOutput place, ValueOutput turn) => Homecoming.Place(writer, Self(), Of("bodies"), place, turn);
            ReleaseGrab LetGo() => Homecoming.LetGo(writer, each.currentItem);
            var pressedHere = Homecoming.PressedHere(writer, HomingSeconds);

            // Each round lays the keys out on the next pedestals.
            var tray = writer.Set("tray", writer.Choose(IsKey(), writer.Maths("Repeat", writer.Plus(each.currentIndex, writer.Get("round")), (float)Gold), (float)Gold));
            var trayIndex = writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Get("tray")).result;
            var home = writer.Set("home", writer.Sum(PlaceOf(writer.Item(writer.Get("trays"), trayIndex)), writer.Scaled(Vector3.up, Of("rests"))));
            var mine = writer.Set("mine", writer.Call(typeof(BSSyncedObject), "_DoIOwn", System.Type.EmptyTypes, Of("syncs")).result);
            var near = writer.Set("near", writer.IsMore(Of("reaches"), Apart(PlaceOf(Self()), PlaceOf(Of("places")))));
            // A call home counts until the piece has been seen there, so a slow change of owner delays it and a quick hand keeps what it takes.
            var called = writer.When(writer.Both(writer.IsMore(writer.Get("homingUntil"), SoundGraphs.Now(writer)), writer.IsMore(writer.Get("call"), Of("answered"))));
            writer.Flow(writer.InOrder(each.body, tray, home, mine, near), called.enter);
            var homing = writer.When(writer.IsMore(Apart(PlaceOf(Self()), writer.Get("home")), Astray));
            writer.Flow(called.ifTrue, homing.enter);
            var answers = writer.SetItem(writer.Get("answered"), each.currentIndex, writer.Get("call"));
            writer.Flow(homing.ifFalse, answers.enter);

            var handsAreOff = writer.When(Homecoming.HandsAreOff(writer, "homingUntil", HomingSeconds));
            var sends = writer.When(writer.Get("mine"));
            writer.Flow(writer.InOrder(homing.ifTrue, LetGo(), writer.SetItem(writer.Get("locked"), each.currentIndex, false), Lit(false)), handsAreOff.enter);
            writer.Flow(handsAreOff.ifTrue, sends.enter);
            InvokeMember Take() => writer.Call(typeof(BSSyncedObject), "_TakeOwnership", System.Type.EmptyTypes, Of("syncs"));
            var takes = writer.When(writer.Both(pressedHere, Homecoming.OwnerIsLate(writer, "homingUntil", HomingSeconds)));
            writer.Flow(sends.ifFalse, takes.enter);
            writer.InOrder(takes.ifTrue, Take());
            var moves = writer.When(writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", Of("bodies"))));
            writer.Flow(writer.InOrder(writer.InOrder(sends.ifTrue, Hold(RigidbodyConstraints.None)), Put(writer.Get("home"), Of("turns"))), moves.enter);
            writer.InOrder(moves.ifTrue, writer.Write(typeof(Rigidbody), "linearVelocity", Of("bodies"), Vector3.zero), writer.Write(typeof(Rigidbody), "angularVelocity", Of("bodies"), Vector3.zero));
            // A thing can be this copy's and still lie fixed, until it is claimed.
            writer.InOrder(moves.ifFalse, Take());

            // The gold can be reached once the door is open, and anywhere it has been carried to.
            var free = writer.Both(writer.Not(writer.Get("near")), writer.Either(IsKey(), writer.Either(writer.IsMore(writer.Get("opened"), 0.9f), writer.IsMore(Apart(PlaceOf(Self()), writer.Get("home")), FreeFrom))));
            var inPlace = writer.When(writer.Get("near"));
            var grips = writer.Write(typeof(Collider), "enabled", Of("grips"), free);
            foreach (var way in new[] { called.ifFalse, answers.exit }) writer.Flow(way, grips.assign);
            writer.Flow(writer.InOrder(grips.assigned, writer.Write(typeof(Collider), "enabled", Of("solids"), free)), inPlace.enter);

            var arrives = writer.When(writer.Not(Of("locked")));
            writer.Flow(inPlace.ifTrue, arrives.enter);
            var arrived = writer.InOrder(arrives.ifTrue, LetGo(), writer.SetItem(writer.Get("locked"), each.currentIndex, true), Lit(true),
                writer.Set("goldIn", writer.Either(writer.Get("goldIn"), writer.Both(writer.Not(IsKey()), writer.Get("mine")))),
                writer.Write(typeof(Transform), "position", SoundGraphs.TransformOf(writer, "dialSound"), PlaceOf(Of("places"))));
            var settled = SoundGraphs.Play(writer, arrived, "dialSound", "dials", WorldSound.VaultDial.Volume);
            var settles = writer.When(writer.Get("mine"));
            foreach (var way in new[] { arrives.ifFalse, settled }) writer.Flow(way, settles.enter);
            writer.InOrder(writer.InOrder(settles.ifTrue, Hold(RigidbodyConstraints.FreezeAll)), Put(PlaceOf(Of("places")), writer.Read(typeof(Transform), "rotation", Of("places"))));

            // Without its collider the gold would fall through its shelf behind the shut door.
            var leaves = writer.When(Of("locked"));
            writer.Flow(writer.InOrder(inPlace.ifFalse, Hold(writer.Choose(free, RigidbodyConstraints.None, RigidbodyConstraints.FreezeAll))), leaves.enter);
            writer.InOrder(leaves.ifTrue, writer.SetItem(writer.Get("locked"), each.currentIndex, false), Lit(false));
            return each.exit;

            InvokeMember Lit(bool on) => writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, Of("lamps"), on);
        }

        static ControlOutput RollDoor(GraphWriter writer, ControlOutput from)
        {
            ValueOutput In(int key) => writer.Item(writer.Get("locked"), key);
            var open = writer.Set("open", writer.Both(In(0), writer.Both(In(1), In(2))));
            var turnsOver = writer.When(writer.Not(writer.IsSame(writer.Get("open"), writer.Get("wasOpen"))));
            writer.Flow(writer.InOrder(from, open), turnsOver.enter);
            var opens = writer.When(writer.Get("open"));
            writer.Flow(writer.InOrder(turnsOver.ifTrue, writer.Set("wasOpen", writer.Get("open")), writer.Set("shutting", writer.Not(writer.Get("open"))),
                writer.Write(typeof(TMP_Text), "text", writer.Get("wordsText"), writer.Choose(writer.Get("open"), Opened, Locked))), opens.enter);
            var said = SoundGraphs.Play(writer, opens.ifTrue, "openSound", "opens", WorldSound.VaultOpen.Volume);
            var opened = SoundGraphs.Ease(writer, "opened", writer.Choose(writer.Get("open"), 1f, 0f), 1f / DoorSeconds);
            foreach (var way in new[] { said, opens.ifFalse, turnsOver.ifFalse }) writer.Flow(way, opened.assign);
            var lands = writer.When(writer.Both(writer.Get("shutting"), writer.IsMore(0.001f, writer.Get("opened"))));
            writer.Flow(opened.assigned, lands.enter);
            var landed = SoundGraphs.Play(writer, writer.InOrder(lands.ifTrue, writer.Set("shutting", false)), "stopSound", "stops", WorldSound.DoorStop.Volume);
            var share = writer.Maths("SmoothStep", 0f, 1f, writer.Get("opened"));
            var turn = writer.Call(typeof(Quaternion), "AngleAxis", new[] { typeof(float), typeof(Vector3) }, null, writer.Times(share, -DoorRoll / DoorRadius * Mathf.Rad2Deg), Vector3.forward).result;
            var roll = writer.Write(typeof(Transform), "localPosition", writer.Get("door"), writer.Sum(new Vector3(HoleAcross, Middle, -DoorGap), writer.Scaled(Vector3.right * DoorRoll, share)));
            foreach (var way in new[] { landed, lands.ifFalse }) writer.Flow(way, roll.assign);
            return writer.InOrder(roll.assigned, writer.Write(typeof(Transform), "localRotation", writer.Get("door"), turn), writer.Write(typeof(Collider), "enabled", writer.Get("shut"), writer.IsMore(0.02f, writer.Get("opened"))),
                writer.Write(typeof(Collider), "enabled", writer.Get("parked"), writer.IsMore(writer.Get("opened"), 0.98f)));
        }
    }
}
