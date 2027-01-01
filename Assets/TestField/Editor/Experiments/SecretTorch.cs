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
    // Area 07: a hand lamp whose light shows ink nobody sees without it. Three panels hide a number each, and a lock takes the
    // three. A graph hands the lamp's place and aim to the panels' shader; every copy works that out from the synced lamp.
    public static class SecretTorch
    {
        const string RootName = "SecretTorch", Goal = "Find three hidden numbers with the lamp", SignShader = "TestField/SecretSign", Picture = "Assets/TestField/Textures/SecretSigns.png";
        const float Limit = 120f;
        const float NearMetres = 15f;
        const int Signs = 3, Numbers = 6;
        // The lamp is lit wherever it is but on its stand, so nothing about it has to be sent.
        const float OffStand = 0.1f, HomingSeconds = 4f, AskEvery = 0.5f;
        const float FoundReach = 5f, FoundCosine = 0.991f;
        const float LampKilograms = 0.8f, HeadAhead = 0.11f, HeadTall = 0.17f, LensAhead = 0.186f, LensRadius = 0.045f, BeamLength = 1.2f, BeamEnd = 0.24f;
        const float PanelMiddle = 1.45f, SignMiddle = -0.1f;
        static readonly Vector2 PanelSize = new Vector2(2.2f, 1.5f), PanelFace = PanelSize - 0.07f * Vector2.one, SignStep = new Vector2(0.36f, 0.3f);
        static readonly Vector3 Spot = new Vector3(22f, 0f, 40f), LampSpot = new Vector3(-1.6f, 0f, -0.7f), LockSpot = new Vector3(-3.9f, 0f, 0f);
        static readonly string[] Places = { "1ST", "2ND", "3RD" };
        static readonly (Vector3 At, float Turn)[] Panels = { (new Vector3(5.2f, 0f, 4.6f), 90f), (new Vector3(-5f, 0f, 9.6f), -90f), (new Vector3(1.8f, 0f, 13.2f), 0f) };

        [MenuItem("Tools/Test Field/Experiments/Build Secret Torch")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.SetPositionAndRotation(Spot, Quaternion.Euler(0f, ExperimentParts.FacingEastAreaEntrance, 0f));
            WorldSound.ImportAll();
            ImportPicture();
            var signs = Panels.Select((panel, index) => Panel(root, index, panel.At, panel.Turn)).ToList();
            var (buttons, digits, place) = Lock(root);
            var lamp = Lamp(root, VaultHeist.Tray(root, "Lamp stand", LampSpot));
            var lens = ExperimentParts.Child(lamp.transform, "Lens", Vector3.forward * LensAhead).transform;
            var light = ExperimentParts.Child(lens, "Light", Vector3.zero);
            ExperimentParts.Part(light.transform, "SecretLampGlow", Disc(), ExperimentParts.MaterialOnce("SecretLampGlow", "Universal Render Pipeline/Unlit", made => made.SetColor("_BaseColor", new Color(0.8f, 0.72f, 1f))), false);
            ExperimentParts.Part(light.transform, "SecretLampBeam", Beam(), ExperimentParts.MaterialOnce("SecretLampBeam", "TestField/LampBeam", made => made.SetFloat("_Length", BeamLength)), false);
            light.SetActive(false);
            var board = TimedGame.Place(root, new Vector3(3f, 0f, 0f), 0f, "SECRET TORCH", "Take the lamp and shine it on the three dark panels.\nEach hides a number. Set all three on the lock.",
                "The lamp lights up when you lift it. One can search while another\nsets the lock. SHOWS: a graph tells a shader where the lamp is\nand where it points, and the shader draws the ink.");

            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Game", Vector3.zero), Graph());
            TimedGame.Tell(variables, "torch", board, Limit, Numbers * Numbers * Numbers);
            variables.Set("lamp", lamp);
            variables.Set("body", lamp.GetComponent<Rigidbody>());
            variables.Set("sync", lamp.GetComponent<BSSyncedObject>());
            variables.Set("lens", lens);
            variables.Set("light", light);
            variables.Set("home", lamp.transform.position);
            variables.Set("homeTurn", lamp.transform.rotation);
            variables.Set("signs", signs);
            variables.Set("signLooks", signs.Select(sign => (Renderer)sign.GetComponentInChildren<MeshRenderer>()).ToList());
            variables.Set("signSpots", Enumerable.Repeat(Vector3.zero, Signs).ToList());
            variables.Set("numbers", Enumerable.Repeat(0f, Signs).ToList());
            variables.Set("found", Enumerable.Repeat(false, Signs).ToList());
            variables.Set("wheels", Enumerable.Repeat(0f, Signs).ToList());
            variables.Set("digits", digits);
            for (var wheel = 0; wheel < Signs; wheel++)
            {
                variables.Set($"wheel{wheel}Button", buttons[wheel].Target);
                variables.Set($"wheel{wheel}Cap", buttons[wheel].Cap);
            }
            foreach (var flag in new[] { "lit", "wasLit", "turnedHere" }) variables.Set(flag, false);
            foreach (var number in new[] { "homeUntil", "askedAt" }) variables.Set(number, 0f);
            foreach (var sound in new[] { WorldSound.TorchClick, WorldSound.SecretFound, WorldSound.VaultDial }) SoundGraphs.GiveTakes(variables, sound.Name, sound);
            variables.Set("clickSound", WorldSound.TorchClick.SourceOn(lens, "Lamp sound", Vector3.zero));
            variables.Set("foundSound", WorldSound.SecretFound.SourceOn(root, "Found sound", Vector3.zero));
            variables.Set("dialSound", WorldSound.VaultDial.SourceOn(place, "Dial sound", Vector3.up * PanelMiddle));
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Secret Torch")]
        public static void Refresh() => Graph();

        static void ImportPicture()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Picture);
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        // Returns the spot the ink is measured from, its forward pointing into the panel.
        static Transform Panel(Transform root, int index, Vector3 at, float turn)
        {
            var panel = ExperimentParts.Child(root, $"Panel {index + 1}", at, turn).transform;
            ExperimentParts.Part(panel, "SecretPanelStand", BoardMeshes.Standing(PanelSize, PanelMiddle, PanelSize.x - 0.22f, 2.01f), FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(panel, "Solid", new Vector3(0f, PanelMiddle, BoardMeshes.HousingDepth / 2f), new Vector3(PanelSize.x, PanelSize.y, BoardMeshes.HousingDepth));
            ExperimentParts.Words(panel, "Title", $"{Places[index]} NUMBER", 0.8f, ExperimentParts.OffWhite, new Vector3(0f, 2.08f, BoardMeshes.WordsDepth), new Vector2(PanelSize.x - 0.22f, 0.12f), TextAlignmentOptions.Left);
            var sign = ExperimentParts.Child(panel, "Sign", new Vector3(0f, PanelMiddle + SignMiddle, BoardMeshes.WordsDepth)).transform;
            var room = new MeshDraft();
            room.Face(Vector3.down * SignMiddle, Vector3.back, Vector3.up, PanelFace.x, PanelFace.y, new Rect(0f, 0f, 1f, 1f));
            ExperimentParts.Part(sign, "SecretInk", room, ExperimentParts.MaterialOnce("SecretInk", SignShader, made => made.SetTexture("_Signs", AssetDatabase.LoadAssetAtPath<Texture2D>(Picture))), false);
            return sign;
        }

        static (ControlParts.PushButton[] Buttons, List<TMP_Text> Digits, Transform Place) Lock(Transform root)
        {
            const float width = 1.3f, height = 0.75f, middle = 1.55f, spread = 0.24f, column = 0.36f;
            var place = ExperimentParts.Child(root, "Lock", LockSpot).transform;
            ExperimentParts.Part(place, "SecretLockStand", BoardMeshes.Standing(new Vector2(width, height), middle, width - 0.18f, 1.76f), FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(place, "Solid", new Vector3(0f, middle, BoardMeshes.HousingDepth / 2f), new Vector3(width, height, BoardMeshes.HousingDepth));
            Print("Title", "THE LOCK", 0.8f, ExperimentParts.OffWhite, 0f, 1.83f, width - 0.18f);
            var digits = new List<TMP_Text>();
            for (var wheel = 0; wheel < Signs; wheel++)
            {
                var across = (wheel - (Signs - 1) / 2f) * column;
                digits.Add(Print($"Wheel {wheel + 1}", "-", 3.4f, Color.white, across, 1.52f, column));
                Print($"Wheel {wheel + 1} title", Places[wheel], 0.55f, ExperimentParts.Amber, across, 1.27f, column);
            }
            var spots = Enumerable.Range(0, Signs).Select(wheel => (wheel - (Signs - 1) / 2f) * spread).ToArray();
            var console = ControlParts.Console(place, "SecretLockConsole", new Vector3(0f, 0f, -0.6f), 0.86f, spots);
            return (spots.Select((across, wheel) => ControlParts.Button(console, $"Wheel {wheel + 1}", Places[wheel], across, "amber", ControlMeshes.Icon.Plain)).ToArray(), digits, place);

            TextMeshPro Print(string name, string words, float size, Color colour, float across, float up, float room) =>
                ExperimentParts.Words(place, name, words, size, colour, new Vector3(across, up, BoardMeshes.WordsDepth), new Vector2(room, size * 0.14f), TextAlignmentOptions.Center);
        }

        // Held like the vault's plug: its origin is the middle of the handle, its light points along +Z.
        static GameObject Lamp(Transform root, Transform tray)
        {
            const float end = VaultHeist.HandleLength / 2f, radius = VaultHeist.HandleRadius, bar = 0.022f, wide = 0.12f, deep = 0.1f, back = HeadAhead - deep / 2f, front = HeadAhead + deep / 2f;
            var lamp = VaultHeist.Loose(root, "Hand lamp", LampKilograms, BSGrabType.Point, radius, true, made =>
            {
                var handle = made.AddComponent<CapsuleCollider>();
                (handle.radius, handle.height) = (radius, VaultHeist.HandleLength);
                var head = made.AddComponent<BoxCollider>();
                (head.center, head.size) = (new Vector3(0f, 0f, HeadAhead + 0.01f), new Vector3(wide, HeadTall, deep + 0.02f));
            });
            Rect dark = ControlMeshes.Paint("steelDark"), amber = ControlMeshes.Paint("amber"), light = ControlMeshes.Paint("steelLight"), white = ControlMeshes.Paint("wallPanel");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Turned(new[] { new Vector2(0f, 0.003f - end), new Vector2(radius, 0.003f - end), new Vector2(radius, end - 0.003f), new Vector2(0f, end - 0.003f) }, 20, dark);
            foreach (var side in new[] { -1f, 1f })
                draft.ChamferedBox(new Vector3(0f, side * (end - bar / 2f), (back + 0.01f) / 2f), new Vector3(2f * radius + 0.004f, bar, back + 0.03f), 0.005f, (_, __) => dark);
            draft.ChamferedBox(new Vector3(0f, 0f, HeadAhead), new Vector3(wide, HeadTall, deep), 0.012f, (_, __) => white);
            draft.Placement = Matrix4x4.TRS(Vector3.forward * front, Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            const float rim = LensRadius + 0.01f, proud = LensAhead + 0.006f - front;
            draft.Turned(new[] { new Vector2(rim, -0.004f), new Vector2(rim, proud - 0.003f), new Vector2(rim - 0.003f, proud), new Vector2(LensRadius, proud), new Vector2(LensRadius, 0.012f) }, 32, amber);
            draft.Turned(new[] { new Vector2(LensRadius, 0.012f), new Vector2(0f, 0.012f) }, 32, light);
            draft.Placement = Matrix4x4.identity;
            VaultHeist.Finish(lamp, "SecretLamp", draft, LampKilograms, new Vector3(0f, HeadTall / 2f + 0.001f, HeadAhead), Quaternion.Euler(90f, 0f, 0f));
            VaultHeist.FitHandle(lamp);
            lamp.transform.SetPositionAndRotation(tray.position + Vector3.up * (HeadTall / 2f) - root.forward * (HeadAhead / 2f), root.rotation);
            return lamp;
        }

        static MeshDraft Disc()
        {
            var draft = new MeshDraft();
            draft.Placement = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
            draft.Turned(new[] { new Vector2(LensRadius, 0f), new Vector2(0f, 0f) }, 32, new Rect(0f, 0f, 1f, 1f));
            return draft;
        }

        static MeshDraft Beam()
        {
            var draft = new MeshDraft();
            draft.Placement = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
            draft.Turned(new[] { new Vector2(LensRadius, 0f), new Vector2(BeamEnd, BeamLength) }, 40, new Rect(0f, 0f, 1f, 1f), true);
            return draft;
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/SecretTorch.asset");
            TimedGame.Rules(writer, Goal, HideNumbers(writer).Prepend(writer.Set("turnedHere", false)).ToArray());
            StartAgain(writer);
            for (var wheel = 0; wheel < Signs; wheel++) Turn(writer, wheel);
            var awake = Resting.Frames(writer, NearMetres, writer.Either(writer.Get("lit"), Homecoming.IsCalled(writer, "homeUntil")));
            var frame = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(awake, frame.enter);
            Shine(writer, frame.multiOutputs[0]);
            SendHome(writer, frame.multiOutputs[1]);
            return writer.Save();
        }

        // The round's number holds all three, so every copy hides the same ones, a late joiner's too. A question mark stands there between rounds.
        static IEnumerable<Unit> HideNumbers(GraphWriter writer)
        {
            var round = writer.Get("round");
            var played = writer.Either(writer.Get("running"), writer.Either(writer.Get("won"), writer.Get("lost")));
            for (var sign = 0; sign < Signs; sign++)
            {
                var number = writer.Plus(writer.Maths("Repeat", writer.Maths("Floor", writer.Times(writer.Plus(round, 0.1f), 1f / Mathf.Pow(Numbers, sign))), (float)Numbers), 1f);
                ValueOutput Step(float factor, float offset, float steps) => writer.Subtract(writer.Maths("Repeat", writer.Plus(writer.Times(round, factor), offset), steps), (steps - 1f) / 2f);
                var spot = writer.Sum(writer.Scaled(Vector3.right * SignStep.x, Step(7f, 3f * sign, 5f)), writer.Scaled(Vector3.up * SignStep.y, Step(5f, 2f * sign, 3f)));
                yield return writer.SetItem(writer.Get("found"), sign, false);
                yield return writer.SetItem(writer.Get("numbers"), sign, writer.Choose(played, number, 0f));
                yield return writer.SetItem(writer.Get("signSpots"), sign, spot);
                yield return writer.Call(typeof(Material), "SetVector", new[] { typeof(string), typeof(Vector4) }, writer.Read(typeof(Renderer), "material", writer.Item(writer.Get("signLooks"), sign)),
                    "_Sign", writer.Sum(writer.Item(writer.Get("signSpots"), sign), writer.Scaled(Vector3.forward, writer.Item(writer.Get("numbers"), sign))));
            }
        }

        static void StartAgain(GraphWriter writer)
        {
            foreach (var button in new[] { "startButton", "resetButton" })
            {
                var click = writer.Add(new OnClick());
                writer.Feed(writer.Get(button), click.banterPlayerEvents);
                writer.InOrder(click.trigger, Enumerable.Range(0, Signs).Select(wheel => (Unit)TimedGame.Store(writer, $"wheel{wheel}", "0")).ToArray());
            }
            writer.InOrder(Homecoming.OnReset(writer), LetGo(writer), writer.Set("homeUntil", Homecoming.Until(writer, HomingSeconds)));
        }

        static void Turn(GraphWriter writer, int wheel)
        {
            var playing = writer.Both(writer.Get("running"), writer.Not(writer.Get("done")));
            ValueOutput Shown(int which) => writer.Item(writer.Get("wheels"), which);
            ControlParts.SinkWhenPressed(writer, $"wheel{wheel}Button", $"wheel{wheel}Cap");
            var click = writer.Add(new OnClick());
            writer.Feed(writer.Get($"wheel{wheel}Button"), click.banterPlayerEvents);
            var counts = writer.When(playing);
            writer.Flow(click.trigger, counts.enter);
            // Its own copy counts on at once, so quick presses don't wait for the room.
            writer.InOrder(counts.ifTrue, writer.Set("turnedHere", true), writer.SetItem(writer.Get("wheels"), wheel, writer.Plus(writer.Maths("Repeat", Shown(wheel), (float)Numbers), 1f)),
                TimedGame.Store(writer, $"wheel{wheel}", writer.Reading("", Shown(wheel), "")));

            var (from, value) = TimedGame.Changed(writer, $"wheel{wheel}");
            var words = writer.Choose(writer.IsMore(Shown(wheel), 0.5f), writer.Reading("", Shown(wheel), ""), "-");
            var shown = writer.InOrder(from, writer.SetItem(writer.Get("wheels"), wheel, TimedGame.Number(writer, value)),
                writer.Write(typeof(TMP_Text), "text", writer.Item(writer.Get("digits"), wheel), words));
            var clicked = SoundGraphs.Play(writer, shown, "dialSound", WorldSound.VaultDial.Name, writer.Choose(writer.IsMore(Shown(wheel), 0.5f), WorldSound.VaultDial.Volume, 0f));
            ValueOutput Fits(int which) => writer.IsSame(Shown(which), writer.Item(writer.Get("numbers"), which));
            var opens = writer.When(writer.Both(writer.Both(playing, writer.Get("turnedHere")), Enumerable.Range(0, Signs).Select(Fits).Aggregate((all, one) => writer.Both(all, one))));
            writer.Flow(clicked, opens.enter);
            TimedGame.Win(writer, opens.ifTrue);
        }

        static void Shine(GraphWriter writer, ControlOutput start)
        {
            var from = writer.Read(typeof(Transform), "position", writer.Get("lens"));
            var way = writer.Read(typeof(Transform), "forward", writer.Get("lens"));
            InvokeMember Tell(string name, ValueOutput vector) => writer.Call(typeof(Shader), "SetGlobalVector", new[] { typeof(string), typeof(Vector4) }, null, name, vector);
            var frame = writer.InOrder(start, writer.Set("lit", writer.IsMore(FromHome(writer), OffStand)),
                Tell("_TorchSpot", from), Tell("_TorchWay", writer.Scaled(way, writer.Choose(writer.Get("lit"), 1f, 0f))));
            var switched = writer.When(writer.Not(writer.IsSame(writer.Get("lit"), writer.Get("wasLit"))));
            writer.Flow(frame, switched.enter);
            var clicked = SoundGraphs.Play(writer, writer.InOrder(switched.ifTrue, writer.Set("wasLit", writer.Get("lit")),
                writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get("light"), writer.Get("lit"))), "clickSound", WorldSound.TorchClick.Name, WorldSound.TorchClick.Volume);

            var looks = writer.When(writer.Both(writer.Get("lit"), writer.Get("running")));
            foreach (var onward in new[] { clicked, switched.ifFalse }) writer.Flow(onward, looks.enter);
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("signs"), each.collection);
            writer.Flow(looks.ifTrue, each.enter);
            var spot = writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, each.currentItem, writer.Item(writer.Get("signSpots"), each.currentIndex)).result;
            var ray = writer.Less(spot, from);
            var aimed = writer.IsMore(writer.Dot(ray, way), writer.Times(writer.Length(ray), FoundCosine));
            var before = writer.IsMore(writer.Dot(ray, writer.Read(typeof(Transform), "forward", each.currentItem)), 0f);
            var finds = writer.When(writer.Both(writer.Not(writer.Item(writer.Get("found"), each.currentIndex)), writer.Both(writer.IsMore(FoundReach, writer.Length(ray)), writer.Both(aimed, before))));
            writer.Flow(each.body, finds.enter);
            SoundGraphs.Play(writer, writer.InOrder(finds.ifTrue, writer.SetItem(writer.Get("found"), each.currentIndex, true),
                writer.Write(typeof(Transform), "position", SoundGraphs.TransformOf(writer, "foundSound"), spot)), "foundSound", WorldSound.SecretFound.Name, WorldSound.SecretFound.Volume, 0f);
        }

        static ValueOutput FromHome(GraphWriter writer) =>
            writer.Length(writer.Less(writer.Read(typeof(Transform), "position", writer.Read(typeof(GameObject), "transform", writer.Get("lamp"))), writer.Get("home")));

        static ReleaseGrab LetGo(GraphWriter writer) => Homecoming.LetGo(writer, writer.Get("lamp"));

        static void SendHome(GraphWriter writer, ControlOutput from)
        {
            var due = writer.When(Homecoming.IsCalled(writer, "homeUntil"));
            writer.Flow(from, due.enter);
            var isAway = writer.When(writer.IsMore(FromHome(writer), OffStand));
            writer.Flow(due.ifTrue, isAway.enter);
            writer.InOrder(isAway.ifFalse, writer.Set("homeUntil", 0f));
            var handsAreOff = writer.When(Homecoming.HandsAreOff(writer, "homeUntil", HomingSeconds));
            writer.Flow(writer.InOrder(isAway.ifTrue, LetGo(writer)), handsAreOff.enter);

            // A lamp whose holder left can be this copy's already and still wait to be taken.
            var free = writer.When(writer.Both(TimedGame.Owns(writer, "sync"), writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", writer.Get("body")))));
            writer.Flow(handsAreOff.ifTrue, free.enter);
            var asks = writer.When(writer.Both(Homecoming.OwnerIsLate(writer, "homeUntil", HomingSeconds), writer.IsMore(SoundGraphs.Now(writer), writer.Get("askedAt"))));
            writer.Flow(free.ifFalse, asks.enter);
            writer.InOrder(asks.ifTrue, writer.Set("askedAt", writer.Plus(SoundGraphs.Now(writer), AskEvery)), TimedGame.TakeOwnership(writer, "sync"));
            TimedGame.PutBack(writer, writer.InOrder(free.ifTrue, writer.Call(typeof(Rigidbody), "MoveRotation", new[] { typeof(Quaternion) }, writer.Get("body"), writer.Get("homeTurn")),
                writer.Write(typeof(Transform), "rotation", writer.Read(typeof(GameObject), "transform", writer.Get("lamp")), writer.Get("homeTurn"))), writer.Get("body"), writer.Get("home"));
        }
    }
}
