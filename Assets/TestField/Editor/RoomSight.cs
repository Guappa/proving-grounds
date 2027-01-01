using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Stops drawing what nobody outdoors can see through the ways in and the rooflights, while the player on this device is outdoors.
    // Every line of sight from outdoors crosses the shell `Near` round the building, so looking in from there covers every height and distance at once.
    // Each line is followed back out, and one pixel seen along it keeps a thing drawn on all sides of the building it passes.
    static partial class RoomSight
    {
        public const string RootName = "RoomSight";
        const string Doorways = "doorways", Side = "side", Unseen = "unseen", Next = "next", Loose = "loose", Homes = "homes", LookAgain = "lookAgain", DrawsUntil = "drawsUntil";
        // Everything is drawn from this close to the building, so a doorway or the roof's edge never shows a gap.
        const float Near = 1.5f;
        // Everything stays drawn this long after a doorway of the Latchkey has changed or stopped being live, while it takes its still picture.
        const float StillTakes = 1.5f;
        const float TravelRoom = 3f, LooseRoom = 1f, LookSeconds = 0.25f, WallDepth = 1f, RoofUnderside = 9.4f, FloorDepth = 0.1f, OverRoof = 0.5f, Overlap = 0.3f, Lowest = -12f;
        const int PictureSide = 640;
        const int Indoors = 0, North = 1, Round = 2, OverHall = 3, FirstQuarter = 4;
        const float WaysIn = 69f, AboveFrom = 9f, BothSides = 1f, HallHalf = 14f, HallSouth = -84.2f, MiddleZ = 10f;
        const double SliceSeconds = 0.25;
        const int FirstSeeThroughQueue = 2450;
        // What a room is built of is always drawn from the air: with nothing behind it, a hairline seam in the roof lets the sky glint through.
        static readonly string[] BehindSeams = { "Shell", "Floor", "Underlay", "Metal" };
        static readonly Quaternion[] Ways = { Quaternion.identity, Quaternion.Euler(0f, 90f, 0f), Quaternion.Euler(0f, 180f, 0f), Quaternion.Euler(0f, 270f, 0f), Quaternion.Euler(90f, 0f, 0f), Quaternion.Euler(-90f, 0f, 0f) };

        [MenuItem("Tools/Test Field/Measure Room Sight")]
        static void Begin() => EditorApplication.update += new Measuring(Shell(), true, Drawn().Where(IsIndoors), Sides, SidesOf, Fit).Step;

        // Looks from spots no run before it used, draws whatever they see again, and goes on until a whole run sees nothing hidden.
        [MenuItem("Tools/Test Field/Check Room Sight")]
        static void Check() => Check(0);

        static void Check(int run) =>
            EditorApplication.update += new Measuring(Outdoors(Shifts[run]), false, Drawn().Where(IsIndoors), Sides, SidesOf, (asked, seen) =>
            {
                var wrong = Mend(asked, seen);
                var found = $"Room sight check {run + 1}: {(wrong.Length == 0 ? "clean" : $"{wrong.Length} hidden things in view, drawn again from now on: {string.Join(", ", wrong)}")}.";
                if (wrong.Length == 0) return found;
                if (run + 1 < Shifts.Length) Check(run + 1);
                else Debug.LogError($"Room sight still finds hidden things in view after {Shifts.Length} checks. Look from the spots the last one names: a way in may lie outside FacilityPlan.Halls, so the measuring never looks through it.");
                return found;
            }).Step;

        static readonly float[] Shifts = { 0.5f, 0.25f, 0.75f, 0.125f, 0.625f, 0.375f, 0.875f, 0.0625f, 0.5625f };

        static int SideOf(Vector3 eye)
        {
            if (Gap(eye) <= Near) return Indoors;
            if (eye.y <= AboveFrom) return eye.z > WaysIn ? North : Round;
            if (Mathf.Abs(eye.x) < HallHalf && eye.z > HallSouth && eye.z < WaysIn) return OverHall;
            return FirstQuarter + (eye.x > 0f ? 1 : 0) + (eye.z > MiddleZ ? 2 : 0);
        }

        // Spots beside a border count for both sides of it.
        static int SidesOf(Vector3 eye) =>
            MaskOf(new[] { Vector3.zero, Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.left, Vector3.right }.Select(step => SideOf(eye + step * BothSides)).Where(side => side != Indoors));

        static int MaskOf(IEnumerable<int> places) => places.Aggregate(0, (all, place) => all | 1 << place);

        static float Gap(Vector3 eye) => FacilityPlan.Halls.Min(hall => Vector3.Distance(eye, Space(hall).ClosestPoint(eye)));

        static Bounds Space(Rect hall)
        {
            var space = new Bounds();
            space.SetMinMax(new Vector3(hall.xMin, Lowest, hall.yMin), new Vector3(hall.xMax, FacilityLayout.BuildingHeight, hall.yMax));
            return space;
        }

        const float ShellStep = 1f, LowestEye = 0.25f;

        // The shell round the building at `Near`, from the ground to over the roof.
        static Vector3[] Shell()
        {
            var spots = new List<Vector3>();
            foreach (var hall in FacilityPlan.Halls)
            {
                float west = hall.xMin - Near, east = hall.xMax + Near, south = hall.yMin - Near, north = hall.yMax + Near, top = FacilityLayout.BuildingHeight + Near;
                foreach (var x in Spread(west, east))
                {
                    foreach (var z in Spread(south, north)) spots.Add(new Vector3(x, top, z));
                    foreach (var y in Spread(LowestEye, top)) spots.AddRange(new[] { new Vector3(x, y, south), new Vector3(x, y, north) });
                }
                foreach (var z in Spread(south, north))
                    foreach (var y in Spread(LowestEye, top)) spots.AddRange(new[] { new Vector3(west, y, z), new Vector3(east, y, z) });
            }
            return spots.Where(IsOnShell).Distinct().ToArray();
        }

        static bool IsOnShell(Vector3 spot) => Gap(spot) >= Near - 0.01f;

        static IEnumerable<float> Spread(float from, float to)
        {
            var steps = Mathf.CeilToInt((to - from) / ShellStep);
            return Enumerable.Range(0, steps + 1).Select(step => Mathf.Lerp(from, to, step / (float)steps));
        }

        // The same sides as SideOf, each grown by BothSides; box 0 is the part over the hall no side in the air reaches.
        static Bounds[] SideBoxes()
        {
            const float far = 5000f, deepest = -3f;
            Bounds Box(float west, float low, float south, float east, float high, float north)
            {
                var box = new Bounds();
                box.SetMinMax(new Vector3(west, low, south), new Vector3(east, high, north));
                return box;
            }
            float air = AboveFrom - BothSides, ground = AboveFrom + BothSides;
            var boxes = new Bounds[FirstQuarter + 4];
            boxes[Indoors] = Box(BothSides - HallHalf, air, HallSouth + BothSides, HallHalf - BothSides, far, WaysIn - BothSides);
            boxes[North] = Box(-far, deepest, WaysIn - BothSides, far, ground, far);
            boxes[Round] = Box(-far, deepest, -far, far, ground, WaysIn + BothSides);
            boxes[OverHall] = Box(-HallHalf - BothSides, air, HallSouth - BothSides, HallHalf + BothSides, far, WaysIn + BothSides);
            for (var quarter = 0; quarter < 4; quarter++)
            {
                bool isEast = (quarter & 1) != 0, isNorth = (quarter & 2) != 0;
                boxes[FirstQuarter + quarter] = Box(isEast ? -BothSides : -far, air, isNorth ? MiddleZ - BothSides : -far, isEast ? far : BothSides, far, isNorth ? far : MiddleZ + BothSides);
            }
            return boxes;
        }

        const int LandWays = 36;
        const float LandRingStep = 40f;
        static readonly float[] LandRings = { 100f, 140f, 180f, 230f, 290f, 360f, 440f }, OverLand = { 1.6f, 6f, 14f, 32f, 70f };

        static Vector3[] Outdoors(float shift = 0f)
        {
            var spots = new List<Vector3>();
            float west = FacilityPlan.Halls.Min(hall => hall.xMin), east = FacilityPlan.Halls.Max(hall => hall.xMax), south = FacilityPlan.Halls.Min(hall => hall.yMin);
            Fill(new Vector3(-14f, 0.6f, 70.6f), new Vector3(14f, 2.6f, 77f), new Vector3(1f, 1f, 1f));
            Fill(new Vector3(-14f, 4f, 70.6f), new Vector3(14f, 10f, 77f), new Vector3(2f, 3f, 2f));
            Fill(new Vector3(-38f, 1.6f, 72f), new Vector3(104f, 9f, 147f), new Vector3(6f, 3.7f, 6f));
            Fill(new Vector3(-32f, -2f, 84f), new Vector3(-22f, -0.5f, 94f), new Vector3(2f, 1f, 2f));
            Fill(new Vector3(-20f, -0.3f, 84f), new Vector3(-8f, 0f, 94f), new Vector3(3f, 1f, 2f));
            Fill(new Vector3(west - 5f, 1.6f, south - 5f), new Vector3(east + 5f, 9f, 70f), new Vector3(3f, 3.7f, 3f));
            Fill(new Vector3(-10f, 11.6f, HallSouth), new Vector3(10f, 12.6f, 70f), new Vector3(2f, 1f, 2f));
            Fill(new Vector3(west - 1f, 13f, south - 1f), new Vector3(east + 1f, 21f, 100f), new Vector3(6f, 4f, 6f));
            Fill(new Vector3(west - 9f, 30f, south - 9f), new Vector3(106f, 90f, 149f), new Vector3(10f, 30f, 10f));
            // The land out to the hills: standing on it, and flying low and high over it.
            for (var ring = 0; ring < LandRings.Length; ring++)
                for (var step = 0; step < LandWays; step++)
                {
                    var way = (step + shift + ring * 0.5f) * 2f * Mathf.PI / LandWays;
                    var spot = LandShape.Plot.center + new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * (LandRings[ring] + shift * LandRingStep);
                    foreach (var over in OverLand) spots.Add(LandShape.OnLand(spot.x, spot.y) + Vector3.up * (over + shift));
                }
            return spots.Where(spot => Gap(spot) >= Near).ToArray();

            void Fill(Vector3 from, Vector3 to, Vector3 step)
            {
                for (var x = from.x + shift * step.x; x <= to.x; x += step.x)
                for (var y = from.y + shift * 0.5f; y <= to.y + 0.5f; y += step.y)
                for (var z = from.z + shift * step.z; z <= to.z; z += step.z) spots.Add(new Vector3(x, y, z));
            }
        }

        // Loose and carried things stop drawing only while they lie where they belong.
        static bool IsLoose(Renderer piece) =>
            piece.GetComponentsInParent<Component>(true).Any(part => part is BSSyncedObject || part is BSGrababble || part is Rigidbody body && !body.isKinematic);

        static bool IsIndoors(MeshRenderer piece) =>
            piece.transform.root.name != "Latchkey" && (IsStill(piece) ? LiesIndoors(piece.bounds) : Home(piece.bounds) != null);

        // One room's signs and metal can reach into the hall beside it.
        static bool LiesIndoors(Bounds bounds) => bounds.max.y <= FacilityLayout.BuildingHeight + OverRoof && new[] { bounds.min.x + Overlap, bounds.max.x - Overlap }.All(x =>
            new[] { bounds.min.z + Overlap, bounds.max.z - Overlap }.All(z => FacilityPlan.Halls.Any(hall => hall.Contains(new Vector2(x, z)))));

        static Rect? Home(Bounds bounds)
        {
            if (bounds.max.y > FacilityLayout.BuildingHeight + OverRoof) return null;
            foreach (var hall in FacilityPlan.Halls)
                if (bounds.min.x >= hall.xMin && bounds.min.z >= hall.yMin && bounds.max.x <= hall.xMax && bounds.max.z <= hall.yMax) return hall;
            return null;
        }

        static bool IsStill(Renderer piece) => GameObjectUtility.GetStaticEditorFlags(piece.gameObject) != 0 || piece.transform.root.name == "Joined";

        static bool IsSeeThrough(Renderer piece) => piece.sharedMaterials.Any(material => material != null && material.renderQueue >= FirstSeeThroughQueue);

        static MeshRenderer[] Drawn() => SceneManager.GetActiveScene().GetRootGameObjects().Where(root => root.name != "LiveShadows")
            .SelectMany(root => root.GetComponentsInChildren<MeshRenderer>()).Where(piece => piece.enabled).ToArray();

        static string Fit(MeshRenderer[] asked, Dictionary<(int side, int index), Vector3> seen)
        {
            var root = GameObject.Find(RootName);
            if (root == null) root = new GameObject(RootName);
            var variables = SoundGraphs.Attach(root, Graph());
            // Everything the graph reads is set below, so nothing an older one left behind stays.
            variables.Clear();
            variables.Set(Rooms, RoomObjects(root.transform));
            for (var index = 0; index < FacilityPlan.Halls.Length; index++) variables.Set("room" + index, Zone(root.transform, index));
            foreach (var side in Sides)
            {
                var unseen = asked.Where((piece, index) => !seen.ContainsKey((side, index)) && !(side >= OverHall && BehindSeams.Contains(piece.name))).ToLookup(IsLoose);
                variables.Set(Unseen + side, unseen[false].ToList());
                variables.Set(Loose + side, unseen[true].ToList());
                variables.Set(Homes + side, unseen[true].Select(piece => piece.transform.position).ToList());
            }
            variables.Set(Unseen + Indoors, new List<MeshRenderer>());
            variables.Set(Loose + Indoors, new List<MeshRenderer>());
            variables.Set(Homes + Indoors, new List<Vector3>());
            variables.Set(Homes, new List<Vector3>());
            variables.Set(LookAgain, 0f);
            variables.Set(DrawsUntil, 0f);
            variables.Set(Doorways, GameObject.Find("Latchkey").GetComponentInChildren<BSTeleporter>().transform.parent.gameObject);
            variables.Set(Side, (float)Indoors);
            variables.Set(Next, (float)Indoors);
            EditorSceneManager.MarkSceneDirty(root.scene);
            return $"Room sight: of {asked.Length} things indoors, {string.Join(", ", Sides.Select(side => $"{HiddenOn(side).Length} stop drawing {SideNames[side]}"))}.";
        }

        static string[] Mend(MeshRenderer[] asked, Dictionary<(int side, int index), Vector3> seen)
        {
            var root = GameObject.Find(RootName);
            var variables = Variables.Object(root);
            var wrong = new List<string>();
            foreach (var item in seen)
            {
                var (side, index) = item.Key;
                var piece = asked[index];
                var at = variables.Get<List<MeshRenderer>>(Loose + side).IndexOf(piece);
                if (at >= 0)
                {
                    variables.Get<List<MeshRenderer>>(Loose + side).RemoveAt(at);
                    variables.Get<List<Vector3>>(Homes + side).RemoveAt(at);
                }
                else if (!variables.Get<List<MeshRenderer>>(Unseen + side).Remove(piece)) continue;
                wrong.Add($"{piece.transform.root.name}/{piece.name} {SideNames[side]} from {item.Value}");
            }
            EditorUtility.SetDirty(root.GetComponent<Variables>());
            EditorSceneManager.MarkSceneDirty(root.scene);
            return wrong.ToArray();
        }

        static readonly int[] Sides = { North, Round, OverHall, FirstQuarter, FirstQuarter + 1, FirstQuarter + 2, FirstQuarter + 3 };
        static readonly string[] SideNames = { "indoors", "before the ways in", "round the building", "over the hall", "in the air south-west", "in the air south-east", "in the air north-west", "in the air north-east" };

        // Writes the graph again without measuring.
        [MenuItem("Tools/Test Field/Write Room Sight Graph")]
        static void WriteGraph() => Graph();

        public static MeshRenderer[] HiddenFrom(Vector3 eye) => SideOf(eye) == Indoors ? HiddenInRoom(eye) : HiddenOn(SideOf(eye));

        static MeshRenderer[] HiddenOn(int side)
        {
            var root = GameObject.Find(RootName);
            if (root == null || side == Indoors) return new MeshRenderer[0];
            var variables = Variables.Object(root);
            return variables.Get<List<MeshRenderer>>(Unseen + side).Concat(variables.Get<List<MeshRenderer>>(Loose + side)).ToArray();
        }

        static BoxCollider Zone(Transform root, int index)
        {
            var name = "Building " + (index + 1);
            var zone = root.Find(name);
            if (zone == null)
            {
                zone = new GameObject(name).transform;
                zone.SetParent(root, false);
            }
            zone.gameObject.layer = ColliderRoles.LayerOf(ColliderRole.Trigger);
            var space = Space(FacilityPlan.Halls[index]);
            zone.position = space.center;
            if (!zone.TryGetComponent<BoxCollider>(out var box)) box = zone.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = space.size;
            return box;
        }

        // Every frame wherever something is hidden, as a player on the way out of a room or into the building must find the rest drawn; where nothing is hidden a moment late is soon enough.
        // A doorway of the Latchkey shows a room from anywhere, so everything is drawn while one is live or takes its still picture.
        static ScriptGraphAsset Graph()
        {
            var writer = SoundGraphs.Writer(RootName);
            var head = writer.Add(new GetLocalUserState()).userPosition;
            var gap = Enumerable.Range(0, FacilityPlan.Halls.Length).Select(index => GapTo(writer, head, "room" + index))
                .Aggregate((first, second) => writer.Maths("Min", first, second));
            var time = writer.Read(typeof(Time), "time");
            var looksThrough = writer.Either(LooksThrough(writer, time, LatchkeyDoorways.Names[0]), LooksThrough(writer, time, LatchkeyDoorways.Names[1]));
            var drawsAll = writer.IsMore(writer.Get(DrawsUntil), time);
            var outdoors = writer.Both(writer.IsMore(gap, Near), writer.Not(drawsAll));
            ValueOutput At(string axis) => writer.Read(typeof(Vector3), axis, head);
            var low = writer.Choose(writer.IsMore(At("z"), WaysIn), (float)North, (float)Round);
            var overHall = writer.Both(writer.IsMore(HallHalf, writer.Maths("Abs", At("x"))), writer.Both(writer.IsMore(At("z"), HallSouth), writer.IsMore(WaysIn, At("z"))));
            var quarter = writer.Plus(writer.Choose(writer.IsMore(At("x"), 0f), FirstQuarter + 1f, (float)FirstQuarter), writer.Choose(writer.IsMore(At("z"), MiddleZ), 2f, 0f));
            var high = writer.Choose(overHall, (float)OverHall, quarter);
            var side = writer.Choose(outdoors, writer.Choose(writer.IsMore(At("y"), AboveFrom), high, low), (float)Indoors);
            var hides = writer.When(writer.IsMore(writer.Get(Side), Indoors + 0.5f));
            writer.Flow(writer.Add(new Update()).trigger, hides.enter);
            var leaves = writer.When(writer.Both(writer.IsMore(writer.Get(Side), FirstRoom - 0.5f), writer.Both(writer.Not(looksThrough), IsInside(writer, writer.Item(writer.Get(Rooms), RoomAt(writer, Side)), head))));
            writer.Flow(hides.ifTrue, leaves.enter);
            var looked = KeepDrawing(writer, Resting.Joined(writer, Resting.Every(writer, LookSeconds), leaves.ifFalse), looksThrough, drawsAll, time);
            var now = FindRoom(writer, writer.InOrder(looked, writer.Set(Next, side)), head, drawsAll);
            var changes = writer.When(writer.Not(writer.IsSame(writer.Get(Side), writer.Get(Next))));
            writer.Flow(now, changes.enter);
            var shown = Draw(writer, DrawPlace(writer, changes.ifTrue, Side, false), Loose, Side, false);
            writer.InOrder(DrawPlace(writer, shown, Next, true), writer.Set(Side, writer.Get(Next)), writer.Set(LookAgain, 0f));

            var due = writer.When(writer.Both(IsOutdoors(writer, Side), writer.IsMore(time, writer.Get(LookAgain))));
            writer.Flow(changes.ifFalse, due.enter);
            var look = writer.InOrder(due.ifTrue, writer.Set(LookAgain, writer.Plus(time, LookSeconds)), writer.Set(Homes, ListOf(writer, Homes, Side)));
            var each = writer.Add(new ForEach());
            writer.Feed(ListOf(writer, Loose, Side), each.collection);
            writer.Flow(look, each.enter);
            var place = writer.Read(typeof(Transform), "position", writer.Read(typeof(Component), "transform", each.currentItem));
            var moved = writer.Call(typeof(Vector3), "Distance", new[] { typeof(Vector3), typeof(Vector3) }, null, place, writer.Item(writer.Get(Homes), each.currentIndex)).result;
            writer.InOrder(writer.WhenThere(each.body, each.currentItem), writer.Write(typeof(MeshRenderer), "forceRenderingOff", each.currentItem, writer.IsMore(LooseRoom, moved)));
            return writer.Save();
        }

        static ValueOutput Doorway(GraphWriter writer, string what) => writer.Get(what, writer.Get(Doorways));

        static ValueOutput LooksThrough(GraphWriter writer, ValueOutput time, string name)
        {
            var isLive = writer.Read(typeof(BSTeleporter), "RealtimeWhenNearby", Doorway(writer, "teleporter" + name));
            return writer.Both(Doorway(writer, "open" + name), writer.Either(isLive, writer.IsMore(StillTakes, writer.Subtract(time, Doorway(writer, "since" + name)))));
        }

        // A still picture taken just before everything was drawn would miss what was hidden, so it is taken again.
        static ControlOutput KeepDrawing(GraphWriter writer, ControlOutput from, ValueOutput looksThrough, ValueOutput drawsAll, ValueOutput time)
        {
            var looks = writer.When(looksThrough);
            writer.Flow(from, looks.enter);
            var drew = writer.When(drawsAll);
            writer.Flow(looks.ifTrue, drew.enter);
            var again = writer.InOrder(drew.ifFalse, LatchkeyDoorways.Names.Select(name => (Unit)writer.Call(typeof(BSTeleporter), "RefreshPortalPreview", System.Type.EmptyTypes, Doorway(writer, "teleporter" + name))).ToArray());
            return Resting.Joined(writer, writer.InOrder(Resting.Joined(writer, again, drew.ifTrue), writer.Set(DrawsUntil, writer.Plus(time, StillTakes))), looks.ifFalse);
        }

        static ValueOutput ListOf(GraphWriter writer, string kind, string which) =>
            Sides.Aggregate(writer.Get(kind + Indoors), (others, side) => writer.Choose(writer.IsSame(writer.Get(which), (float)side), writer.Get(kind + side), others));

        static ControlOutput Draw(GraphWriter writer, ControlOutput from, string kind, string which, bool isHidden) => DrawAll(writer, from, ListOf(writer, kind, which), isHidden);

        static ControlOutput DrawAll(GraphWriter writer, ControlOutput from, ValueOutput list, bool isHidden)
        {
            var each = writer.Add(new ForEach());
            writer.Feed(list, each.collection);
            writer.Flow(from, each.enter);
            writer.InOrder(writer.WhenThere(each.body, each.currentItem), writer.Write(typeof(MeshRenderer), "forceRenderingOff", each.currentItem, isHidden));
            return each.exit;
        }

        static ValueOutput GapTo(GraphWriter writer, ValueOutput head, string room) =>
            writer.Call(typeof(Vector3), "Distance", new[] { typeof(Vector3), typeof(Vector3) }, null, head,
                writer.Call(typeof(Collider), "ClosestPoint", new[] { typeof(Vector3) }, writer.Get(room), head).result).result;

        // Works in short slices, so the editor stays alive, and writes its answer to the console.
        class Measuring
        {
            const int Hides = 0, Notes = 1, Slot = 1;
            const float FarBack = 1000f, Slack = 0.1f;
            // Around a spot on the shell that sees in, the shell is looked through this much closer.
            const int Closer = 2;
            static readonly Vector3[] InPlace = { Vector3.zero };
            static readonly Vector3[] Moves = { Vector3.zero, Vector3.up * Slack, Vector3.down * Slack, Vector3.left * Slack, Vector3.right * Slack, Vector3.forward * Slack, Vector3.back * Slack };

            readonly System.Func<MeshRenderer[], Dictionary<(int side, int index), Vector3>, string> finish;
            readonly List<Vector3> eyes;
            readonly int[] places;
            readonly System.Func<Vector3, int> placesOf;
            readonly int coarse;
            readonly bool fromShell, moves;
            readonly MeshRenderer[] asked, hiding;
            readonly bool[] isStill;
            readonly Dictionary<(int side, int index), Vector3> seen = new Dictionary<(int side, int index), Vector3>();
            readonly HashSet<Vector3Int> looked = new HashSet<Vector3Int>();
            readonly Material[] looks;
            readonly RenderTexture target = new RenderTexture(PictureSide, PictureSide, 32, RenderTextureFormat.R8) { antiAliasing = 1 };
            readonly Mesh box = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            readonly ComputeBuffer answers;
            readonly int[] sidesSeen, none, known;
            readonly Bounds[] reaches, hidingReaches;
            readonly Vector4[] lows, highs;
            int next;

            public Measuring(Vector3[] eyes, bool fromShell, IEnumerable<MeshRenderer> asked, int[] places, System.Func<Vector3, int> placesOf,
                System.Func<MeshRenderer[], Dictionary<(int side, int index), Vector3>, string> finish, System.Func<MeshRenderer, int> settled = null)
            {
                this.eyes = eyes.ToList();
                this.fromShell = fromShell;
                moves = fromShell || settled != null;
                this.finish = finish;
                this.places = places;
                this.placesOf = placesOf;
                coarse = eyes.Length;
                this.asked = asked.ToArray();
                hiding = Drawn().Where(piece => IsStill(piece) && !IsSeeThrough(piece)).ToArray();
                isStill = this.asked.Select(StandsStill).ToArray();
                reaches = Enumerable.Range(0, this.asked.Length).Select(Reach).ToArray();
                hidingReaches = hiding.Select(piece => piece.bounds).ToArray();
                var boxes = SideBoxes();
                lows = boxes.Select((side, index) => (Vector4)side.min + new Vector4(0f, 0f, 0f, index >= FirstQuarter ? 1f : 0f)).ToArray();
                highs = boxes.Select(side => (Vector4)side.max).ToArray();
                looks = Enumerable.Range(0, 3).Select(Look).ToArray();
                answers = new ComputeBuffer(this.asked.Length, sizeof(uint));
                sidesSeen = new int[this.asked.Length];
                none = new int[this.asked.Length];
                known = settled == null ? new int[this.asked.Length] : this.asked.Select(settled).ToArray();
            }

            static Material Look(int cull)
            {
                var material = new Material(Shader.Find("Hidden/TestField/SightName")) { hideFlags = HideFlags.HideAndDontSave };
                material.SetFloat("_Cull", cull);
                return material;
            }

            public void Step()
            {
                var until = EditorApplication.timeSinceStartup + SliceSeconds;
                try
                {
                    while (next < eyes.Count && EditorApplication.timeSinceStartup < until) LookFrom(next++);
                    if (next < eyes.Count) return;
                    End();
                    Debug.Log($"{finish(asked, seen)} Measured from {eyes.Count} spots.");
                }
                catch
                {
                    End();
                    throw;
                }
            }

            void End()
            {
                EditorApplication.update -= Step;
                foreach (var material in looks) Object.DestroyImmediate(material);
                Object.DestroyImmediate(target);
                answers.Dispose();
            }

            void LookFrom(int spot)
            {
                var eye = eyes[spot];
                // A line of sight down through the roof only ever comes from the air.
                var sides = fromShell ? eye.y > FacilityLayout.BuildingHeight ? InTheAir : AllSides : placesOf(eye);
                answers.SetData(none);
                foreach (var way in Ways) Take(eye, way, sides);
                answers.GetData(sidesSeen);
                for (var index = 0; index < asked.Length; index++)
                {
                    foreach (var side in places)
                        if ((sidesSeen[index] & ~known[index] & 1 << side) != 0) seen.Add((side, index), eye);
                    known[index] |= sidesSeen[index];
                }
                if (fromShell && spot < coarse && sidesSeen.Any(answer => answer != 0)) LookCloser(eye);
            }

            static readonly int AllSides = MaskOf(Sides), InTheAir = AllSides & ~(1 << North | 1 << Round);

            void LookCloser(Vector3 eye)
            {
                for (var x = -Closer; x <= Closer; x++)
                for (var y = -Closer; y <= Closer; y++)
                for (var z = -Closer; z <= Closer; z++)
                {
                    var spot = eye + new Vector3(x, y, z) * (ShellStep / Closer);
                    if (Mathf.Abs(Gap(spot) - Near) < 0.01f && spot.y > 0f && looked.Add(Vector3Int.RoundToInt(spot * 2f * Closer))) eyes.Add(spot);
                }
            }

            void Take(Vector3 eye, Quaternion way, int sides)
            {
                var lens = Matrix4x4.Perspective(90f, 1f, 0.05f, 900f);
                var view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(eye, way, Vector3.one).inverse;
                var planes = GeometryUtility.CalculateFrustumPlanes(lens * view);
                var wanted = Enumerable.Range(0, asked.Length).Where(index => (sides & ~known[index]) != 0 && GeometryUtility.TestPlanesAABB(planes, reaches[index])).ToArray();
                if (wanted.Length == 0) return;
                using (var orders = new CommandBuffer())
                {
                    orders.SetRandomWriteTarget(Slot, answers);
                    orders.SetRenderTarget(target);
                    orders.ClearRenderTarget(true, true, Color.clear);
                    orders.SetViewProjectionMatrices(view, lens);
                    orders.SetGlobalVector("_SightEye", eye);
                    orders.SetGlobalFloat("_SightBack", fromShell ? FarBack : 0f);
                    orders.SetGlobalInt("_SightSides", sides);
                    orders.SetGlobalVectorArray("_SightLow", lows);
                    orders.SetGlobalVectorArray("_SightHigh", highs);
                    orders.SetGlobalVector("_SightMove", Vector3.zero);
                    for (var index = 0; index < hiding.Length; index++)
                        if (GeometryUtility.TestPlanesAABB(planes, hidingReaches[index])) Draw(orders, hiding[index], Hides);
                    foreach (var index in wanted)
                    {
                        orders.SetGlobalInt("_SightNumber", index);
                        foreach (var move in moves && isStill[index] ? Moves : InPlace)
                        {
                            orders.SetGlobalVector("_SightMove", move);
                            if (isStill[index]) Draw(orders, asked[index], Notes);
                            else orders.DrawMesh(box, Matrix4x4.TRS(reaches[index].center, Quaternion.identity, reaches[index].size), looks[0], 0, Notes);
                        }
                    }
                    orders.ClearRandomWriteTargets();
                    Graphics.ExecuteCommandBuffer(orders);
                }
            }

            void Draw(CommandBuffer orders, Renderer piece, int pass)
            {
                var materials = piece.sharedMaterials;
                for (var part = 0; part < materials.Length; part++)
                {
                    if (materials[part] == null) continue;
                    var cull = materials[part].HasProperty("_Cull") ? (int)materials[part].GetFloat("_Cull") : piece.GetComponent<TextMeshPro>() != null ? 0 : 2;
                    orders.DrawRenderer(piece, looks[cull], part, pass);
                }
            }

            // Everywhere a thing may be drawn: where it stands, or for a moving part anywhere it may go in its room.
            Bounds Reach(int index)
            {
                var reach = asked[index].bounds;
                if (isStill[index])
                {
                    reach.Expand(2f * Slack);
                    return reach;
                }
                var hall = Home(reach).Value;
                var travel = Vector3.one * (IsLoose(asked[index]) ? LooseRoom : TravelRoom);
                Vector3 low = Vector3.Max(reach.min - travel, new Vector3(hall.xMin + WallDepth, FloorDepth, hall.yMin + WallDepth));
                Vector3 high = Vector3.Min(reach.max + travel, new Vector3(hall.xMax - WallDepth, RoofUnderside, hall.yMax - WallDepth));
                reach.SetMinMax(low, Vector3.Max(high, low + Vector3.one * 0.01f));
                return reach;
            }
        }
    }
}
