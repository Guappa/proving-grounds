using System.Collections.Generic;
using System.Linq;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Area 10: three gold pieces on the pool's deep floor, to be brought up to the boat wherever it floats. A piece that reaches
    // the boat waits under the pool while the boat shows its double on the deck, so nothing loose has to ride along.
    public static class TreasureDive
    {
        const string RootName = "TreasureDive", BoatPath = "TestBoat/Boat", HoldName = "Treasure hold";
        const float Limit = 90f, DeepFloor = -2.5f, SunkenTo = -8f, HomingSeconds = 8f, Astray = 0.25f, NearMetres = 30f;
        const string ShinePath = "Assets/TestField/Textures/GoldShine.png";
        static readonly string[] MeshNames = { "TreasureBar", "TreasureCoin", "TreasureCup" };
        static readonly Vector3 PoolMiddle = new Vector3(-19f, 0f, 89f);
        // A hand at the water's surface beside a float reaches the boat, and a piece under its keel does not.
        const float BoatReach = 1.5f, LowestAtBoat = -0.35f;
        // Large enough to be spotted from the pool's edge through moving water.
        const float Enlarged = 1.45f;
        const float SideDeck = 0.52f, SideDeckTop = 0.3f;
        const int Pieces = 3;
        static readonly Vector3 BoardSpot = new Vector3(-20f, 0f, 81.4f);

        // Where the pieces lie on the deep floor, x and z, a row for each round.
        static readonly Vector2[][] Dives =
        {
            new[] { new Vector2(-23f, 92.5f), new Vector2(-27.5f, 85f), new Vector2(-31.2f, 93.2f) },
            new[] { new Vector2(-31.5f, 84.6f), new Vector2(-24f, 88.8f), new Vector2(-28.5f, 93.4f) },
            new[] { new Vector2(-22.8f, 84.8f), new Vector2(-31f, 89f), new Vector2(-25.8f, 93.3f) },
        };

        [MenuItem("Tools/Test Field/Experiments/Build Treasure Dive")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            WorldSound.ImportAll();
            var pieces = new[] { Bar(root), Coin(root), Cup(root) };
            var homes = Dives.SelectMany(dive => dive.Select((spot, piece) => new Vector3(spot.x, DeepFloor + RestOf(pieces[piece]), spot.y))).ToList();
            for (var piece = 0; piece < Pieces; piece++) pieces[piece].transform.position = homes[piece];

            var boat = GameObject.Find(BoatPath).transform;
            var board = TimedGame.Place(root, BoardSpot, 0f, "TREASURE DIVE", "Dive for three gold pieces on the pool's deep floor.\nBring each one up and touch the boat with it.",
                "PC: look down and hold W to dive, click to grab. One can steer the boat.\nSHOWS: swimming by a graph, a boat held up by the water, and things carried from one to the other.");
            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Game", Vector3.zero), Graph());
            TimedGame.Tell(variables, "dive", board, Limit, Dives.Length);
            variables.Set("boat", boat);
            variables.Set("things", pieces.ToList());
            variables.Set("bodies", pieces.Select(piece => piece.GetComponent<Rigidbody>()).ToList());
            variables.Set("syncs", pieces.Select(piece => piece.GetComponent<BSSyncedObject>()).ToList());
            variables.Set("solids", pieces.Select(piece => piece.GetComponent<Collider>()).ToList());
            SharedMarks.Tell(variables, root, Hold(boat, pieces), WorldSound.TreasureLift);
            variables.Set("homes", homes);
            variables.Set("answered", new List<float> { 0f, 0f, 0f });
            variables.Set("mine", false);
            foreach (var number in new[] { "homingUntil", "call" }) variables.Set(number, 0f);
            variables.Set("home", Vector3.zero);
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Treasure Dive")]
        public static void Refresh() => Graph();

        [MenuItem("Tools/Test Field/Experiments/Shine Treasures")]
        public static void Shine()
        {
            foreach (var part in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(item => MeshNames.Contains(item.name.Replace(" aboard", "")) || item.transform.parent != null && item.transform.parent.name == HoldName)) part.sharedMaterial = Look();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        // As Rubber Duck Idle's gold: the shine is a drawing of its own, so it needs no reflection probe and holds under water too. Added, as multiplying turns gold to bronze. The base is deeper than there, as daylight would drown the shine.
        static Material Look() => ExperimentParts.MaterialOnce("TreasureGold", "BS/Mobile/MatCap Lit", look =>
        {
            look.SetColor("_BaseColor", new Color32(0xCE, 0x8E, 0x1E, 0xFF));
            look.SetTexture("_Matcap", AssetDatabase.LoadAssetAtPath<Texture2D>(ShinePath));
            look.SetColor("_MatcapColor", new Color(1f, 0.9f, 0.62f, 0.8f));
            look.SetFloat("_MatcapMode", 0f);
            look.SetFloat("_MatcapBorder", 0.49f);
            look.SetFloat("_VertexColor", 0f);
            look.SetFloat("_RenderMode", 0f);
            BS.MobileShaders.SetupKeywordsAndRenderState(look);
        });

        static float RestOf(GameObject piece) => piece.GetComponent<BoxCollider>().size.y / 2f + 0.002f;

        static GameObject Bar(Transform root)
        {
            var size = new Vector3(0.24f, 0.08f, 0.11f);
            var draft = Draft();
            draft.ChamferedBox(Vector3.zero, size, 0.014f, (_, __) => Gold);
            return Piece(root, "Treasure bar", MeshNames[0], size, draft);
        }

        static GameObject Coin(Transform root)
        {
            const float radius = 0.12f, half = 0.018f, rim = 0.016f, sunk = 0.006f;
            var draft = Draft();
            draft.Turned(new[]
            {
                new Vector2(0f, -half + sunk), new Vector2(radius - rim - 0.004f, -half + sunk), new Vector2(radius - rim, -half), new Vector2(radius - 0.004f, -half), new Vector2(radius, -half + 0.004f),
                new Vector2(radius, half - 0.004f), new Vector2(radius - 0.004f, half), new Vector2(radius - rim, half), new Vector2(radius - rim - 0.004f, half - sunk), new Vector2(0f, half - sunk),
            }, 40, Gold);
            return Piece(root, "Treasure coin", MeshNames[1], new Vector3(1.7f * radius, 2f * half, 1.7f * radius), draft, -sunk);
        }

        static GameObject Cup(Transform root)
        {
            const float half = 0.11f, foot = 0.055f, stem = 0.014f, bowl = 0.062f, wall = 0.006f;
            var draft = Draft();
            draft.Turned(new[]
            {
                new Vector2(0f, -half), new Vector2(foot, -half), new Vector2(foot, -half + 0.01f), new Vector2(0.024f, -half + 0.024f), new Vector2(stem, -half + 0.045f), new Vector2(stem, -0.03f),
                new Vector2(0.024f, -0.022f), new Vector2(stem, -0.014f), new Vector2(0.036f, 0.004f), new Vector2(0.054f, 0.03f), new Vector2(bowl, 0.07f), new Vector2(bowl, half),
                new Vector2(bowl - wall, half), new Vector2(bowl - wall, 0.072f), new Vector2(0.047f, 0.034f), new Vector2(0.03f, 0.014f), new Vector2(0f, 0.008f),
            }, 32, Gold);
            return Piece(root, "Treasure cup", MeshNames[2], new Vector3(0.11f, 2f * half, 0.11f), draft, 0.012f - half);
        }

        static Rect Gold => ControlMeshes.Paint("amber");

        static MeshDraft Draft()
        {
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Placement = Matrix4x4.Scale(Vector3.one * Enlarged);
            return draft;
        }

        static GameObject Piece(Transform root, string name, string mesh, Vector3 size, MeshDraft draft, float labelDrop = 0f)
        {
            const float kilograms = 2f;
            var piece = VaultHeist.Loose(root, name, kilograms, BSGrabType.Soft, 0.01f, true, made => made.AddComponent<BoxCollider>().size = size * Enlarged);
            var body = piece.GetComponent<Rigidbody>();
            body.linearDamping = 1f;
            body.angularDamping = 1f;
            VaultHeist.Finish(piece, mesh, draft, kilograms, new Vector3(0f, (size.y / 2f + labelDrop) * Enlarged + 0.001f, 0f), Quaternion.Euler(90f, 0f, 0f));
            piece.transform.Find(mesh).GetComponent<MeshRenderer>().sharedMaterial = Look();
            return piece;
        }

        // The doubles lie along the side deck that nobody boards over.
        static List<GameObject> Hold(Transform boat, GameObject[] pieces)
        {
            var old = boat.Find(HoldName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var hold = ExperimentParts.Child(boat, HoldName, Vector3.zero).transform;
            return pieces.Select((piece, index) =>
            {
                var shown = piece.GetComponentInChildren<MeshRenderer>();
                var twin = Object.Instantiate(shown.gameObject, hold);
                twin.name = piece.name + " aboard";
                twin.transform.localPosition = new Vector3(SideDeck, SideDeckTop + RestOf(piece), 0.42f - 0.4f * index);
                twin.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                return twin;
            }).ToList();
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/TreasureDive.asset");
            var over = writer.Either(writer.Get("won"), writer.Get("lost"));
            var after = TimedGame.Rules(writer, "Bring up the gold: three pieces to go", SharedMarks.StartAgain(writer), writer.Set("call", writer.Plus(writer.Get("call"), 1f)),
                writer.Set("homingUntil", writer.Choose(over, 0f, Homecoming.Until(writer, HomingSeconds))));
            SharedMarks.Follow(writer, Pieces, "Aboard: ", WorldSound.TreasureLift, _ => writer.Read(typeof(Transform), "position", writer.Get("boat")));
            KeepPieces(writer);
            SharedMarks.Judge(writer, after, Pieces);
            return writer.Save();
        }

        // The copy that owns a piece moves it: home as a round starts, and out of sight once it is aboard.
        static void KeepPieces(GraphWriter writer)
        {
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("things"), each.collection);
            writer.Flow(Resting.Frames(writer, NearMetres, writer.Either(writer.Get("running"), writer.IsMore(writer.Get("homingUntil"), SoundGraphs.Now(writer))), PoolMiddle), each.enter);
            ValueOutput Of(string list) => writer.Item(writer.Get(list), each.currentIndex);
            ValueOutput Self() => writer.Read(typeof(GameObject), "transform", each.currentItem);
            ValueOutput Spot() => writer.Read(typeof(Transform), "position", Self());
            ValueOutput Apart(ValueOutput to) => writer.Call(typeof(Vector3), "Distance", new[] { typeof(Vector3), typeof(Vector3) }, null, Spot(), to).result;
            ReleaseGrab LetGo() => Homecoming.LetGo(writer, each.currentItem);
            var pressedHere = Homecoming.PressedHere(writer, HomingSeconds);
            SetMember Hold(RigidbodyConstraints how) => writer.Write(typeof(Rigidbody), "constraints", Of("bodies"), how);
            Unit[] Put(ValueOutput place) => Homecoming.Place(writer, Self(), Of("bodies"), place, Quaternion.identity);

            var homeIndex = writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Plus(writer.Times(writer.Get("round"), Pieces), each.currentIndex)).result;
            var stored = writer.When(SharedMarks.IsMade(writer, each.currentIndex));
            writer.Flow(writer.InOrder(each.body, writer.Set("home", writer.Item(writer.Get("homes"), homeIndex)), writer.Set("mine", writer.Call(typeof(BSSyncedObject), "_DoIOwn", System.Type.EmptyTypes, Of("syncs")).result),
                writer.Write(typeof(Collider), "enabled", Of("solids"), writer.Not(SharedMarks.IsMade(writer, each.currentIndex)))), stored.enter);
            var hides = writer.When(writer.Get("mine"));
            writer.Flow(writer.InOrder(stored.ifTrue, LetGo()), hides.enter);
            writer.InOrder(writer.InOrder(hides.ifTrue, Hold(RigidbodyConstraints.FreezeAll)), Put(writer.Sum(writer.Get("home"), Vector3.up * SunkenTo)));

            // A call home counts until the piece has been seen there, so a slow change of owner delays it and a quick hand keeps what it takes.
            var called = writer.When(writer.Both(writer.IsMore(writer.Get("homingUntil"), SoundGraphs.Now(writer)), writer.IsMore(writer.Get("call"), Of("answered"))));
            writer.Flow(stored.ifFalse, called.enter);
            var homing = writer.When(writer.IsMore(Apart(writer.Get("home")), Astray));
            writer.Flow(called.ifTrue, homing.enter);
            writer.Flow(homing.ifFalse, writer.SetItem(writer.Get("answered"), each.currentIndex, writer.Get("call")).enter);
            var handsAreOff = writer.When(Homecoming.HandsAreOff(writer, "homingUntil", HomingSeconds));
            var sends = writer.When(writer.Get("mine"));
            writer.Flow(writer.InOrder(homing.ifTrue, LetGo()), handsAreOff.enter);
            writer.Flow(handsAreOff.ifTrue, sends.enter);
            InvokeMember Take() => writer.Call(typeof(BSSyncedObject), "_TakeOwnership", System.Type.EmptyTypes, Of("syncs"));
            var takes = writer.When(writer.Both(pressedHere, Homecoming.OwnerIsLate(writer, "homingUntil", HomingSeconds)));
            writer.Flow(sends.ifFalse, takes.enter);
            writer.InOrder(takes.ifTrue, Take());
            var moves = writer.When(writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", Of("bodies"))));
            writer.Flow(writer.InOrder(writer.InOrder(sends.ifTrue, Hold(RigidbodyConstraints.None)), Put(writer.Get("home"))), moves.enter);
            writer.InOrder(moves.ifTrue, writer.Write(typeof(Rigidbody), "linearVelocity", Of("bodies"), Vector3.zero), writer.Write(typeof(Rigidbody), "angularVelocity", Of("bodies"), Vector3.zero));
            // A thing can be this copy's and still lie fixed, until it is claimed.
            writer.InOrder(moves.ifFalse, Take());

            var playing = writer.Both(writer.Get("running"), writer.Both(writer.Not(writer.Get("done")), writer.Get("mine")));
            var atBoat = writer.Both(writer.IsMore(BoatReach, Apart(writer.Read(typeof(Transform), "position", writer.Get("boat")))), writer.IsMore(writer.Read(typeof(Vector3), "y", Spot()), LowestAtBoat));
            var stows = writer.When(writer.Both(playing, atBoat));
            writer.Flow(called.ifFalse, stows.enter);
            SharedMarks.Make(writer, writer.InOrder(stows.ifTrue, LetGo()), each.currentIndex);
        }
    }
}
