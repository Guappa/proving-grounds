using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // Indoors the walls hide most of the world, but one wide mesh, such as the land or a room's joined metal, reaches round every wall and is drawn whole.
    // So each room has a list of what the occlusion culling still draws there and nobody inside can see.
    static partial class RoomSight
    {
        const int FirstRoom = 8;
        const string Rooms = "rooms", RoomSpace = "space";
        // A room ends a little past its walls, so there is no gap in a doorway, and is measured farther out, as a player's own eyes are ahead of the frame that notices.
        const float PastWalls = 0.2f, EyesPastWalls = 0.6f;
        // Whatever shows through a doorway or a window shows most from beside it, so along the walls the spots stand closer.
        const float EyeStep = 1.5f, WallStep = 0.5f, BesideWalls = 0.6f, WaysInHeight = 4.4f, UnderCeiling = 0.3f, ClearOfWalls = 0.05f, Deepest = 14f;
        const float FeedReach = 14f, CullingStep = 4f, CullingView = 95f, CullingFar = 1500f;
        static readonly float[] EyeHeights = { 0.25f, 1.1f, 1.7f, 2.6f, 4.2f, 6f, 8.4f };
        static readonly float[] WallHeights = Enumerable.Range(0, Mathf.FloorToInt(WaysInHeight / WallStep)).Select(step => EyeHeights[0] + step * WallStep).ToArray();
        static readonly float[] HallCuts = { FacilityLayout.HallSouth, -12f, 8f, 24f, 40f, 55f, FacilityLayout.HallNorth };

        readonly struct Room
        {
            public readonly string Name;
            public readonly Rect Plan;
            public readonly float Height;

            public Room(string name, Rect plan, float height)
            {
                Name = name;
                Plan = plan;
                Height = height;
            }

            public Bounds Grown(float metres)
            {
                var space = new Bounds();
                space.SetMinMax(new Vector3(Plan.xMin - metres, Lowest, Plan.yMin - metres), new Vector3(Plan.xMax + metres, Height, Plan.yMax + metres));
                return space;
            }
        }

        // The long hall counts as several rooms, as its ends see little of each other's sides.
        static Room[] AllRooms() =>
            FacilityLayout.Load().Where(area => !area.Outdoors).Append(FacilityLayout.Gallery()).Select(area => new Room(area.name, PlanOf(area), area.height))
                .Concat(HallCuts.Skip(1).Select((north, index) => new Room($"Arrival hall {index + 1}", Rect.MinMaxRect(FacilityLayout.HallWest, HallCuts[index], FacilityLayout.HallEast, north), FacilityLayout.HallHeight))).ToArray();

        static Rect PlanOf(FacilityLayout.Area area)
        {
            Vector3 one = area.Origin + area.Turn * new Vector3(-area.width / 2f, 0f, 0f), other = area.Origin + area.Turn * new Vector3(area.width / 2f, 0f, area.depth);
            return Rect.MinMaxRect(Mathf.Min(one.x, other.x), Mathf.Min(one.z, other.z), Mathf.Max(one.x, other.x), Mathf.Max(one.z, other.z));
        }

        [MenuItem("Tools/Test Field/Measure Sight Indoors")]
        static void BeginIndoors() => EditorApplication.update += new CullingLooks(AllRooms(), drawn =>
        {
            var eyes = EyesIndoors(0f);
            EditorApplication.update += new Measuring(eyes.Keys.ToArray(), false, drawn.Keys.Where(piece => !IsGrass(piece)), RoomNumbers(), eye => eyes[eye], (asked, seen) => FitRooms(asked, seen, drawn), piece => ~drawn[piece]).Step;
        }).Step;

        [MenuItem("Tools/Test Field/Check Sight Indoors")]
        static void CheckIndoors() => CheckIndoors(0);

        static void CheckIndoors(int run)
        {
            var eyes = EyesIndoors(Shifts[run]);
            var hidden = RoomLists().SelectMany((list, index) => list.Where(piece => !IsGrass(piece)).Select(piece => (piece, room: FirstRoom + index))).GroupBy(entry => entry.piece).ToDictionary(group => group.Key, group => MaskOf(group.Select(entry => entry.room)));
            EditorApplication.update += new Measuring(eyes.Keys.ToArray(), false, hidden.Keys, RoomNumbers(), eye => eyes[eye], (asked, seen) =>
            {
                foreach (var (room, index) in seen.Keys) Variables.Object(RoomObjects()[room - FirstRoom]).Get<List<MeshRenderer>>(Unseen).Remove(asked[index]);
                foreach (var room in RoomObjects()) EditorUtility.SetDirty(room.GetComponent<Variables>());
                EditorSceneManager.MarkSceneDirty(GameObject.Find(RootName).scene);
                var names = AllRooms();
                var wrong = seen.Select(item => $"{asked[item.Key.index].transform.root.name}/{asked[item.Key.index].name} in {names[item.Key.side - FirstRoom].Name} from {item.Value}").ToArray();
                if (wrong.Length > 0 && run + 1 < Shifts.Length) CheckIndoors(run + 1);
                return $"Sight indoors, check {run + 1}: {(wrong.Length == 0 ? "clean" : $"{wrong.Length} hidden things in view, drawn again from now on: {string.Join(", ", wrong)}")}.";
            }, piece => ~hidden[piece]).Step;
        }

        static bool IsGrass(Renderer piece) => piece.transform.root.name == LandBuilder.RootName && piece.name == LandBuilder.GrassName;

        // The land's things have no static flag, as the bake leaves them out.
        static bool StandsStill(Renderer piece) => IsStill(piece) || piece.transform.root.name == LandBuilder.RootName && !IsGrass(piece);

        // The grass stands round whoever looks, wherever its mesh is, so only its reach counts: from the last part of the hall it may show through the way out.
        static bool SeesGrass(Room room) => room.Plan.yMax + LandGrass.LastGone > FacilityLayout.HallNorth && room.Plan.Contains(new Vector2(0f, room.Plan.center.y));

        static int[] RoomNumbers() => AllRooms().Select((room, index) => FirstRoom + index).ToArray();

        // Every spot with the rooms it counts for. A spot past a room's walls counts only where a doorway or a window leads there.
        static Dictionary<Vector3, int> EyesIndoors(float shift)
        {
            Physics.SyncTransforms();
            var eyes = new Dictionary<Vector3, int>();
            var rooms = AllRooms();
            for (var index = 0; index < rooms.Length; index++)
                foreach (var eye in EyesIn(rooms[index], EyeStep, shift, 0f, EyeHeights).Concat(EyesIn(rooms[index], WallStep, shift, EyesPastWalls, WallHeights, BesideWalls))) eyes[eye] = 1 << FirstRoom + index;
            // A camera shows its picture on a screen in its own room or the next.
            foreach (var feed in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(camera => camera.transform.root.name == "DeepBoxes").Select(camera => camera.transform.position))
                eyes[feed] = MaskOf(rooms.Select((room, index) => (room, index)).Where(entry => entry.room.Grown(FeedReach).Contains(feed)).Select(entry => FirstRoom + entry.index));
            return eyes;
        }

        static IEnumerable<Vector3> EyesIn(Room room, float step, float shift, float past, float[] heights, float besideWalls = 0f)
        {
            Bounds space = room.Grown(past), inside = room.Grown(-UnderCeiling), middle = room.Grown(-besideWalls);
            for (var x = space.min.x + shift * step; x <= space.max.x; x += step)
            for (var z = space.min.z + shift * step; z <= space.max.z; z += step)
            {
                if (besideWalls > 0f && middle.Contains(new Vector3(x, 0f, z))) continue;
                var ceiling = new Vector3(x, room.Height - UnderCeiling, z);
                var ground = Physics.RaycastAll(ceiling, Vector3.down, Deepest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(hit => hit.transform.root.name != "Land").Select(hit => hit.point.y).DefaultIfEmpty(0f).Min();
                foreach (var height in heights)
                {
                    var eye = new Vector3(x, ground + height + shift * 0.5f, z);
                    if (eye.y > ceiling.y || Physics.CheckSphere(eye, ClearOfWalls, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    var nearest = inside.ClosestPoint(eye);
                    if (room.Plan.Contains(new Vector2(x, z)) || !Physics.Linecast(eye, nearest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) yield return eye;
                }
            }
        }

        static List<GameObject> RoomObjects() => RoomObjects(GameObject.Find(RootName).transform);

        static List<GameObject> RoomObjects(Transform root) => AllRooms().Select(room =>
        {
            var place = root.Find(room.Name);
            if (place == null)
            {
                place = new GameObject(room.Name).transform;
                place.SetParent(root, false);
            }
            var variables = Variables.Object(place.gameObject);
            variables.Set(RoomSpace, room.Grown(PastWalls));
            if (!variables.IsDefined(Unseen)) variables.Set(Unseen, new List<MeshRenderer>());
            return place.gameObject;
        }).ToList();

        static List<MeshRenderer>[] RoomLists() => RoomObjects().Select(room => Variables.Object(room).Get<List<MeshRenderer>>(Unseen)).ToArray();

        static MeshRenderer[] HiddenInRoom(Vector3 eye)
        {
            var room = System.Array.FindIndex(AllRooms(), candidate => candidate.Grown(PastWalls).Contains(eye));
            return room < 0 || GameObject.Find(RootName) == null ? new MeshRenderer[0] : RoomLists()[room].ToArray();
        }

        static string FitRooms(MeshRenderer[] asked, Dictionary<(int side, int index), Vector3> seen, Dictionary<MeshRenderer, int> drawn)
        {
            var root = GameObject.Find(RootName);
            var rooms = RoomObjects(root.transform);
            var plans = AllRooms();
            for (var room = 0; room < rooms.Count; room++)
            {
                var side = FirstRoom + room;
                var unseen = asked.Where((piece, index) => !seen.ContainsKey((side, index)));
                if (!SeesGrass(plans[room])) unseen = unseen.Concat(drawn.Keys.Where(IsGrass));
                Variables.Object(rooms[room]).Set(Unseen, unseen.Where(piece => (drawn[piece] & 1 << side) != 0).ToList());
                EditorUtility.SetDirty(rooms[room].GetComponent<Variables>());
            }
            SoundGraphs.Attach(root, Graph()).Set(Rooms, rooms);
            EditorUtility.SetDirty(root.GetComponent<Variables>());
            EditorSceneManager.MarkSceneDirty(root.scene);
            return $"Sight indoors: {string.Join(", ", rooms.Zip(RoomLists(), (room, list) => $"{room.name} {list.Count}"))} stop drawing.";
        }

        static ValueOutput IsOutdoors(GraphWriter writer, string which) => writer.Both(writer.IsMore(writer.Get(which), Indoors + 0.5f), writer.IsMore(FirstRoom - 0.5f, writer.Get(which)));

        static ValueOutput RoomAt(GraphWriter writer, string which) =>
            writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Subtract(writer.Get(which), (float)FirstRoom)).result;

        static ValueOutput IsInside(GraphWriter writer, ValueOutput room, ValueOutput head) =>
            writer.Call(typeof(Bounds), "Contains", new[] { typeof(Vector3) }, writer.GetFrom(room, RoomSpace), head).result;

        static ControlOutput FindRoom(GraphWriter writer, ControlOutput from, ValueOutput head, ValueOutput drawsAll)
        {
            var looks = writer.When(writer.Both(writer.IsMore(Indoors + 0.5f, writer.Get(Next)), writer.Not(drawsAll)));
            writer.Flow(from, looks.enter);
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get(Rooms), each.collection);
            writer.Flow(looks.ifTrue, each.enter);
            var isHere = writer.When(IsInside(writer, each.currentItem, head));
            writer.Flow(each.body, isHere.enter);
            writer.InOrder(isHere.ifTrue, writer.Set(Next, writer.Plus(each.currentIndex, (float)FirstRoom)));
            return Resting.Joined(writer, each.exit, looks.ifFalse);
        }

        // What a place's own list holds: a room keeps its list itself.
        static ControlOutput DrawPlace(GraphWriter writer, ControlOutput from, string which, bool isHidden)
        {
            var isRoom = writer.When(writer.IsMore(writer.Get(which), FirstRoom - 0.5f));
            writer.Flow(from, isRoom.enter);
            var room = DrawAll(writer, isRoom.ifTrue, writer.GetFrom(writer.Item(writer.Get(Rooms), RoomAt(writer, which)), Unseen), isHidden);
            return Resting.Joined(writer, room, Draw(writer, isRoom.ifFalse, Unseen, which, isHidden));
        }

        // Notes in which rooms the occlusion culling draws each still thing.
        class CullingLooks
        {
            readonly System.Action<Dictionary<MeshRenderer, int>> finish;
            readonly (Vector3 eye, int room)[] eyes;
            readonly MeshRenderer[] pieces = Drawn().Where(piece => StandsStill(piece) || IsGrass(piece) || IsIndoors(piece) && !IsLoose(piece)).ToArray();
            readonly int[] drawnIn;
            readonly Camera camera;
            readonly RenderTexture target = new RenderTexture(64, 64, 24);
            int next;

            public CullingLooks(Room[] rooms, System.Action<Dictionary<MeshRenderer, int>> finish)
            {
                this.finish = finish;
                Physics.SyncTransforms();
                eyes = rooms.SelectMany((room, index) => EyesIn(room, CullingStep, 0.5f, 0f, EyeHeights).Select(eye => (eye, index))).ToArray();
                drawnIn = new int[pieces.Length];
                camera = new GameObject("Culling look") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
                camera.enabled = false;
                camera.fieldOfView = CullingView;
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = CullingFar;
                camera.targetTexture = target;
                camera.useOcclusionCulling = true;
            }

            public void Step()
            {
                var until = EditorApplication.timeSinceStartup + SliceSeconds;
                try
                {
                    while (next < eyes.Length && EditorApplication.timeSinceStartup < until) LookFrom(eyes[next++]);
                }
                catch
                {
                    End();
                    throw;
                }
                if (next < eyes.Length) return;
                End();
                finish(pieces.Select((piece, index) => (piece, index)).Where(entry => drawnIn[entry.index] != 0).ToDictionary(entry => entry.piece, entry => drawnIn[entry.index]));
            }

            void LookFrom((Vector3 eye, int room) look)
            {
                // Switching off and on forgets what earlier views saw.
                foreach (var piece in pieces) piece.enabled = false;
                foreach (var piece in pieces) piece.enabled = true;
                foreach (var way in Ways)
                {
                    camera.transform.SetPositionAndRotation(look.eye, way);
                    camera.Render();
                    for (var index = 0; index < pieces.Length; index++)
                        if (pieces[index].isVisible) drawnIn[index] |= 1 << FirstRoom + look.room;
                }
            }

            void End()
            {
                EditorApplication.update -= Step;
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(target);
            }
        }
    }
}
