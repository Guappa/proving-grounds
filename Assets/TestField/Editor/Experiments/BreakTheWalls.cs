using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 08: throw crates at the wall panels or shoot them. Each one that breaks leaves a hole, and on a headset with cameras the hole
    // shows the player's own room. Which panels are broken is shared; the room behind them is each player's own.
    public static class BreakTheWalls
    {
        const string RootName = "BreakTheWalls", Holder = "Walls", Game = "walls", CratePrefab = "Assets/TestField/Prefabs/Crate2Kg.prefab";
        const float Limit = 120f;
        static readonly Vector3 Middle = new Vector3(24f, 0f, 57f);
        // The south wall holds a deep box at x 26 and the north wall two cabinets at x 26 and 28, so no panels stand there.
        static readonly (Vector3 Foot, float Turn, int Columns)[] Walls =
        {
            (new Vector3(36f, 0f, 57f), 90f, 8),
            (new Vector3(20f, 0f, 67f), 0f, 3), (new Vector3(34f, 0f, 67f), 0f, 1),
            (new Vector3(20f, 0f, 47f), 180f, 3), (new Vector3(29.4f, 0f, 47f), 180f, 2), (new Vector3(34f, 0f, 47f), 180f, 1),
        };
        const int Rows = 2;
        const float Pitch = 2.3f, Rise = 1.9f, Foot = 0.04f, Stud = 0.1f, Gap = 0.02f, Rim = 0.018f;
        // How far each layer stands off the wall.
        const float BackingProud = 0.015f, WindowProud = 0.03f, FrameProud = 0.07f, PanelBack = 0.075f, PanelThick = 0.045f;
        static readonly Color Dark = new Color(0.05f, 0.08f, 0.12f);

        const float NearMetres = 18f, HalfDepth = 12f, HalfWidth = 10f, BeforeDoorway = 3f, Highest = 6f, FadeSeconds = 0.6f;
        const float SoftestBreak = 2.5f, OffPanel = 0.3f, FreshShot = 1f, SettlingSeconds = 6f, HomingSeconds = 4f, Astray = 0.1f;
        const int FirstBodyLayer = 22, LastBodyLayer = 24, ShardsEach = 24;
        const string Mark = "WALL";
        const int IndexBase = 100;
        static readonly int StampFrom = Mark.Length + IndexBase.ToString().Length;
        static readonly Vector2[] CrateSpots = { new Vector2(-1.5f, 0f), new Vector2(-0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(1.5f, 0f), new Vector2(-0.5f, 1f), new Vector2(0.5f, 1f) };

        internal const string GamePath = RootName + "/" + Holder;
        // The Resizer finds things by name, so no other crate has one of these.
        internal static readonly string[] CrateNames = CrateSpots.Select((_, index) => $"Crate2Kg walls {index + 1}").ToArray();

        static int PanelCount => Walls.Sum(wall => wall.Columns) * Rows;

        [MenuItem("Tools/Test Field/Experiments/Build Break The Walls")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            WorldSound.ImportAll();
            ExperimentParts.Part(root, "BreakWallFrame", Frame(), FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Part(root, "BreakWallRims", Rims(), CourseGates.Glowing(), false);
            ExperimentParts.Part(root, "BreakWallBacking", Sheets(BackingProud), FacilityBuilder.UnlitMaterial("BreakWallBacking", Dark, 0), false);
            var window = Window(root);

            var walls = ExperimentParts.Child(root, Holder, Middle);
            // Still, so a hit is told to one graph and no doorway takes hold where a panel may be gone the next moment.
            walls.AddComponent<Rigidbody>().isKinematic = true;
            foreach (var wall in Walls) Behind(walls.transform, wall);
            var panels = Panels(walls.transform);
            var shards = ParticleKit.Shatter(walls.transform, "Shards", Shard(), FacilityBuilder.UnlitMaterial("BreakWallShard", new Color(0.6f, 0.61f, 0.6f), 0),
                new Vector3(Pitch - 2f * Stud, Rise - 2f * Stud, PanelThick), 4 * ShardsEach);

            var stand = ExperimentParts.Child(root, "Crates", new Vector3(27.7f, 0f, Middle.z), 180f).transform;
            WreckingBall.PlaceStand(stand);
            var homes = CrateSpots.Select(spot => stand.TransformPoint(WreckingBall.HomeOf(Mathf.RoundToInt(spot.y), spot.x))).ToList();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CratePrefab);
            var crates = homes.Select((home, index) => WreckingBall.Crate(stand, prefab, CrateNames[index], home)).ToList();

            var board = TimedGame.Place(root, new Vector3(22.6f, 0f, 64.3f), ExperimentParts.FacingEastAreaEntrance, "BREAK THE WALLS", "Throw crates at the wall panels, or shoot them.\nPress START to do it against the clock.",
                "SHOWS: Passthrough. On a standalone headset each hole shows your own room, and only you see it. On PC a hole is one plain colour.");

            var variables = ExperimentParts.Run(walls, Graph());
            TimedGame.Tell(variables, Game, board, Limit, 1);
            variables.Set("panels", panels);
            variables.Set("stamps", panels.Select(_ => "-").ToList());
            variables.Set("built", "0");
            variables.Set("open", 0f);
            variables.Set("hit", 0);
            variables.Set("spot", Vector3.zero);
            variables.Set("brokeHere", false);
            // Until the graph starts, what it hears is what happened before.
            variables.Set("quietUntil", float.MaxValue);
            variables.Set("window", window);
            variables.Set("windowLook", (Renderer)window.GetComponent<MeshRenderer>());
            variables.Set("seen", 0f);
            variables.Set("shards", shards);
            SoundGraphs.GiveTakes(variables, "breaks", WorldSound.PanelBreak);
            variables.Set("breakSound", WorldSound.PanelBreak.SourceOn(walls.transform, "Break sound", Vector3.up));
            var phaser = GameObject.Find("PhaserRange/Phaser");
            variables.Set("phaser", phaser);
            variables.Set("phaserSync", phaser.GetComponent<BSSyncedObject>());
            variables.Set("lastShot", Variables.Object(phaser).Get<float>("firedAt"));
            Homecoming.TellLoose(variables, crates, homes);
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Break The Walls")]
        public static void Refresh() => Graph();

        static Matrix4x4 PlaceOf((Vector3 Foot, float Turn, int Columns) wall) => Matrix4x4.TRS(wall.Foot, Quaternion.Euler(0f, wall.Turn, 0f), Vector3.one);

        static Vector2 SizeOf((Vector3 Foot, float Turn, int Columns) wall) => new Vector2(wall.Columns * Pitch + Stud, Rows * Rise + Stud);

        // On the wall, seen from the room: across from its middle and up from the floor.
        static Vector2 CellAt((Vector3 Foot, float Turn, int Columns) wall, int column, int row) =>
            new Vector2((column - (wall.Columns - 1) / 2f) * Pitch, Foot + Stud / 2f + (row + 0.5f) * Rise);

        static IEnumerable<Vector2> Cells((Vector3 Foot, float Turn, int Columns) wall) =>
            Enumerable.Range(0, Rows).SelectMany(row => Enumerable.Range(0, wall.Columns).Select(column => CellAt(wall, column, row)));

        // One sheet a wall, behind every panel of it.
        static MeshDraft Sheets(float proud)
        {
            var draft = new MeshDraft();
            foreach (var wall in Walls)
            {
                draft.Placement = PlaceOf(wall);
                var size = SizeOf(wall);
                draft.Face(new Vector3(0f, Foot + size.y / 2f, -proud), Vector3.back, Vector3.up, size.x - Stud, size.y - Stud, new Rect(0f, 0f, 1f, 1f));
            }
            return draft;
        }

        static GameObject Window(Transform root)
        {
            var look = ExperimentParts.MaterialOnce("RoomWindow", "BS/Passthrough", made => made.SetColor("_FallbackColor", Dark));
            var window = ExperimentParts.Part(root, "RoomWindow", Sheets(WindowProud), look, false);
            window.AddComponent<BSPassthrough>();
            window.SetActive(false);
            return window;
        }

        // Rails and studs as one lattice: every piece shares its corners with its neighbours, so no line opens between them.
        static MeshDraft Frame()
        {
            var steel = ControlMeshes.Paint("steelDark");
            var draft = new MeshDraft();
            draft.StartMetal();
            foreach (var wall in Walls)
            {
                draft.Placement = PlaceOf(wall);
                var size = SizeOf(wall);
                float[] across = Lines(wall.Columns, Pitch, -size.x / 2f), up = Lines(Rows, Rise, Foot);
                for (var column = 0; column < across.Length - 1; column++)
                    for (var row = 0; row < up.Length - 1; row++)
                    {
                        if (column % 2 == 1 && row % 2 == 1) continue;
                        draft.Face(new Vector3((across[column] + across[column + 1]) / 2f, (up[row] + up[row + 1]) / 2f, -FrameProud), Vector3.back, Vector3.up, across[column + 1] - across[column], up[row + 1] - up[row], steel);
                    }
                var middle = new Vector3(0f, Foot + size.y / 2f, -FrameProud / 2f);
                foreach (var side in new[] { Vector3.left, Vector3.right }) draft.Face(middle + side * (size.x / 2f), side, Vector3.up, FrameProud, size.y, steel);
                foreach (var side in new[] { Vector3.down, Vector3.up }) draft.Face(middle + side * (size.y / 2f), side, Vector3.back, size.x, FrameProud, steel);
            }
            return draft;
        }

        // Where studs and openings begin and end, by turns.
        static float[] Lines(int cells, float step, float from) =>
            Enumerable.Range(0, cells + 1).SelectMany(line => new[] { from + line * step, from + line * step + Stud }).ToArray();

        // A thin lit line round each opening and back to the window, so a hole reads as a hole on a flat screen too.
        static MeshDraft Rims()
        {
            var draft = new MeshDraft();
            var opening = new Vector2(Pitch - Stud, Rise - Stud) / 2f;
            var paint = new Rect(0f, 0f, 1f, 1f);
            var corners = new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) };
            foreach (var wall in Walls)
            {
                draft.Placement = PlaceOf(wall);
                foreach (var cell in Cells(wall))
                    for (var side = 0; side < corners.Length; side++)
                    {
                        Vector2 one = corners[side], other = corners[(side + 1) % corners.Length];
                        Vector3 At(Vector2 corner, float inset, float proud) => new Vector3(cell.x + corner.x * (opening.x - inset), cell.y + corner.y * (opening.y - inset), -proud);
                        var inward = -(Vector3)(one + other).normalized;
                        draft.Patch(new[] { At(one, 0f, FrameProud), At(other, 0f, FrameProud), At(other, Rim, FrameProud), At(one, Rim, FrameProud) }, Vector3.back, paint);
                        draft.Patch(new[] { At(one, Rim, FrameProud), At(other, Rim, FrameProud), At(other, Rim, BackingProud), At(one, Rim, BackingProud) }, inward, paint);
                    }
            }
            return draft;
        }

        // What stops a thing thrown at a hole: nothing may fly into a player's own room.
        static void Behind(Transform walls, (Vector3 Foot, float Turn, int Columns) wall)
        {
            var size = SizeOf(wall);
            var holder = ExperimentParts.Child(walls, "Behind", wall.Foot - Middle, wall.Turn).transform;
            ExperimentParts.Solid(holder, "Solid", new Vector3(0f, Foot + size.y / 2f, -FrameProud / 2f), new Vector3(size.x, size.y, FrameProud), ColliderRoles.LayerOf(ColliderRole.Wall));
        }

        static List<GameObject> Panels(Transform walls)
        {
            var draft = Panel();
            var panels = new List<GameObject>();
            foreach (var wall in Walls)
            {
                var toWalls = Matrix4x4.Translate(-Middle) * PlaceOf(wall);
                foreach (var cell in Cells(wall))
                {
                    var panel = ExperimentParts.Part(walls, "BreakPanel", draft, FacilityBuilder.MetalMaterial(), true);
                    panel.transform.SetLocalPositionAndRotation(toWalls.MultiplyPoint3x4(new Vector3(cell.x, cell.y, -PanelBack - PanelThick / 2f)), toWalls.rotation);
                    panel.layer = ColliderRoles.LayerOf(ColliderRole.Wall);
                    panel.AddComponent<BoxCollider>().size = new Vector3(Pitch - Gap, Rise - Gap, PanelThick);
                    panels.Add(panel);
                }
            }
            return panels;
        }

        // A plate with a raised field and a bolt in each corner.
        static MeshDraft Panel()
        {
            const float field = 0.01f, margin = 0.14f, bolt = 0.05f, fromEdge = 0.07f, inside = 0.004f;
            Rect white = ControlMeshes.Paint("wallPanel"), steel = ControlMeshes.Paint("steelLight");
            float width = Pitch - Gap, height = Rise - Gap, plate = PanelThick - field;
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(Vector3.forward * (field / 2f), new Vector3(width, height, plate), 0.006f, (_, __) => white);
            var front = -PanelThick / 2f + (field + inside) / 2f;
            draft.ChamferedBox(Vector3.forward * front, new Vector3(width - 2f * margin, height - 2f * margin, field + inside), 0.004f, (_, __) => white);
            foreach (var across in new[] { -1f, 1f })
                foreach (var up in new[] { -1f, 1f })
                    draft.ChamferedBox(new Vector3(across * (width / 2f - fromEdge), up * (height / 2f - fromEdge), front), new Vector3(bolt, bolt, field + inside), 0.004f, (_, __) => steel);
            return draft;
        }

        static Mesh Shard()
        {
            var draft = new MeshDraft();
            draft.Box(Vector3.zero, new Vector3(1f, 0.7f, 0.12f), (_, __) => new Rect(0f, 0f, 1f, 1f));
            return draft.Save("Assets/TestField/Meshes/BreakWallShard.asset", false);
        }

        // A panel is broken when its stamp is that of the walls as they stand now, so building them again is one write and a late joiner
        // finds them right whichever value arrives first. Only the copy whose thing or shot struck a panel writes it.
        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/BreakTheWalls.asset");
            var playing = TimedGame.Rules(writer, "Break every panel", writer.Set("brokeHere", false));
            foreach (var button in new[] { "startButton", "resetButton" }) writer.InOrder(TimedGame.Pressed(writer, button), Homecoming.Call(writer, "built"));
            writer.InOrder(Homecoming.OnCall(writer, "built"), Homecoming.CallLoose(writer, HomingSeconds));
            writer.InOrder(writer.Add(new Start()).trigger, writer.Set("quietUntil", writer.Plus(SoundGraphs.Now(writer), SettlingSeconds)));
            BuildAgain(writer);

            var frame = writer.Add(new Sequence { outputCount = 3 });
            var calls = writer.IsMore(writer.Get("homingUntil"), SoundGraphs.Now(writer));
            var shotHere = writer.Both(IsNewShot(writer), writer.IsMore(NearMetres, writer.Length(writer.Less(writer.GetFrom(writer.Get("phaser"), GunAim.End), Place(writer)))));
            writer.Flow(Resting.Frames(writer, NearMetres, writer.Either(writer.IsMore(writer.Get("seen"), 0f), writer.Either(calls, shotHere))), frame.enter);
            var struck = Strike(writer, Resting.Joined(writer, Thrown(writer), Shot(writer, frame.multiOutputs[0])));
            Break(writer, Resting.Joined(writer, struck, Heard(writer)));
            OpenWindow(writer, frame.multiOutputs[1]);
            Homecoming.KeepLoose(writer, frame.multiOutputs[2], HomingSeconds, Astray, Quaternion.Euler(0f, 90f, 0f));

            var won = writer.When(writer.Both(writer.Both(writer.Get("brokeHere"), writer.IsMore(writer.Get("open"), PanelCount - 0.5f)), writer.Both(writer.Get("running"), writer.Not(writer.Get("done")))));
            writer.Flow(playing, won.enter);
            TimedGame.Win(writer, won.ifTrue);
            return writer.Save();
        }

        static ValueOutput Place(GraphWriter writer) => writer.Read(typeof(Transform), "position");

        static ValueOutput PanelAt(GraphWriter writer, ValueOutput index) => writer.Item(writer.Get("panels"), index);

        static ValueOutput Stands(GraphWriter writer, ValueOutput panel) => writer.Read(typeof(GameObject), "activeSelf", panel);

        static InvokeMember Show(GraphWriter writer, ValueOutput thing, object on) => writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, thing, on);

        static ValueOutput IsBrokenNow(GraphWriter writer, ValueOutput index) => writer.IsSame(writer.Item(writer.Get("stamps"), index), writer.Get("built"));

        static void BuildAgain(GraphWriter writer)
        {
            var (from, value) = TimedGame.Changed(writer, "built");
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("panels"), each.collection);
            writer.Flow(writer.InOrder(from, writer.Set("built", value), writer.Set("open", 0f)), each.enter);
            var broken = IsBrokenNow(writer, each.currentIndex);
            writer.InOrder(each.body, Show(writer, each.currentItem, writer.Not(broken)), writer.Set("open", writer.Plus(writer.Get("open"), writer.Choose(broken, 1f, 0f))));
        }

        // The copy that owns a thing is the only one on which it is free to hit anything.
        static ControlOutput Thrown(GraphWriter writer)
        {
            var touch = writer.Add(new OnCollisionEnter());
            var layer = writer.Read(typeof(GameObject), "layer", writer.Read(typeof(Component), "gameObject", writer.Read(typeof(Collision), "collider", touch.data)));
            var isBody = writer.Both(writer.IsMore(layer, FirstBodyLayer - 0.5f), writer.IsMore(LastBodyLayer + 0.5f, layer));
            // Level speed alone: what drops off a broken panel lands on the edge of the one below and leaves it whole.
            var level = writer.Call(typeof(Vector3), "ProjectOnPlane", new[] { typeof(Vector3), typeof(Vector3) }, null, touch.relativeVelocity, Vector3.up).result;
            var speed = writer.Maths("Abs", writer.Dot(level, writer.Read(typeof(ContactPoint), "normal", HitSounds.FirstContact(writer, touch))));
            var breaks = writer.When(writer.Both(writer.IsMore(speed, SoftestBreak), writer.Not(isBody)));
            writer.Flow(touch.trigger, breaks.enter);
            return writer.InOrder(breaks.ifTrue, writer.Set("spot", writer.Read(typeof(ContactPoint), "point", HitSounds.FirstContact(writer, touch))));
        }

        static ValueOutput FiredAt(GraphWriter writer) => writer.GetFrom(writer.Get("phaser"), "firedAt");

        static ValueOutput IsNewShot(GraphWriter writer) => writer.Not(writer.IsSame(FiredAt(writer), writer.Get("lastShot")));

        static ControlOutput Shot(GraphWriter writer, ControlOutput from)
        {
            var isNew = writer.When(IsNewShot(writer));
            writer.Flow(from, isNew.enter);
            var isMine = writer.When(writer.Both(TimedGame.Owns(writer, "phaserSync"), writer.IsMore(FreshShot, writer.Subtract(SoundGraphs.Now(writer), FiredAt(writer)))));
            writer.Flow(writer.InOrder(isNew.ifTrue, writer.Set("lastShot", FiredAt(writer))), isMine.enter);
            return writer.InOrder(isMine.ifTrue, writer.Set("spot", writer.GetFrom(writer.Get("phaser"), GunAim.End)));
        }

        // Finds the standing panel the spot lies on and tells the room.
        static ControlOutput Strike(GraphWriter writer, ControlOutput from)
        {
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("panels"), each.collection);
            writer.Flow(writer.InOrder(from, writer.Set("hit", -1)), each.enter);
            var place = writer.Read(typeof(GameObject), "transform", each.currentItem);
            var spot = writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, place, writer.Get("spot")).result;
            ValueOutput Within(string axis, float half) => writer.IsMore(half, writer.Maths("Abs", writer.Read(typeof(Vector3), axis, spot)));
            var isIt = writer.When(writer.Both(Stands(writer, each.currentItem), writer.Both(Within("x", Pitch / 2f), writer.Both(Within("y", Rise / 2f), Within("z", OffPanel)))));
            writer.Flow(each.body, isIt.enter);
            writer.InOrder(isIt.ifTrue, writer.Set("hit", each.currentIndex));

            var found = writer.When(writer.IsMore(writer.Get("hit"), -0.5f));
            writer.Flow(each.exit, found.enter);
            var words = TimedGame.Joined(writer, writer.Reading(Mark, writer.Plus(writer.Get("hit"), (float)IndexBase), ""), writer.Get("built"));
            return writer.InOrder(found.ifTrue, writer.Set("brokeHere", true), writer.SetItem(writer.Get("stamps"), writer.Get("hit"), writer.Get("built")),
                TimedGame.Store(writer, writer.Reading("panel", writer.Get("hit"), ""), words));
        }

        // One ear for all the panels: a value says itself which panel it is for. Anyone can write a value from a console, so an odd one is dropped.
        static ControlOutput Heard(GraphWriter writer)
        {
            var (from, value) = TimedGame.ChangedAt(writer, "");
            var ours = writer.When(writer.Call(typeof(string), "StartsWith", new[] { typeof(string) }, value, Mark).result);
            writer.Flow(from, ours.enter);
            var whole = writer.When(writer.IsMore(writer.Read(typeof(string), "Length", value), (float)StampFrom));
            writer.Flow(ours.ifTrue, whole.enter);
            var number = writer.Subtract(TimedGame.Number(writer, TimedGame.Part(writer, value, Mark.Length, StampFrom - Mark.Length)), (float)IndexBase);
            var index = writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Maths("Clamp", number, 0f, PanelCount - 1f)).result;
            var stamp = writer.Call(typeof(string), "Substring", new[] { typeof(int) }, value, StampFrom).result;
            var falls = writer.When(IsBrokenNow(writer, writer.Get("hit")));
            writer.Flow(writer.InOrder(whole.ifTrue, writer.Set("hit", index), writer.SetItem(writer.Get("stamps"), writer.Get("hit"), stamp)), falls.enter);
            return falls.ifTrue;
        }

        // The copy that struck hears its own write too, and counts the panel once.
        static void Break(GraphWriter writer, ControlOutput from)
        {
            var panel = PanelAt(writer, writer.Get("hit"));
            var stands = writer.When(Stands(writer, panel));
            writer.Flow(from, stands.enter);
            var left = writer.Subtract((float)PanelCount, writer.Get("open"));
            var words = writer.Choose(writer.IsMore(left, 0.5f), writer.Reading("Panels left: ", left, ""), "Only the frame is left. RESET builds it again");
            var isNews = writer.When(writer.IsMore(SoundGraphs.Now(writer), writer.Get("quietUntil")));
            writer.Flow(writer.InOrder(stands.ifTrue, Show(writer, panel, false), writer.Set("open", writer.Plus(writer.Get("open"), 1f)), TimedGame.Say(writer, words)), isNews.enter);
            var place = writer.Read(typeof(GameObject), "transform", panel);
            var spot = writer.Read(typeof(Transform), "position", place);
            var burst = writer.InOrder(isNews.ifTrue,
                writer.Call(typeof(Transform), "SetPositionAndRotation", new[] { typeof(Vector3), typeof(Quaternion) }, writer.Read(typeof(Component), "transform", writer.Get("shards")), spot, writer.Read(typeof(Transform), "rotation", place)),
                writer.Call(typeof(ParticleSystem), "Emit", new[] { typeof(int) }, writer.Get("shards"), ShardsEach),
                writer.Write(typeof(Transform), "position", SoundGraphs.TransformOf(writer, "breakSound"), spot));
            SoundGraphs.Play(writer, burst, "breakSound", "breaks", WorldSound.PanelBreak.Volume);
        }

        // An open window costs battery and turns glow effects off in the whole world, so it is there only for a player in this room and
        // only while a panel is gone. It fades in and out, as a view that changes at once startles.
        static void OpenWindow(GraphWriter writer, ControlOutput from)
        {
            var head = writer.Less(CourseGates.Head(writer), Place(writer));
            ValueOutput Along(string axis) => writer.Read(typeof(Vector3), axis, head);
            var isAlong = writer.Both(writer.IsMore(Along("x"), -HalfDepth - BeforeDoorway), writer.IsMore(HalfDepth, Along("x")));
            var isInside = writer.Both(isAlong, writer.Both(writer.IsMore(HalfWidth, writer.Maths("Abs", Along("z"))), writer.IsMore(Highest, Along("y"))));
            var wanted = writer.Choose(writer.Both(isInside, writer.IsMore(writer.Get("open"), 0.5f)), 1f, 0f);
            writer.InOrder(from, SoundGraphs.Ease(writer, "seen", wanted, 1f / FadeSeconds),
                writer.Call(typeof(Material), "SetFloat", new[] { typeof(string), typeof(float) }, writer.Read(typeof(Renderer), "material", writer.Get("windowLook")), "_Opacity", writer.Get("seen")),
                Show(writer, writer.Get("window"), writer.IsMore(writer.Get("seen"), 0f)));
        }
    }
}
